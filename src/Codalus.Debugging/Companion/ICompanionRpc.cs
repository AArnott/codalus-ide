using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Debugging.Companion;

/// <summary>The internal debug companion's typed RPC contract.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ICompanionRpc
{
    Task InitializeAsync(CompanionInitializeParams parameters, CancellationToken cancellationToken = default);

    Task<TypeDisplayResult> TypeDisplayAsync(TypeDisplayParams parameters, CancellationToken cancellationToken = default);

    Task<DumpSummary> OpenDumpAsync(OpenDumpParams parameters, CancellationToken cancellationToken = default);

    Task<DumpHeapResult> DumpHeapAsync(DumpHeapParams parameters, CancellationToken cancellationToken = default);

    Task<ulong[]> DumpInstancesAsync(DumpInstancesParams parameters, CancellationToken cancellationToken = default);

    Task<DumpObject> DumpObjectAsync(DumpObjectParams parameters, CancellationToken cancellationToken = default);

    Task<bool> CloseDumpAsync(CloseDumpParams parameters, CancellationToken cancellationToken = default);

    Task<CreateDumpResult> CreateDumpAsync(CreateDumpParams parameters, CancellationToken cancellationToken = default);
}
