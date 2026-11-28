using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Projects.Protocol;

/// <summary>Typed RPC contract for the ProjectsRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IProjectsRpc
{
    [MethodShape(Name = ProjectMethods.Initialize)]
    Task<InitializeResult> InitializeAsync(InitializeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.OpenSolution)]
    Task<SolutionInfo> OpenSolutionAsync(OpenSolutionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.CloseSolution)]
    Task<EmptyResult> CloseSolutionAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Trust)]
    Task<EmptyResult> TrustAsync(TrustParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.SetConfiguration)]
    Task<EmptyResult> SetConfigurationAsync(SetConfigurationParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Reevaluate)]
    Task<EmptyResult> ReevaluateAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Restore)]
    Task<EmptyResult> RestoreAsync(RestoreParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.ListDirectory)]
    Task<ListDirectoryResult> ListDirectoryAsync(ListDirectoryParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.CreateFile)]
    Task<FileOperationResult> CreateFileAsync(CreateFileParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.CreateFolder)]
    Task<FileOperationResult> CreateFolderAsync(CreateFolderParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Rename)]
    Task<FileOperationResult> RenameAsync(RenameParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Move)]
    Task<FileOperationResult> MoveAsync(MoveParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Delete)]
    Task<FileOperationResult> DeleteAsync(DeleteParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.AddProject)]
    Task<EmptyResult> AddProjectAsync(AddProjectParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.RemoveProject)]
    Task<EmptyResult> RemoveProjectAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.AddSolutionFolder)]
    Task<EmptyResult> AddSolutionFolderAsync(SolutionFolderParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.RenameSolutionFolder)]
    Task<EmptyResult> RenameSolutionFolderAsync(RenameSolutionFolderParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.RemoveSolutionFolder)]
    Task<EmptyResult> RemoveSolutionFolderAsync(RemoveSolutionFolderParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.MoveInSolution)]
    Task<EmptyResult> MoveInSolutionAsync(MoveInSolutionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.AddProjectReference)]
    Task<EmptyResult> AddProjectReferenceAsync(ProjectReferenceParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.RemoveProjectReference)]
    Task<EmptyResult> RemoveProjectReferenceAsync(ProjectReferenceParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.SetActiveFramework)]
    Task<EmptyResult> SetActiveFrameworkAsync(SetActiveFrameworkParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.DesignTimeBuild)]
    Task<EmptyResult> DesignTimeBuildAsync(DesignTimeBuildParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Build)]
    Task<BuildResultInfo> BuildAsync(BuildParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.CancelBuild)]
    Task<EmptyResult> CancelBuildAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.RunInfo)]
    Task<RunInfo> RunInfoAsync(RunInfoParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectMethods.Exit)]
    void ExitNotification();

    [MethodShape(Name = ProjectManagementMethods.GetProperties)]
    Task<ProjectPropertiesResult> ProjectManagementGetPropertiesAsync(GetPropertiesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.SetProperty)]
    Task<SetPropertyResult> ProjectManagementSetPropertyAsync(SetPropertyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.AddReference)]
    Task<EmptyResult> ProjectManagementAddReferenceAsync(ReferenceEditParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.RemoveReference)]
    Task<EmptyResult> ProjectManagementRemoveReferenceAsync(ReferenceEditParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.Configurations)]
    Task<SolutionConfigurationsResult> ProjectManagementConfigurationsAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.SetProjectConfiguration)]
    Task<EmptyResult> ProjectManagementSetProjectConfigurationAsync(SetProjectConfigurationParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.AddConfiguration)]
    Task<EmptyResult> ProjectManagementAddConfigurationAsync(SolutionConfigurationEditParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.RemoveConfiguration)]
    Task<EmptyResult> ProjectManagementRemoveConfigurationAsync(SolutionConfigurationEditParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.Dependencies)]
    Task<SolutionDependenciesResult> ProjectManagementDependenciesAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.SetDependencies)]
    Task<EmptyResult> ProjectManagementSetDependenciesAsync(SetDependenciesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.Unload)]
    Task<EmptyResult> ProjectManagementUnloadAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.Reload)]
    Task<EmptyResult> ProjectManagementReloadAsync(ProjectPathParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.SaveFilter)]
    Task<EmptyResult> ProjectManagementSaveFilterAsync(SaveFilterParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.SdkInfo)]
    Task<SdkInfoResult> ProjectManagementSdkInfoAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ProjectManagementMethods.SetGlobalJson)]
    Task<EmptyResult> ProjectManagementSetGlobalJsonAsync(SetGlobalJsonParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.Batch)]
    Task<BatchBuildResult> BuildDepthBatchAsync(BatchBuildParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.UpToDate)]
    Task<UpToDateResult> BuildDepthUpToDateAsync(UpToDateParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.Timings)]
    Task<BuildTimingsResult> BuildDepthTimingsAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.GetBuildEvents)]
    Task<BuildEventsResult> BuildDepthGetBuildEventsAsync(BuildEventsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.SetBuildEvents)]
    Task<BuildEventsResult> BuildDepthSetBuildEventsAsync(SetBuildEventsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.OpenBinaryLog)]
    Task<BinaryLogInfo> BuildDepthOpenBinaryLogAsync(OpenBinaryLogParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.BinaryLogChildren)]
    Task<BinaryLogChildrenResult> BuildDepthBinaryLogChildrenAsync(BinaryLogChildrenParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.SearchBinaryLog)]
    Task<SearchBinaryLogResult> BuildDepthSearchBinaryLogAsync(SearchBinaryLogParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = BuildDepthMethods.CloseBinaryLog)]
    Task<EmptyResult> BuildDepthCloseBinaryLogAsync(CloseBinaryLogParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Get)]
    Task<ItemInfoResult> ItemGetAsync(ItemParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Set)]
    Task<ItemEditResult> ItemSetAsync(ItemSetParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Exclude)]
    Task<ItemEditResult> ItemExcludeAsync(ItemPathsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Include)]
    Task<ItemEditResult> ItemIncludeAsync(ItemPathsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Move)]
    Task<ItemEditResult> ItemMoveAsync(MoveItemParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.AddExisting)]
    Task<FileOperationResult> ItemAddExistingAsync(AddExistingItemsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.ListTree)]
    Task<ListTreeResult> ItemListTreeAsync(ListTreeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Discover)]
    Task<DiscoverProjectsResult> ItemDiscoverAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.SetFolderProjects)]
    Task<EmptyResult> ItemSetFolderProjectsAsync(SetFolderProjectsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ItemMethods.Instantiate)]
    Task<InstantiateTemplateResult> ItemInstantiateAsync(InstantiateTemplateParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Status)]
    Task<EfStatusResult> EfStatusAsync(EfStatusParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Contexts)]
    Task<EfContextsResult> EfContextsAsync(EfTarget p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.ContextInfo)]
    Task<EfContextInfoResult> EfContextInfoAsync(EfTarget p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Migrations)]
    Task<EfMigrationsResult> EfMigrationsAsync(EfTarget p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.AddMigration)]
    Task<EfFilesResult> EfAddMigrationAsync(EfAddMigrationParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.RemoveMigration)]
    Task<EfFilesResult> EfRemoveMigrationAsync(EfRemoveMigrationParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Script)]
    Task<EfScriptResult> EfScriptAsync(EfScriptParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.UpdateDatabase)]
    Task<EmptyResult> EfUpdateDatabaseAsync(EfUpdateDatabaseParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Bundle)]
    Task<EfFilesResult> EfBundleAsync(EfBundleParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Scaffold)]
    Task<EfFilesResult> EfScaffoldAsync(EfScaffoldParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Optimize)]
    Task<EfFilesResult> EfOptimizeAsync(EfOptimizeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = EfMethods.Model)]
    Task<EfModelResult> EfModelAsync(EfTarget p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ScaffoldMethods.Status)]
    Task<ScaffoldStatusResult> ScaffoldStatusAsync(ScaffoldStatusParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ScaffoldMethods.Install)]
    Task<ScaffoldStatusResult> ScaffoldInstallAsync(ScaffoldInstallParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ScaffoldMethods.Run)]
    Task<ScaffoldRunResult> ScaffoldRunAsync(ScaffoldRunParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ServiceReferenceMethods.List)]
    Task<ServiceReferencesResult> ServiceReferenceListAsync(ServiceReferencesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ServiceReferenceMethods.Add)]
    Task<ServiceReferenceEditResult> ServiceReferenceAddAsync(ServiceReferenceParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ServiceReferenceMethods.Update)]
    Task<ServiceReferenceEditResult> ServiceReferenceUpdateAsync(ServiceReferenceParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = ServiceReferenceMethods.Remove)]
    Task<ServiceReferenceEditResult> ServiceReferenceRemoveAsync(ServiceReferenceRemoveParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = WcfReferenceMethods.Status)]
    Task<WcfToolStatusResult> WcfReferenceStatusAsync(WcfToolStatusParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = WcfReferenceMethods.Install)]
    Task<WcfToolStatusResult> WcfReferenceInstallAsync(WcfToolInstallParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = WcfReferenceMethods.List)]
    Task<WcfReferencesResult> WcfReferenceListAsync(WcfReferencesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = WcfReferenceMethods.Add)]
    Task<WcfReferenceRunResult> WcfReferenceAddAsync(WcfReferenceParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = WcfReferenceMethods.Update)]
    Task<WcfReferenceRunResult> WcfReferenceUpdateAsync(WcfReferenceParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = WcfReferenceMethods.Remove)]
    Task<WcfReferencesResult> WcfReferenceRemoveAsync(WcfReferenceRemoveParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Search)]
    Task<PackageSearchResult> PackageSearchAsync(PackageSearchParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Details)]
    Task<PackageDetails> PackageDetailsAsync(PackageDetailsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Status)]
    Task<PackageStatusResult> PackageStatusAsync(PackageStatusParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Installed)]
    Task<InstalledPackagesResult> PackageInstalledAsync(InstalledPackagesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Why)]
    Task<PackageWhyResult> PackageWhyAsync(PackageWhyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Install)]
    Task<PackageEditResult> PackageInstallAsync(PackageInstallParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Uninstall)]
    Task<PackageEditResult> PackageUninstallAsync(PackageUninstallParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Sources)]
    Task<PackageSourcesResult> PackageSourcesAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.SetSources)]
    Task<EmptyResult> PackageSetSourcesAsync(SetPackageSourcesParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.SignIn)]
    Task<PackageSignInResult> PackageSignInAsync(PackageSignInParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.Tools)]
    Task<ToolsResult> PackageToolsAsync(EmptyParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = PackageMethods.ToolCommand)]
    Task<ToolCommandResult> PackageToolCommandAsync(ToolCommandParams p, CancellationToken cancellationToken = default);

}
