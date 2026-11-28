using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Data.Protocol;

/// <summary>Typed RPC contract for the DataRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IDataRpc
{
    [MethodShape(Name = DataMethods.Initialize)]
    Task<DataInitializeResult> InitializeAsync(DataInitializeParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Connect)]
    Task<ConnectResult> ConnectAsync(ConnectParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Disconnect)]
    Task<DataEmpty> DisconnectAsync(ConnectionIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Test)]
    Task<TestResult> TestAsync(TestParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Databases)]
    Task<DatabasesResult> DatabasesAsync(ConnectionIdParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Schema)]
    Task<SchemaResult> SchemaAsync(SchemaParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Read)]
    Task<ReadResult> ReadAsync(ReadParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Count)]
    Task<CountResult> CountAsync(CountParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Commit)]
    Task<CommitResult> CommitAsync(CommitParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Execute)]
    Task<ExecuteResult> ExecuteAsync(ExecuteParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.CloseSession)]
    Task<DataEmpty> CloseSessionAsync(SessionParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Export)]
    Task<TransferResult> ExportAsync(ExportParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Import)]
    Task<TransferResult> ImportAsync(ImportParams p, CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Shutdown)]
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = DataMethods.Exit)]
    void ExitNotification();

}
