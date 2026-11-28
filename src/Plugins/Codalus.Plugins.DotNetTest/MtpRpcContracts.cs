using System.Text.Json;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.DotNetTest;

/// <summary>The external Microsoft.Testing.Platform server's version-tolerant JSON requests.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IMtpServerRpc
{
    [MethodShape(Name = "initialize")]
    Task<JsonElement?> InitializeAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "testing/discoverTests")]
    Task<JsonElement?> DiscoverTestsAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "testing/runTests")]
    Task<JsonElement?> RunTestsAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "exit")]
    void ExitNotification(JsonElement parameters);
}

/// <summary>The external test application's streamed node, log and telemetry messages.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
internal partial interface IMtpClientRpc
{
    [MethodShape(Name = "testing/testUpdates/tests")]
    void TestUpdates(JsonElement parameters);

    [MethodShape(Name = "client/log")]
    void Log(JsonElement parameters);

    [MethodShape(Name = "client/showMessage")]
    void ShowMessage(JsonElement parameters);

    [MethodShape(Name = "telemetry/update")]
    Task<JsonElement?> TelemetryUpdateAsync(JsonElement parameters, CancellationToken cancellationToken = default);
}
