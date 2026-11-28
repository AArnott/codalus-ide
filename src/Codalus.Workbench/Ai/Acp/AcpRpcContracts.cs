using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Workbench.Ai.Acp;

/// <summary>The agent side of ACP v1, including the authentication and session-choice extensions.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IAcpAgentRpc
{
    [MethodShape(Name = AcpMethods.Initialize)]
    Task<AcpInitializeResponse?> InitializeAsync(AcpInitializeRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.Authenticate)]
    Task<AcpEmpty?> AuthenticateAsync(AcpAuthenticateRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.Logout)]
    Task<AcpEmpty?> LogoutAsync(AcpEmpty parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.SessionNew)]
    Task<AcpNewSessionResponse?> NewSessionAsync(AcpNewSessionRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.SessionPrompt)]
    Task<AcpPromptResponse?> PromptAsync(AcpPromptRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.SessionSetMode)]
    Task<AcpEmpty?> SetModeAsync(AcpSetModeRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.SessionSetModel)]
    Task<AcpEmpty?> SetModelAsync(AcpSetModelRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.SessionSetConfigOption)]
    Task<AcpConfigOptionsUpdate?> SetConfigOptionAsync(AcpSetConfigOptionRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.SessionCancel)]
    void Cancel(AcpCancelNotification parameters);
}

/// <summary>The client requests and notifications an ACP agent may send to this IDE.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IAcpClientRpc
{
    [MethodShape(Name = AcpMethods.SessionUpdate)]
    void Update(AcpSessionNotification parameters);

    [MethodShape(Name = AcpMethods.AuthStatusUpdate)]
    void AuthStatusUpdate(AcpAuthStatusUpdate parameters);

    [MethodShape(Name = AcpMethods.SessionRequestPermission)]
    Task<AcpRequestPermissionResponse> RequestPermissionAsync(AcpRequestPermissionRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.ReadTextFile)]
    Task<AcpReadTextFileResponse> ReadTextFileAsync(AcpReadTextFileRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.WriteTextFile)]
    Task<AcpEmpty> WriteTextFileAsync(AcpWriteTextFileRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.TerminalCreate)]
    Task<AcpCreateTerminalResponse> CreateTerminalAsync(AcpCreateTerminalRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.TerminalOutput)]
    Task<AcpTerminalOutputResponse> TerminalOutputAsync(AcpTerminalRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.TerminalWaitForExit)]
    Task<AcpTerminalExitStatus> WaitForTerminalExitAsync(AcpTerminalRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.TerminalKill)]
    Task<AcpEmpty> KillTerminalAsync(AcpTerminalRequest parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = AcpMethods.TerminalRelease)]
    Task<AcpEmpty> ReleaseTerminalAsync(AcpTerminalRequest parameters, CancellationToken cancellationToken = default);
}
