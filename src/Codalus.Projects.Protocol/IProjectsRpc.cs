using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Projects.Protocol;

/// <summary>Typed RPC contract for the ProjectsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IProjectsRpc
{
    Task<InitializeResult> InitializeAsync(InitializeParams p, CancellationToken cancellationToken = default);

    Task<SolutionInfo> OpenSolutionAsync(OpenSolutionParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> CloseSolutionAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> TrustAsync(TrustParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> SetConfigurationAsync(SetConfigurationParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ReevaluateAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> RestoreAsync(RestoreParams p, CancellationToken cancellationToken = default);

    Task<ListDirectoryResult> ListDirectoryAsync(ListDirectoryParams p, CancellationToken cancellationToken = default);

    Task<FileOperationResult> CreateFileAsync(CreateFileParams p, CancellationToken cancellationToken = default);

    Task<FileOperationResult> CreateFolderAsync(CreateFolderParams p, CancellationToken cancellationToken = default);

    Task<FileOperationResult> RenameAsync(RenameParams p, CancellationToken cancellationToken = default);

    Task<FileOperationResult> MoveAsync(MoveParams p, CancellationToken cancellationToken = default);

    Task<FileOperationResult> DeleteAsync(DeleteParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> AddProjectAsync(AddProjectParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> RemoveProjectAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> AddSolutionFolderAsync(SolutionFolderParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> RenameSolutionFolderAsync(RenameSolutionFolderParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> RemoveSolutionFolderAsync(RemoveSolutionFolderParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> MoveInSolutionAsync(MoveInSolutionParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> AddProjectReferenceAsync(ProjectReferenceParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> RemoveProjectReferenceAsync(ProjectReferenceParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> SetActiveFrameworkAsync(SetActiveFrameworkParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> DesignTimeBuildAsync(DesignTimeBuildParams p, CancellationToken cancellationToken = default);

    Task<BuildResultInfo> BuildAsync(BuildParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> CancelBuildAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<RunInfo> RunInfoAsync(RunInfoParams p, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();

    Task<ProjectPropertiesResult> ProjectManagementGetPropertiesAsync(GetPropertiesParams p, CancellationToken cancellationToken = default);

    Task<SetPropertyResult> ProjectManagementSetPropertyAsync(SetPropertyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementAddReferenceAsync(ReferenceEditParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementRemoveReferenceAsync(ReferenceEditParams p, CancellationToken cancellationToken = default);

    Task<SolutionConfigurationsResult> ProjectManagementConfigurationsAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementSetProjectConfigurationAsync(SetProjectConfigurationParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementAddConfigurationAsync(SolutionConfigurationEditParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementRemoveConfigurationAsync(SolutionConfigurationEditParams p, CancellationToken cancellationToken = default);

    Task<SolutionDependenciesResult> ProjectManagementDependenciesAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementSetDependenciesAsync(SetDependenciesParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementUnloadAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementReloadAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementSaveFilterAsync(SaveFilterParams p, CancellationToken cancellationToken = default);

    Task<SdkInfoResult> ProjectManagementSdkInfoAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ProjectManagementSetGlobalJsonAsync(SetGlobalJsonParams p, CancellationToken cancellationToken = default);

    Task<BatchBuildResult> BuildDepthBatchAsync(BatchBuildParams p, CancellationToken cancellationToken = default);

    Task<UpToDateResult> BuildDepthUpToDateAsync(UpToDateParams p, CancellationToken cancellationToken = default);

    Task<BuildTimingsResult> BuildDepthTimingsAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<BuildEventsResult> BuildDepthGetBuildEventsAsync(BuildEventsParams p, CancellationToken cancellationToken = default);

    Task<BuildEventsResult> BuildDepthSetBuildEventsAsync(SetBuildEventsParams p, CancellationToken cancellationToken = default);

    Task<BinaryLogInfo> BuildDepthOpenBinaryLogAsync(OpenBinaryLogParams p, CancellationToken cancellationToken = default);

    Task<BinaryLogChildrenResult> BuildDepthBinaryLogChildrenAsync(BinaryLogChildrenParams p, CancellationToken cancellationToken = default);

    Task<SearchBinaryLogResult> BuildDepthSearchBinaryLogAsync(SearchBinaryLogParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> BuildDepthCloseBinaryLogAsync(CloseBinaryLogParams p, CancellationToken cancellationToken = default);

    Task<ItemInfoResult> ItemGetAsync(ItemParams p, CancellationToken cancellationToken = default);

    Task<ItemEditResult> ItemSetAsync(ItemSetParams p, CancellationToken cancellationToken = default);

    Task<ItemEditResult> ItemExcludeAsync(ItemPathsParams p, CancellationToken cancellationToken = default);

    Task<ItemEditResult> ItemIncludeAsync(ItemPathsParams p, CancellationToken cancellationToken = default);

    Task<ItemEditResult> ItemMoveAsync(MoveItemParams p, CancellationToken cancellationToken = default);

    Task<FileOperationResult> ItemAddExistingAsync(AddExistingItemsParams p, CancellationToken cancellationToken = default);

    Task<ListTreeResult> ItemListTreeAsync(ListTreeParams p, CancellationToken cancellationToken = default);

    Task<DiscoverProjectsResult> ItemDiscoverAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> ItemSetFolderProjectsAsync(SetFolderProjectsParams p, CancellationToken cancellationToken = default);

    Task<InstantiateTemplateResult> ItemInstantiateAsync(InstantiateTemplateParams p, CancellationToken cancellationToken = default);

    Task<EfStatusResult> EfStatusAsync(EfStatusParams p, CancellationToken cancellationToken = default);

    Task<EfContextsResult> EfContextsAsync(EfTarget p, CancellationToken cancellationToken = default);

    Task<EfContextInfoResult> EfContextInfoAsync(EfTarget p, CancellationToken cancellationToken = default);

    Task<EfMigrationsResult> EfMigrationsAsync(EfTarget p, CancellationToken cancellationToken = default);

    Task<EfFilesResult> EfAddMigrationAsync(EfAddMigrationParams p, CancellationToken cancellationToken = default);

    Task<EfFilesResult> EfRemoveMigrationAsync(EfRemoveMigrationParams p, CancellationToken cancellationToken = default);

    Task<EfScriptResult> EfScriptAsync(EfScriptParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> EfUpdateDatabaseAsync(EfUpdateDatabaseParams p, CancellationToken cancellationToken = default);

    Task<EfFilesResult> EfBundleAsync(EfBundleParams p, CancellationToken cancellationToken = default);

    Task<EfFilesResult> EfScaffoldAsync(EfScaffoldParams p, CancellationToken cancellationToken = default);

    Task<EfFilesResult> EfOptimizeAsync(EfOptimizeParams p, CancellationToken cancellationToken = default);

    Task<EfModelResult> EfModelAsync(EfTarget p, CancellationToken cancellationToken = default);

    Task<ScaffoldStatusResult> ScaffoldStatusAsync(ScaffoldStatusParams p, CancellationToken cancellationToken = default);

    Task<ScaffoldStatusResult> ScaffoldInstallAsync(ScaffoldInstallParams p, CancellationToken cancellationToken = default);

    Task<ScaffoldRunResult> ScaffoldRunAsync(ScaffoldRunParams p, CancellationToken cancellationToken = default);

    Task<ServiceReferencesResult> ServiceReferenceListAsync(ServiceReferencesParams p, CancellationToken cancellationToken = default);

    Task<ServiceReferenceEditResult> ServiceReferenceAddAsync(ServiceReferenceParams p, CancellationToken cancellationToken = default);

    Task<ServiceReferenceEditResult> ServiceReferenceUpdateAsync(ServiceReferenceParams p, CancellationToken cancellationToken = default);

    Task<ServiceReferenceEditResult> ServiceReferenceRemoveAsync(ServiceReferenceRemoveParams p, CancellationToken cancellationToken = default);

    Task<WcfToolStatusResult> WcfReferenceStatusAsync(WcfToolStatusParams p, CancellationToken cancellationToken = default);

    Task<WcfToolStatusResult> WcfReferenceInstallAsync(WcfToolInstallParams p, CancellationToken cancellationToken = default);

    Task<WcfReferencesResult> WcfReferenceListAsync(WcfReferencesParams p, CancellationToken cancellationToken = default);

    Task<WcfReferenceRunResult> WcfReferenceAddAsync(WcfReferenceParams p, CancellationToken cancellationToken = default);

    Task<WcfReferenceRunResult> WcfReferenceUpdateAsync(WcfReferenceParams p, CancellationToken cancellationToken = default);

    Task<WcfReferencesResult> WcfReferenceRemoveAsync(WcfReferenceRemoveParams p, CancellationToken cancellationToken = default);

    Task<PackageSearchResult> PackageSearchAsync(PackageSearchParams p, CancellationToken cancellationToken = default);

    Task<PackageDetails> PackageDetailsAsync(PackageDetailsParams p, CancellationToken cancellationToken = default);

    Task<PackageStatusResult> PackageStatusAsync(PackageStatusParams p, CancellationToken cancellationToken = default);

    Task<InstalledPackagesResult> PackageInstalledAsync(InstalledPackagesParams p, CancellationToken cancellationToken = default);

    Task<PackageWhyResult> PackageWhyAsync(PackageWhyParams p, CancellationToken cancellationToken = default);

    Task<PackageEditResult> PackageInstallAsync(PackageInstallParams p, CancellationToken cancellationToken = default);

    Task<PackageEditResult> PackageUninstallAsync(PackageUninstallParams p, CancellationToken cancellationToken = default);

    Task<PackageSourcesResult> PackageSourcesAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> PackageSetSourcesAsync(SetPackageSourcesParams p, CancellationToken cancellationToken = default);

    Task<PackageSignInResult> PackageSignInAsync(PackageSignInParams p, CancellationToken cancellationToken = default);

    Task<ToolsResult> PackageToolsAsync(EmptyParams p, CancellationToken cancellationToken = default);

    Task<ToolCommandResult> PackageToolCommandAsync(ToolCommandParams p, CancellationToken cancellationToken = default);

}
