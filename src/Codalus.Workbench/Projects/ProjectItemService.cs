using Codalus.Projects.Protocol;

namespace Codalus.Workbench.Projects;

/// <summary>
/// Project items (the Properties window, Include and Exclude, Add Existing Item and links), Show All Files, folder mode's
/// projects and <c>dotnet new</c> item templates, through the build host (ADR 0033). <see cref="Changed"/> fires after
/// every edit that changed a project file.
/// </summary>
public sealed class ProjectItemService(SolutionService solutions)
{

    /// <summary>A project file changed through this service. Any thread.</summary>
    public event EventHandler? Changed;

    public Task<ItemInfoResult> GetAsync(string project, string path, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemGetAsync(new ItemParams(project, path), rpcCancellationToken), cancellationToken);

    /// <summary>Changes the file's Build Action (<paramref name="itemType"/>, null: keep) and metadata (a null value: inherited).</summary>
    public Task<ItemEditResult> SetAsync(string project, string path, string? itemType, IReadOnlyDictionary<string, string?>? metadata, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemSetAsync(new ItemSetParams(project, path, itemType, metadata is null ? null : new Dictionary<string, string?>(metadata)), rpcCancellationToken), cancellationToken);

    public Task<ItemEditResult> ExcludeAsync(string project, IReadOnlyList<string> paths, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemExcludeAsync(new ItemPathsParams(project, [.. paths]), rpcCancellationToken), cancellationToken);

    public Task<ItemEditResult> IncludeAsync(string project, IReadOnlyList<string> paths, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemIncludeAsync(new ItemPathsParams(project, [.. paths]), rpcCancellationToken), cancellationToken);

    /// <summary>F#'s compile order (M36): moves the file's <c>Compile</c> item before or after <paramref name="target"/>'s.</summary>
    public Task<ItemEditResult> MoveAsync(string project, string path, string target, bool after, CancellationToken cancellationToken) =>
        EditAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemMoveAsync(new MoveItemParams(project, path, target, after), rpcCancellationToken), cancellationToken);

    /// <summary>Copies files into a folder of the project (or links them with <paramref name="asLink"/>).</summary>
    public async Task<FileOperationResult> AddExistingAsync(string project, string folder, IReadOnlyList<string> files, bool asLink, CancellationToken cancellationToken)
    {
        var result = await solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemAddExistingAsync(new AddExistingItemsParams(project, folder, [.. files], asLink), rpcCancellationToken), cancellationToken).ConfigureAwait(false);
        if (result.UpdatedFiles.Length > 0)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    /// <summary>
    /// Everything under a folder (Show All Files, the folder view); with <paramref name="folders"/>, going only into those
    /// folders below it (the others are listed without what is in them).
    /// </summary>
    public Task<ListTreeResult> ListTreeAsync(string path, CancellationToken cancellationToken, int? maxEntries = null, IReadOnlyCollection<string>? folders = null) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemListTreeAsync(new ListTreeParams(path, maxEntries, folders is null ? null : [.. folders]), rpcCancellationToken), cancellationToken);

    /// <summary>Folder mode: the project files under the folder.</summary>
    public async Task<IReadOnlyList<string>> DiscoverProjectsAsync(CancellationToken cancellationToken) =>
        (await solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemDiscoverAsync(new EmptyParams(), rpcCancellationToken), cancellationToken).ConfigureAwait(false)).Projects;

    /// <summary>Folder mode: the projects of the folder's in-memory solution.</summary>
    public Task SetFolderProjectsAsync(IReadOnlyList<string> projects, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemSetFolderProjectsAsync(new SetFolderProjectsParams([.. projects]), rpcCancellationToken), cancellationToken);

    /// <summary>Runs a <c>dotnet new</c> item template in the build host (trusted solutions only).</summary>
    public Task<InstantiateTemplateResult> InstantiateAsync(InstantiateTemplateParams parameters, CancellationToken cancellationToken) =>
        solutions.RequestAsync((rpc, rpcCancellationToken) => rpc.Attach<IProjectsRpc>().ItemInstantiateAsync(parameters, rpcCancellationToken), cancellationToken, TimeSpan.FromMinutes(3));

    private async Task<ItemEditResult> EditAsync(Func<Codalus.Rpc.JsonRpcConnection, CancellationToken, Task<ItemEditResult>> operation, CancellationToken cancellationToken)
    {
        var result = await solutions.RequestAsync(operation, cancellationToken).ConfigureAwait(false);
        if (result.Changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }
}
