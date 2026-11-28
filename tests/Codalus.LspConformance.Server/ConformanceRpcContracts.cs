using System.Text.Json;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.LspConformance.Server;

// This external peer deliberately sends the full LSP unions, not the IDE's narrowed DTO results.
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IConformanceServerRpc
{
    [MethodShape(Name = "initialize")]
    Task<JsonElement?> InitializeAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "initialized")]
    void Initialized(JsonElement parameters);

    [MethodShape(Name = "shutdown")]
    Task<JsonElement?> ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = "exit")]
    void ExitNotification();

    [MethodShape(Name = "textDocument/didOpen")]
    void DidOpen(JsonElement parameters);

    [MethodShape(Name = "textDocument/didChange")]
    void DidChange(JsonElement parameters);

    [MethodShape(Name = "textDocument/didClose")]
    void DidClose(JsonElement parameters);

    [MethodShape(Name = "textDocument/didSave")]
    void DidSave(JsonElement parameters);

    [MethodShape(Name = "workspace/didChangeConfiguration")]
    void DidChangeConfiguration(JsonElement parameters);

    [MethodShape(Name = "textDocument/documentSymbol")]
    Task<JsonElement?> DocumentSymbolAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/completion")]
    Task<JsonElement?> CompletionAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/hover")]
    Task<JsonElement?> HoverAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/signatureHelp")]
    Task<JsonElement?> SignatureHelpAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/definition")]
    Task<JsonElement?> DefinitionAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/references")]
    Task<JsonElement?> ReferencesAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/rename")]
    Task<JsonElement?> RenameAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/formatting")]
    Task<JsonElement?> FormattingAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/foldingRange")]
    Task<JsonElement?> FoldingRangeAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/codeAction")]
    Task<JsonElement?> CodeActionAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "workspace/symbol")]
    Task<JsonElement?> WorkspaceSymbolAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/semanticTokens/full")]
    Task<JsonElement?> SemanticTokensFullAsync(JsonElement parameters, CancellationToken cancellationToken = default);
}

[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IConformanceClientRpc
{
    [MethodShape(Name = "textDocument/publishDiagnostics")]
    void PublishDiagnostics(JsonElement parameters);
}
