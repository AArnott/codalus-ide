using System.Text.Json;
using System.Text.Json.Nodes;
using Codalus.Rpc;
using Codalus.LanguageServices.Protocol;
using Codalus.LspConformance.Server;

// A scripted LSP server for the bridge tests (ADR 0016). Its results use the shapes VS Code's client accepts and the
// shell's narrowed types don't: options objects, location links, marked strings, numeric diagnostic codes,
// insert/replace edits, snippets, offset parameter labels, `changes` maps and bare commands among code actions.
// Documents are "key = value" lines; a line without '=' is an error with code 42. With --dap it is a scripted debug
// adapter instead (ScriptedDap), as with netcoredbg's --interpreter=vscode (a stand-in for netcoredbg). With the
// arguments of js-debug's DAP server (a port and a host) it stands in for vscode-js-debug (ScriptedJsDebug).
if (args is [var port, var host] && int.TryParse(port, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var portNumber)
    && System.Net.IPAddress.TryParse(host, out var address))
{
    await Codalus.LspConformance.Server.ScriptedJsDebug.RunAsync(address, portNumber);
    return;
}

if (args.Contains("--program"))
{
    // The scripted adapter's "program" in a start that times out: it runs until it's killed, as a program that netcoredbg
    // started and never saw the runtime of does.
    Thread.Sleep(Timeout.Infinite);
    return;
}

if (args.Contains("--dap") || args.Contains("--interpreter=vscode"))
{
    var initializeAfter = Array.IndexOf(args, "--initialize-after") is var at and >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    await Codalus.LspConformance.Server.ScriptedDap.RunAsync(Console.OpenStandardInput(), Console.OpenStandardOutput(), initializeAfter);
    return;
}

await using var connection = new JsonRpcConnection(Console.OpenStandardInput(), Console.OpenStandardOutput(), JsonRpcFraming.ContentLength);
var server = new ConformanceServer(connection, args);
connection.AddRpcTarget<IConformanceServerRpc>(server);
connection.Start();
await Task.WhenAny(connection.Completion, server.ExitRequested).ConfigureAwait(false);

internal sealed class ConformanceServer : IConformanceServerRpc
{
private readonly JsonRpcConnection connection;
private readonly ILanguageClientRpc client;
private readonly IConformanceClientRpc rawClient;
private readonly Dictionary<string, string> documents = new(StringComparer.Ordinal);
private readonly bool incremental;
private readonly string? log;
private readonly string? lspInitializeAfter;
private readonly int failSymbols;
private int symbolRequests;
private readonly TaskCompletionSource exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
private JsonElement? configuration;

public ConformanceServer(JsonRpcConnection connection, string[] args)
{
    this.connection = connection;
    client = connection.Attach<ILanguageClientRpc>();
    rawClient = connection.Attach<IConformanceClientRpc>();
    incremental = args.Contains("--incremental");
    log = Array.IndexOf(args, "--log") is var logAt and >= 0 && logAt + 1 < args.Length ? args[logAt + 1] : null;
    lspInitializeAfter = Array.IndexOf(args, "--initialize-after") is var gate and >= 0 && gate + 1 < args.Length ? args[gate + 1] : null;
    failSymbols = Array.IndexOf(args, "--fail-symbols") is var failAt and >= 0 && failAt + 1 < args.Length
        ? int.Parse(args[failAt + 1], System.Globalization.CultureInfo.InvariantCulture)
        : -1;
}

public Task ExitRequested => exit.Task;

// With --incremental the server syncs edits (textDocumentSync 2) instead of whole texts (M57's tests of the writer loop).
// With --log <file> it appends each document notification ("didOpen <version> <length>", "didChange <version> <length>
// <changes>") and each hover ("hover") to the file, and writes the hovered document's text next to it (<file>.text).
void Log(string line)
{
    if (log is not null)
    {
        File.AppendAllText(log, line + "\n");
    }
}

static string Apply(string text, JsonElement change)
{
    if (!change.TryGetProperty("range", out var range) || range.ValueKind != JsonValueKind.Object)
    {
        return change.GetProperty("text").GetString()!;
    }

    int Offset(JsonElement position)
    {
        var (line, character) = (position.GetProperty("line").GetInt32(), position.GetProperty("character").GetInt32());
        var offset = 0;
        for (var i = 0; i < line; i++)
        {
            offset = text.IndexOf('\n', offset) + 1;
        }

        return offset + character;
    }

    var start = Offset(range.GetProperty("start"));
    var end = Offset(range.GetProperty("end"));
    return string.Concat(text.AsSpan(0, start), change.GetProperty("text").GetString(), text.AsSpan(end));
}

static JsonElement Json(string text)
{
    using var document = JsonDocument.Parse(text);
    return document.RootElement.Clone();
}

static JsonElement ToElement(JsonNode node) => Json(node.ToJsonString());

static string Uri(JsonElement parameters) => parameters.GetProperty("textDocument").GetProperty("uri").GetString()!;

static (int Line, int Character) PositionOf(JsonElement parameters) =>
    (parameters.GetProperty("position").GetProperty("line").GetInt32(), parameters.GetProperty("position").GetProperty("character").GetInt32());

static JsonObject Range(int line, int start, int end) => new()
{
    ["start"] = new JsonObject { ["line"] = line, ["character"] = start },
    ["end"] = new JsonObject { ["line"] = line, ["character"] = end },
};

async Task PublishAsync(string uri)
{
    var diagnostics = new JsonArray();
    var lines = documents[uri].Split('\n');
    for (var i = 0; i < lines.Length; i++)
    {
        var line = lines[i].TrimEnd('\r');
        if (line.Trim().Length > 0 && !line.Contains('=', StringComparison.Ordinal) && !line.TrimStart().StartsWith('#'))
        {
            diagnostics.Add((JsonNode)new JsonObject { ["range"] = Range(i, 0, line.Length), ["severity"] = 1, ["code"] = 42, ["source"] = "conformance", ["message"] = "Expected key = value." });
        }
    }

    var parameters = new JsonObject { ["uri"] = uri, ["diagnostics"] = diagnostics };
    await connection.SendAsync(() => rawClient.PublishDiagnostics(ToElement(parameters))).ConfigureAwait(false);
}

// With --initialize-after <file>, initialize is answered only once that file exists: a server still starting, for as
// long as a test needs one.
// With --fail-symbols <n> the server lists document symbols and fails the first n requests for them, as FsAutoComplete
// does while it loads a project (a request it can't answer yet): the editor asks again by itself.
public Task<JsonElement?> InitializeAsync(JsonElement parameters, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(async () =>
{
    while (lspInitializeAfter is not null && !File.Exists(lspInitializeAfter))
    {
        await Task.Delay(50, cancellationToken).ConfigureAwait(false);
    }

    return (JsonElement?)InitializeResult();
});

JsonElement InitializeResult() => Json("""
    {
      "capabilities": {
        "textDocumentSync": { "openClose": true, "change": CHANGE, "save": { "includeText": false } },
        "hoverProvider": { "workDoneProgress": false },
        "completionProvider": { "resolveProvider": false },
        "signatureHelpProvider": { "triggerCharacters": ["("] },
        "definitionProvider": { },
        "referencesProvider": true,
        "renameProvider": { "prepareProvider": false },
        "documentFormattingProvider": { },
        "foldingRangeProvider": true,
        "codeActionProvider": { "codeActionKinds": ["quickfix"] },
        "workspaceSymbolProvider": { },
        "semanticTokensProvider": { "legend": { "tokenTypes": ["property", "string", "comment"], "tokenModifiers": [] }, "full": { "delta": false }, "range": false }SYMBOLS
      },
      "serverInfo": { "name": "conformance", "version": "1.0" }
    }
    """.Replace("CHANGE", incremental ? "2" : "1", StringComparison.Ordinal)
    .Replace("SYMBOLS", failSymbols >= 0 ? """, "documentSymbolProvider": true""" : string.Empty, StringComparison.Ordinal));
public Task<JsonElement?> DocumentSymbolAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    if (Interlocked.Increment(ref symbolRequests) <= failSymbols)
    {
        Log("documentSymbol failed");
        throw new JsonRpcHandlerException(-32801, "The project is still loading.");
    }

    Log("documentSymbol");
    var key = (documents.TryGetValue(Uri(p), out var text) ? text : string.Empty).Split('\n')[0].Split('=')[0].Trim();
    var symbols = new JsonArray
    {
        (JsonNode)new JsonObject { ["name"] = key.Length > 0 ? key : "document", ["kind"] = 7, ["range"] = Range(0, 0, 1), ["selectionRange"] = Range(0, 0, 1) },
    };
    return Task.FromResult<JsonElement?>(ToElement(symbols));
});
public void Initialized(JsonElement initialized) =>
connection.ReceiveNotification(() =>
{
    // Ask the client for settings, as many servers do right after initialization.
    _ = Task.Run(async () =>
    {
        var result = await connection.SendAsync(() => client.ConfigurationAsync(Json("""{ "items": [ { "section": "conformance" } ] }""")), CancellationToken.None).ConfigureAwait(false) ?? default;
        configuration = result.ValueKind == JsonValueKind.Array && result.GetArrayLength() > 0 ? result[0].Clone() : null;
    });
    return Task.CompletedTask;
});
public void DidOpen(JsonElement p) =>
connection.ReceiveNotification(async () =>
{
    var item = p.GetProperty("textDocument");
    documents[item.GetProperty("uri").GetString()!] = item.GetProperty("text").GetString()!;
    Log($"didOpen {item.GetProperty("version").GetInt32()} {item.GetProperty("text").GetString()!.Length}");
    await PublishAsync(item.GetProperty("uri").GetString()!).ConfigureAwait(false);
});
public void DidChange(JsonElement p) =>
connection.ReceiveNotification(async () =>
{
    var uri = Uri(p);
    var changes = p.GetProperty("contentChanges");
    documents[uri] = incremental
        ? changes.EnumerateArray().Aggregate(documents.TryGetValue(uri, out var known) ? known : string.Empty, Apply)
        : changes[0].GetProperty("text").GetString()!; // full sync
    Log($"didChange {p.GetProperty("textDocument").GetProperty("version").GetInt32()} {documents[uri].Length} {changes.GetArrayLength()}");
    await PublishAsync(uri).ConfigureAwait(false);
});
public void DidClose(JsonElement p) =>
connection.ReceiveNotification(() =>
{
    documents.Remove(Uri(p));
    return Task.CompletedTask;
});
public void DidSave(JsonElement parameters)
{
}

public void DidChangeConfiguration(JsonElement parameters)
{
}

public Task<JsonElement?> CompletionAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    var (line, character) = PositionOf(p);
    var items = new JsonArray
    {
        (JsonNode)new JsonObject
        {
            ["label"] = "alpha",
            ["kind"] = 10,
            ["documentation"] = "The first key.",
            ["textEdit"] = new JsonObject { ["insert"] = Range(line, 0, character), ["replace"] = Range(line, 0, character), ["newText"] = "alpha" },
        },
        (JsonNode)new JsonObject { ["label"] = "beta", ["kind"] = 3, ["insertTextFormat"] = 2, ["insertText"] = "beta(${1:value})$0" },
        (JsonNode)new JsonObject { ["label"] = "setting", ["detail"] = configuration?.GetRawText() ?? "none" },
    };
    return Task.FromResult<JsonElement?>(ToElement(items)); // an array, not a CompletionList
});
public Task<JsonElement?> HoverAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    if (log is not null)
    {
        File.WriteAllText(log + ".text", documents.TryGetValue(Uri(p), out var hovered) ? hovered : string.Empty);
        Log("hover");
    }

    return Task.FromResult<JsonElement?>(Json("""
    { "contents": [ { "language": "conf", "value": "alpha = 1" }, "A **marked** string." ] }
    """));
});
public Task<JsonElement?> SignatureHelpAsync(JsonElement parameters, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() => Task.FromResult<JsonElement?>(Json("""
    { "signatures": [ { "label": "f(first, second)", "documentation": "Two parameters.", "parameters": [ { "label": [2, 7] }, { "label": [9, 15], "documentation": "The second." } ] } ] }
    """)));
public Task<JsonElement?> DefinitionAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    var uri = Uri(p);
    var link = new JsonArray
    {
        (JsonNode)new JsonObject
        {
            ["targetUri"] = uri,
            ["targetRange"] = Range(0, 0, 10),
            ["targetSelectionRange"] = Range(0, 0, 5),
            ["originSelectionRange"] = Range(1, 0, 5),
        },
    };
    return Task.FromResult<JsonElement?>(ToElement(link));
});
public Task<JsonElement?> ReferencesAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
    Task.FromResult<JsonElement?>(ToElement(new JsonObject { ["uri"] = Uri(p), ["range"] = Range(0, 0, 5) }))); // one Location, not an array
public Task<JsonElement?> RenameAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    var newName = p.GetProperty("newName").GetString();
    var edit = new JsonObject
    {
        ["changes"] = new JsonObject
        {
            [Uri(p)] = new JsonArray { (JsonNode)new JsonObject { ["range"] = Range(0, 0, 5), ["newText"] = newName } },
        },
    };
    return Task.FromResult<JsonElement?>(ToElement(edit));
});
public Task<JsonElement?> FormattingAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    var text = documents[Uri(p)];
    var formatted = string.Join('\n', text.Split('\n').Select(l => l.Contains('=', StringComparison.Ordinal)
        ? l.Split('=', 2)[0].Trim() + " = " + l.Split('=', 2)[1].Trim()
        : l));
    var lines = text.Split('\n');
    var edits = new JsonArray { (JsonNode)new JsonObject { ["range"] = new JsonObject { ["start"] = new JsonObject { ["line"] = 0, ["character"] = 0 }, ["end"] = new JsonObject { ["line"] = lines.Length - 1, ["character"] = lines[^1].Length } }, ["newText"] = formatted } };
    return Task.FromResult<JsonElement?>(ToElement(edits));
});
public Task<JsonElement?> FoldingRangeAsync(JsonElement parameters, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() => Task.FromResult<JsonElement?>(Json("""[ { "startLine": 0, "endLine": 2 } ]""")));

public Task<JsonElement?> CodeActionAsync(JsonElement p, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    var actions = new JsonArray
    {
        (JsonNode)new JsonObject { ["title"] = "A bare command", ["command"] = "conformance.run" },
        (JsonNode)new JsonObject
        {
            ["title"] = "Add '= value'",
            ["kind"] = "quickfix",
            ["diagnostics"] = new JsonArray { (JsonNode)new JsonObject { ["range"] = Range(1, 0, 5), ["code"] = 42, ["message"] = "Expected key = value." } },
            ["edit"] = new JsonObject { ["changes"] = new JsonObject { [Uri(p)] = new JsonArray { (JsonNode)new JsonObject { ["range"] = Range(1, 5, 5), ["newText"] = " = value" } } } },
        },
    };
    return Task.FromResult<JsonElement?>(ToElement(actions));
});
public Task<JsonElement?> WorkspaceSymbolAsync(JsonElement parameters, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() =>
{
    var uri = documents.Keys.FirstOrDefault() ?? "file:///none";
    var symbols = new JsonArray { (JsonNode)new JsonObject { ["name"] = "alpha", ["kind"] = 7, ["location"] = new JsonObject { ["uri"] = uri } } };
    return Task.FromResult<JsonElement?>(ToElement(symbols));
});
public Task<JsonElement?> SemanticTokensFullAsync(JsonElement parameters, CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() => Task.FromResult<JsonElement?>(Json("""{ "data": [0, 0, 5, 0, 0, 0, 8, 1, 1, 0] }""")));

public Task<JsonElement?> ShutdownAsync(CancellationToken cancellationToken) =>
connection.HandleRequestAsync(() => Task.FromResult<JsonElement?>(null));

public void ExitNotification() =>
connection.ReceiveNotification(() =>
{
    exit.TrySetResult();
    return Task.CompletedTask;
});

}
