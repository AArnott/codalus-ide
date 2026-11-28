using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Plugins.Protocol;

/// <summary>Typed RPC contract for the PluginHostingRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IPluginHostingRpc
{
    Task<HostingResolveResult> HostingResolveAsync(HostingResolveParams p, CancellationToken cancellationToken = default);

    Task<HostingAccountResult> HostingAccountAsync(HostingIdParams p, CancellationToken cancellationToken = default);

    Task<HostingAccountDto> HostingSignInAsync(HostingSignInParams p, CancellationToken cancellationToken = default);

    Task<EmptyResult> HostingSignOutAsync(HostingIdParams p, CancellationToken cancellationToken = default);

    Task<HostingRepositoryInfoDto> HostingRepositoryInfoAsync(HostingRepositoryParams p, CancellationToken cancellationToken = default);

    Task<PullRequestsResult> HostingPullRequestsAsync(HostingPullRequestsParams p, CancellationToken cancellationToken = default);

    Task<PullRequestDetailsDto> HostingPullRequestAsync(HostingPullRequestParams p, CancellationToken cancellationToken = default);

    Task<PullRequestCheckoutDto> HostingCheckoutAsync(HostingCheckoutParams p, CancellationToken cancellationToken = default);

    Task<PullRequestDto> HostingCreatePullRequestAsync(HostingCreatePullRequestParams p, CancellationToken cancellationToken = default);

    Task<BranchStatusDto> HostingBranchStatusAsync(HostingBranchStatusParams p, CancellationToken cancellationToken = default);

    Task<WorkItemsResult> HostingWorkItemsAsync(HostingWorkItemsParams p, CancellationToken cancellationToken = default);

    Task<HostingOwnersResult> HostingOwnersAsync(HostingIdParams p, CancellationToken cancellationToken = default);

    Task<PublishedRepositoryDto> HostingPublishAsync(HostingPublishParams p, CancellationToken cancellationToken = default);

}
