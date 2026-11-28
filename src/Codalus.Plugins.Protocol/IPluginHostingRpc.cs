using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginHostingRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginHostingRpc
{
    [MethodShape(Name = HostingMethods.Resolve)]
    Task<HostingResolveResult> HostingResolveAsync(HostingResolveParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.Account)]
    Task<HostingAccountResult> HostingAccountAsync(HostingIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.SignIn)]
    Task<HostingAccountDto> HostingSignInAsync(HostingSignInParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.SignOut)]
    Task<EmptyResult> HostingSignOutAsync(HostingIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.RepositoryInfo)]
    Task<HostingRepositoryInfoDto> HostingRepositoryInfoAsync(HostingRepositoryParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.PullRequests)]
    Task<PullRequestsResult> HostingPullRequestsAsync(HostingPullRequestsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.PullRequest)]
    Task<PullRequestDetailsDto> HostingPullRequestAsync(HostingPullRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.Checkout)]
    Task<PullRequestCheckoutDto> HostingCheckoutAsync(HostingCheckoutParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.CreatePullRequest)]
    Task<PullRequestDto> HostingCreatePullRequestAsync(HostingCreatePullRequestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.BranchStatus)]
    Task<BranchStatusDto> HostingBranchStatusAsync(HostingBranchStatusParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.WorkItems)]
    Task<WorkItemsResult> HostingWorkItemsAsync(HostingWorkItemsParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.Owners)]
    Task<HostingOwnersResult> HostingOwnersAsync(HostingIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = HostingMethods.Publish)]
    Task<PublishedRepositoryDto> HostingPublishAsync(HostingPublishParams p, CancellationToken cancellationToken = default);

}
