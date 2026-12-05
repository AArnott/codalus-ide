using Codalus.Markup.Host;
using Codalus.Rpc;
using Codalus.Workbench.Localization.Internal;

// Usage: codalus-markuphost. Speaks LSP on stdio for JSON, XML and MSBuild, YAML and .editorconfig (ADR 0016).
var stdin = Console.OpenStandardInput();
var stdout = Console.OpenStandardOutput();
Console.SetOut(Console.Error);

// Messages in English, not the operating system's language, until the shell names one (#688, #620).
HostLocalization.UseEnglish();

await using var connection = new JsonRpcConnection(stdin, stdout);
var server = new MarkupServer(connection);
server.Register();
connection.Start();
await Task.WhenAny(connection.Completion, server.ExitRequested).ConfigureAwait(false);
return 0;
