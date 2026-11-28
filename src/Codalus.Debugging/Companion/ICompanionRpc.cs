using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Debugging.Companion;

/// <summary>The internal debug companion's typed RPC contract.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ICompanionRpc
{
    [MethodShape(Name = CompanionMethods.Initialize)]
    Task InitializeAsync(CompanionInitializeParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.TypeDisplay)]
    Task<TypeDisplayResult> TypeDisplayAsync(TypeDisplayParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.OpenDump)]
    Task<DumpSummary> OpenDumpAsync(OpenDumpParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.DumpHeap)]
    Task<DumpHeapResult> DumpHeapAsync(DumpHeapParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.DumpInstances)]
    Task<ulong[]> DumpInstancesAsync(DumpInstancesParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.DumpObject)]
    Task<DumpObject> DumpObjectAsync(DumpObjectParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.CloseDump)]
    Task<bool> CloseDumpAsync(CloseDumpParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = CompanionMethods.CreateDump)]
    Task<CreateDumpResult> CreateDumpAsync(CreateDumpParams parameters, CancellationToken cancellationToken = default);
}
