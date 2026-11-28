using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginProposedRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginProposedRpc
{
    Task<TestRunResultDto> ProposedTestsRunAsync(TestRunParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProposedTestsRefreshAsync(TestControllerIdParams p, CancellationToken cancellationToken = default);

    Task<DebugVisualizerViewDto> ProposedDebugVisualizeAsync(DebugVisualizeParams p, CancellationToken cancellationToken = default);

    void ProposedWorkspaceSolutionChanged(EmptyParams p);

    void ProposedWorkspaceDocumentsChanged(DocumentUrisParams p);

    void ProposedBuildFinished(BuildFinishedParams p);

    void ProposedDebugEnded(DebugEndedParams p);

    void ProposedTerminalOutput(TerminalOutputParams p);

    void ProposedTerminalExited(TerminalExitedParams p);

}
