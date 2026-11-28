using Codalus.Debugging.Companion;
using Codalus.Rpc;

namespace Codalus.Debugging.Host;

/// <summary>Runs metadata and dump inspection away from the RPC dispatcher.</summary>
internal sealed class CompanionServer(TypeAttributes attributes, Dumps dumps) : ICompanionRpc
{
    public Task InitializeAsync(CompanionInitializeParams parameters, CancellationToken cancellationToken)
    {
        if (parameters.ProtocolVersion != CompanionMethods.ProtocolVersion)
        {
            throw new JsonRpcHandlerException(JsonRpcConnection.InvalidParams, $"Unsupported debug companion protocol {parameters.ProtocolVersion}; expected {CompanionMethods.ProtocolVersion}.");
        }

        return Task.CompletedTask;
    }

    public Task<TypeDisplayResult> TypeDisplayAsync(TypeDisplayParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => attributes.Find(parameters.TypeName, parameters.Modules), cancellationToken);

    public Task<DumpSummary> OpenDumpAsync(OpenDumpParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => dumps.Open(parameters.Path), cancellationToken);

    public Task<DumpHeapResult> DumpHeapAsync(DumpHeapParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => dumps.Heap(parameters.Id, parameters.Top), cancellationToken);

    public Task<ulong[]> DumpInstancesAsync(DumpInstancesParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => dumps.Instances(parameters.Id, parameters.MethodTable, parameters.Max), cancellationToken);

    public Task<DumpObject> DumpObjectAsync(DumpObjectParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => dumps.Object(parameters.Id, parameters.Address), cancellationToken);

    public Task<bool> CloseDumpAsync(CloseDumpParams parameters, CancellationToken cancellationToken) =>
        Task.FromResult(dumps.Close(parameters.Id));

    public Task<CreateDumpResult> CreateDumpAsync(CreateDumpParams parameters, CancellationToken cancellationToken) =>
        Dumps.CreateAsync(parameters.ProcessId, parameters.Path, parameters.Kind, Dumps.DumpTimeout, cancellationToken);
}
