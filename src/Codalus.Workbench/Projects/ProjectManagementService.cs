using Codalus.Projects.Protocol;

namespace Codalus.Workbench.Projects;

/// <summary>
/// Project properties, references, configurations, build dependencies, load/unload, solution filters and SDKs, through
/// the build host (ADR 0013). <see cref="Changed"/> fires after every edit so the views that show them refresh.
/// </summary>
public sealed class ProjectManagementService(SolutionService solutions)
{

    /// <summary>Something this service changed (a property, a reference, the solution's configurations…). Any thread.</summary>
    public event EventHandler? Changed;

    public Task<ProjectPropertiesResult> GetPropertiesAsync(string project, IReadOnlyList<string> names, string? configuration, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementGetPropertiesAsync(new GetPropertiesParams(project, [.. names], configuration), rpcCancellationToken), cancellationToken);

    /// <summary>Sets a property (null: removes the project file's value in that scope). Returns whether the file changed.</summary>
    public async Task<bool> SetPropertyAsync(string project, string name, string? value, string? configuration, CancellationToken cancellationToken)
    {
        var result = await solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementSetPropertyAsync(new SetPropertyParams(project, name, value, configuration), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        if (result.Changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return result.Changed;
    }

    public Task AddReferenceAsync(string project, string kind, string path, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementAddReferenceAsync(new ReferenceEditParams(project, kind, path), rpcCancellationToken), cancellationToken);

    public Task RemoveReferenceAsync(string project, string kind, string path, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementRemoveReferenceAsync(new ReferenceEditParams(project, kind, path), rpcCancellationToken), cancellationToken);

    public Task<SolutionConfigurationsResult> GetConfigurationsAsync(CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementConfigurationsAsync(new EmptyParams(), rpcCancellationToken), cancellationToken);

    public Task SetProjectConfigurationAsync(SetProjectConfigurationParams parameters, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementSetProjectConfigurationAsync(parameters, rpcCancellationToken), cancellationToken);

    public Task AddConfigurationAsync(string dimension, string name, string? copyFrom, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementAddConfigurationAsync(new SolutionConfigurationEditParams(dimension, name, copyFrom), rpcCancellationToken), cancellationToken);

    public Task RemoveConfigurationAsync(string dimension, string name, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementRemoveConfigurationAsync(new SolutionConfigurationEditParams(dimension, name), rpcCancellationToken), cancellationToken);

    public async Task<IReadOnlyList<ProjectDependencies>> GetDependenciesAsync(CancellationToken cancellationToken) =>
        (await solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementDependenciesAsync(new EmptyParams(), rpcCancellationToken), cancellationToken).ConfigureAwait(false)).Projects;

    public Task SetDependenciesAsync(string project, IReadOnlyList<string> dependsOn, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementSetDependenciesAsync(new SetDependenciesParams(project, [.. dependsOn]), rpcCancellationToken), cancellationToken);

    public Task UnloadAsync(string project, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementUnloadAsync(new ProjectPathParams(project), rpcCancellationToken), cancellationToken);

    public Task ReloadAsync(string project, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementReloadAsync(new ProjectPathParams(project), rpcCancellationToken), cancellationToken);

    public Task SaveFilterAsync(string path, IReadOnlyList<string>? projects, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementSaveFilterAsync(new SaveFilterParams(path, projects is null ? null : [.. projects]), rpcCancellationToken), cancellationToken);

    public Task<SdkInfoResult> GetSdkInfoAsync(CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementSdkInfoAsync(new EmptyParams(), rpcCancellationToken), cancellationToken);

    public Task SetGlobalJsonAsync(string? version, string? rollForward, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ProjectManagementSetGlobalJsonAsync(new SetGlobalJsonParams(version, rollForward), rpcCancellationToken), cancellationToken);

    private async Task EditAsync(Func<Codalus.Rpc.JsonRpcConnection, CancellationToken, Task<EmptyResult>> operation, CancellationToken cancellationToken)
    {
        await solutions.RequestAsync(operation, cancellationToken).ConfigureAwait(false);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The build order: each project after the projects it references and the solution dependencies it declares
    /// (a stable topological order; cycles keep the solution's order).
    /// </summary>
    public static IReadOnlyList<string> BuildOrder(IReadOnlyList<string> projects, IReadOnlyDictionary<string, ProjectInfo> evaluated, IReadOnlyList<ProjectDependencies> dependencies)
    {
        var edges = projects.ToDictionary(p => p, _ => new List<string>(), SolutionService.PathComparer);
        foreach (var project in projects)
        {
            if (evaluated.TryGetValue(project, out var info))
            {
                edges[project].AddRange(info.References.Where(r => r.Kind == ReferenceKinds.Project && r.Path is not null && edges.ContainsKey(r.Path)).Select(r => r.Path!));
            }

            if (dependencies.FirstOrDefault(d => SolutionService.PathComparer.Equals(d.Project, project)) is { } declared)
            {
                edges[project].AddRange(declared.DependsOn.Where(edges.ContainsKey));
            }
        }

        var order = new List<string>();
        var state = new Dictionary<string, int>(SolutionService.PathComparer);
        void Visit(string project)
        {
            if (state.GetValueOrDefault(project) != 0)
            {
                return; // done, or on the stack (a cycle)
            }

            state[project] = 1;
            foreach (var dependency in edges[project].Distinct(SolutionService.PathComparer))
            {
                Visit(dependency);
            }

            state[project] = 2;
            order.Add(project);
        }

        foreach (var project in projects)
        {
            Visit(project);
        }

        return order;
    }
}
