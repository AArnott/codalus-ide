using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginCallbacks
{
    void RegisterCommand(CommandRegistrationParams p);

    void UnregisterCommand(CommandRegistrationParams p);

    Task<ExecuteCommandResult> ExecuteCommandInShellAsync(ExecuteCommandParams p, CancellationToken cancellationToken = default);

    Task<ShowNotificationResult> ShowNotificationAsync(ShowNotificationParams p, CancellationToken cancellationToken = default);

    Task<ShowQuickPickResult> ShowQuickPickAsync(ShowQuickPickParams p, CancellationToken cancellationToken = default);

    Task<ShowInputBoxResult> ShowInputBoxAsync(ShowInputBoxParams p, CancellationToken cancellationToken = default);

    void ProgressStart(ProgressStartParams p);

    void ProgressReport(ProgressReportParams p);

    void ProgressEnd(ProgressIdParams p);

    void OutputAppend(OutputParams p);

    void OutputClear(OutputParams p);

    void OutputShow(OutputParams p);

    void StatusBarUpdate(StatusBarUpdateParams p);

    void StatusBarRemove(StatusBarRemoveParams p);

    void TreeViewRefresh(TreeViewRefreshParams p);

    void MarkdownViewSet(MarkdownViewSetParams p);

    void ScmRegister(ScmProviderParams p);

    void ScmUpdate(ScmUpdateParams p);

    void ScmUnregister(ScmProviderParams p);

    void AuthRegister(AuthProviderParams p);

    void AuthUnregister(AuthProviderParams p);

    void AuthSessionsChanged(AuthProviderParams p);

    Task<AuthSessionResult> AuthGetSessionAsync(AuthGetSessionParams p, CancellationToken cancellationToken = default);

    void FsRegister(FsSchemeParams p);

    void FsUnregister(FsSchemeParams p);

    void FsChanged(FsChangedParams p);

    void ViewSet(ViewSetParams p);

    void CustomEditorSetText(CustomEditorTextParams p);

    void Log(LogParams p);

    Task<GetSolutionResult> ProposedWorkspaceGetSolutionAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<ProjectOutputDto> ProposedWorkspaceProjectOutputAsync(ProjectOutputParams p, CancellationToken cancellationToken = default);

    Task<WorkspacePackagesResult> ProposedWorkspacePackagesAsync(WorkspacePackagesParams p, CancellationToken cancellationToken = default);

    Task<WorkspacePropertiesResult> ProposedWorkspacePropertiesAsync(WorkspacePropertiesParams p, CancellationToken cancellationToken = default);

    Task<TestCandidatesResultDto> ProposedWorkspaceTestCandidatesAsync(DocumentUrisParams p, CancellationToken cancellationToken = default);

    Task<TypeOutlineResult> ProposedWorkspaceTypeOutlineAsync(TypeOutlineParamsDto p, CancellationToken cancellationToken = default);

    Task<BuildResultDto> ProposedBuildStartAsync(BuildStartParams p, CancellationToken cancellationToken = default);

    Task<DebugSessionDto> ProposedDebugLaunchAsync(DebugLaunchParams p, CancellationToken cancellationToken = default);

    Task<DebugSessionDto> ProposedDebugAttachAsync(DebugAttachParams p, CancellationToken cancellationToken = default);

    Task<DebugValueDto> ProposedDebugEvaluateAsync(DebugEvaluateParams p, CancellationToken cancellationToken = default);

    void ProposedDebugRegisterVisualizer(DebugVisualizerDto p);

    void ProposedDebugUnregisterVisualizer(DebugVisualizerIdParams p);

    Task<EmptyResult> ProposedDebugStopAsync(DebugSessionParams p, CancellationToken cancellationToken = default);

    Task<TerminalDto> ProposedTerminalCreateAsync(TerminalCreateParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProposedTerminalSendTextAsync(TerminalTextParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProposedTerminalKillAsync(TerminalIdParams p, CancellationToken cancellationToken = default);

    void ProposedTestsCreateController(TestControllerParams p);

    void ProposedTestsDisposeController(TestControllerIdParams p);

    void ProposedTestsUpdateItems(TestItemsUpdateParams p);

    void ProposedTestsUpdateProfiles(TestProfilesParams p);

    void ProposedTestsRunStarted(TestRunStartedParams p);

    void ProposedTestsRunUpdate(TestRunUpdateParams p);

    void ProposedTestsRunCoverage(TestRunCoverageParams p);

    void ProposedTestsRunEnded(TestRunIdParams p);

    void HostingRegisterProvider(HostingProviderParams p);

    void HostingUnregisterProvider(HostingProviderParams p);

    void HostingDeviceCode(HostingDeviceCodeParams p);

    void LanguageModelRegisterProvider(LanguageModelProviderParams p);

    void LanguageModelUnregisterProvider(LanguageModelProviderParams p);

    void LanguageModelChatPart(ChatPartParams p);

    void AiToolRegisterTool(AiToolParams p);

    void AiToolUnregisterTool(AiToolParams p);

    Task<SecretResult> HostingSecretsGetAsync(SecretParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> HostingSecretsStoreAsync(SecretParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> HostingSecretsDeleteAsync(SecretParams p, CancellationToken cancellationToken = default);

}
