using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginCallbacks
{
    [MethodShape(Name = PluginMethods.RegisterCommand)]
    void RegisterCommand(CommandRegistrationParams p);

    [MethodShape(Name = PluginMethods.UnregisterCommand)]
    void UnregisterCommand(CommandRegistrationParams p);

    [MethodShape(Name = PluginMethods.ExecuteCommandInShell)]
    Task<ExecuteCommandResult> ExecuteCommandInShellAsync(ExecuteCommandParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ShowNotification)]
    Task<ShowNotificationResult> ShowNotificationAsync(ShowNotificationParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ShowQuickPick)]
    Task<ShowQuickPickResult> ShowQuickPickAsync(ShowQuickPickParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ShowInputBox)]
    Task<ShowInputBoxResult> ShowInputBoxAsync(ShowInputBoxParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.ProgressStart)]
    void ProgressStart(ProgressStartParams p);

    [MethodShape(Name = PluginMethods.ProgressReport)]
    void ProgressReport(ProgressReportParams p);

    [MethodShape(Name = PluginMethods.ProgressEnd)]
    void ProgressEnd(ProgressIdParams p);

    [MethodShape(Name = PluginMethods.OutputAppend)]
    void OutputAppend(OutputParams p);

    [MethodShape(Name = PluginMethods.OutputClear)]
    void OutputClear(OutputParams p);

    [MethodShape(Name = PluginMethods.OutputShow)]
    void OutputShow(OutputParams p);

    [MethodShape(Name = PluginMethods.StatusBarUpdate)]
    void StatusBarUpdate(StatusBarUpdateParams p);

    [MethodShape(Name = PluginMethods.StatusBarRemove)]
    void StatusBarRemove(StatusBarRemoveParams p);

    [MethodShape(Name = PluginMethods.TreeViewRefresh)]
    void TreeViewRefresh(TreeViewRefreshParams p);

    [MethodShape(Name = PluginMethods.MarkdownViewSet)]
    void MarkdownViewSet(MarkdownViewSetParams p);

    [MethodShape(Name = PluginMethods.ScmRegister)]
    void ScmRegister(ScmProviderParams p);

    [MethodShape(Name = PluginMethods.ScmUpdate)]
    void ScmUpdate(ScmUpdateParams p);

    [MethodShape(Name = PluginMethods.ScmUnregister)]
    void ScmUnregister(ScmProviderParams p);

    [MethodShape(Name = PluginMethods.AuthRegister)]
    void AuthRegister(AuthProviderParams p);

    [MethodShape(Name = PluginMethods.AuthUnregister)]
    void AuthUnregister(AuthProviderParams p);

    [MethodShape(Name = PluginMethods.AuthSessionsChanged)]
    void AuthSessionsChanged(AuthProviderParams p);

    [MethodShape(Name = PluginMethods.AuthGetSession)]
    Task<AuthSessionResult> AuthGetSessionAsync(AuthGetSessionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PluginMethods.FsRegister)]
    void FsRegister(FsSchemeParams p);

    [MethodShape(Name = PluginMethods.FsUnregister)]
    void FsUnregister(FsSchemeParams p);

    [MethodShape(Name = PluginMethods.FsChanged)]
    void FsChanged(FsChangedParams p);

    [MethodShape(Name = PluginMethods.ViewSet)]
    void ViewSet(ViewSetParams p);

    [MethodShape(Name = PluginMethods.CustomEditorSetText)]
    void CustomEditorSetText(CustomEditorTextParams p);

    [MethodShape(Name = PluginMethods.Log)]
    void Log(LogParams p);

    [MethodShape(Name = ProposedMethods.WorkspaceGetSolution)]
    Task<GetSolutionResult> ProposedWorkspaceGetSolutionAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.WorkspaceProjectOutput)]
    Task<ProjectOutputDto> ProposedWorkspaceProjectOutputAsync(ProjectOutputParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.WorkspacePackages)]
    Task<WorkspacePackagesResult> ProposedWorkspacePackagesAsync(WorkspacePackagesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.WorkspaceProperties)]
    Task<WorkspacePropertiesResult> ProposedWorkspacePropertiesAsync(WorkspacePropertiesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.WorkspaceTestCandidates)]
    Task<TestCandidatesResultDto> ProposedWorkspaceTestCandidatesAsync(DocumentUrisParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.WorkspaceTypeOutline)]
    Task<TypeOutlineResult> ProposedWorkspaceTypeOutlineAsync(TypeOutlineParamsDto p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.BuildStart)]
    Task<BuildResultDto> ProposedBuildStartAsync(BuildStartParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.DebugLaunch)]
    Task<DebugSessionDto> ProposedDebugLaunchAsync(DebugLaunchParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.DebugAttach)]
    Task<DebugSessionDto> ProposedDebugAttachAsync(DebugAttachParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.DebugEvaluate)]
    Task<DebugValueDto> ProposedDebugEvaluateAsync(DebugEvaluateParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.DebugRegisterVisualizer)]
    void ProposedDebugRegisterVisualizer(DebugVisualizerDto p);

    [MethodShape(Name = ProposedMethods.DebugUnregisterVisualizer)]
    void ProposedDebugUnregisterVisualizer(DebugVisualizerIdParams p);

    [MethodShape(Name = ProposedMethods.DebugStop)]
    Task<EmptyResult> ProposedDebugStopAsync(DebugSessionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.TerminalCreate)]
    Task<TerminalDto> ProposedTerminalCreateAsync(TerminalCreateParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.TerminalSendText)]
    Task<EmptyResult> ProposedTerminalSendTextAsync(TerminalTextParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.TerminalKill)]
    Task<EmptyResult> ProposedTerminalKillAsync(TerminalIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProposedMethods.TestsCreateController)]
    void ProposedTestsCreateController(TestControllerParams p);

    [MethodShape(Name = ProposedMethods.TestsDisposeController)]
    void ProposedTestsDisposeController(TestControllerIdParams p);

    [MethodShape(Name = ProposedMethods.TestsUpdateItems)]
    void ProposedTestsUpdateItems(TestItemsUpdateParams p);

    [MethodShape(Name = ProposedMethods.TestsUpdateProfiles)]
    void ProposedTestsUpdateProfiles(TestProfilesParams p);

    [MethodShape(Name = ProposedMethods.TestsRunStarted)]
    void ProposedTestsRunStarted(TestRunStartedParams p);

    [MethodShape(Name = ProposedMethods.TestsRunUpdate)]
    void ProposedTestsRunUpdate(TestRunUpdateParams p);

    [MethodShape(Name = ProposedMethods.TestsRunCoverage)]
    void ProposedTestsRunCoverage(TestRunCoverageParams p);

    [MethodShape(Name = ProposedMethods.TestsRunEnded)]
    void ProposedTestsRunEnded(TestRunIdParams p);

    [MethodShape(Name = HostingMethods.RegisterProvider)]
    void HostingRegisterProvider(HostingProviderParams p);

    [MethodShape(Name = HostingMethods.UnregisterProvider)]
    void HostingUnregisterProvider(HostingProviderParams p);

    [MethodShape(Name = HostingMethods.DeviceCode)]
    void HostingDeviceCode(HostingDeviceCodeParams p);

    [MethodShape(Name = LanguageModelMethods.RegisterProvider)]
    void LanguageModelRegisterProvider(LanguageModelProviderParams p);

    [MethodShape(Name = LanguageModelMethods.UnregisterProvider)]
    void LanguageModelUnregisterProvider(LanguageModelProviderParams p);

    [MethodShape(Name = LanguageModelMethods.ChatPart)]
    void LanguageModelChatPart(ChatPartParams p);

    [MethodShape(Name = AiToolMethods.RegisterTool)]
    void AiToolRegisterTool(AiToolParams p);

    [MethodShape(Name = AiToolMethods.UnregisterTool)]
    void AiToolUnregisterTool(AiToolParams p);

    [MethodShape(Name = HostingMethods.SecretsGet)]
    Task<SecretResult> HostingSecretsGetAsync(SecretParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.SecretsStore)]
    Task<EmptyResult> HostingSecretsStoreAsync(SecretParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.SecretsDelete)]
    Task<EmptyResult> HostingSecretsDeleteAsync(SecretParams p, CancellationToken cancellationToken = default);

}
