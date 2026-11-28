using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginProposedRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginProposedRpc
{
    [MethodShape(Name = ProposedMethods.TestsRun)]
    Task<TestRunResultDto> ProposedTestsRunAsync(TestRunParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.TestsRefresh)]
    Task<EmptyResult> ProposedTestsRefreshAsync(TestControllerIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.DebugVisualize)]
    Task<DebugVisualizerViewDto> ProposedDebugVisualizeAsync(DebugVisualizeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.WorkspaceSolutionChanged)]
    void ProposedWorkspaceSolutionChanged(EmptyParams p);

    [MethodShape(Name = ProposedMethods.WorkspaceDocumentsChanged)]
    void ProposedWorkspaceDocumentsChanged(DocumentUrisParams p);

    [MethodShape(Name = ProposedMethods.BuildFinished)]
    void ProposedBuildFinished(BuildFinishedParams p);

    [MethodShape(Name = ProposedMethods.DebugEnded)]
    void ProposedDebugEnded(DebugEndedParams p);

    [MethodShape(Name = ProposedMethods.TerminalOutput)]
    void ProposedTerminalOutput(TerminalOutputParams p);

    [MethodShape(Name = ProposedMethods.TerminalExited)]
    void ProposedTerminalExited(TerminalExitedParams p);

}
