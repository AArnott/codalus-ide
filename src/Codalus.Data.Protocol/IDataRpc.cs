using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Data.Protocol;

/// <summary>Typed RPC contract for the DataRpc endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IDataRpc
{
    Task<DataInitializeResult> InitializeAsync(DataInitializeParams p, CancellationToken cancellationToken = default);

    Task<ConnectResult> ConnectAsync(ConnectParams p, CancellationToken cancellationToken = default);

    Task<DataEmpty> DisconnectAsync(ConnectionIdParams p, CancellationToken cancellationToken = default);

    Task<TestResult> TestAsync(TestParams p, CancellationToken cancellationToken = default);

    Task<DatabasesResult> DatabasesAsync(ConnectionIdParams p, CancellationToken cancellationToken = default);

    Task<SchemaResult> SchemaAsync(SchemaParams p, CancellationToken cancellationToken = default);

    Task<ReadResult> ReadAsync(ReadParams p, CancellationToken cancellationToken = default);

    Task<CountResult> CountAsync(CountParams p, CancellationToken cancellationToken = default);

    Task<CommitResult> CommitAsync(CommitParams p, CancellationToken cancellationToken = default);

    Task<ExecuteResult> ExecuteAsync(ExecuteParams p, CancellationToken cancellationToken = default);

    Task<DataEmpty> CloseSessionAsync(SessionParams p, CancellationToken cancellationToken = default);

    Task<TransferResult> ExportAsync(ExportParams p, CancellationToken cancellationToken = default);

    Task<TransferResult> ImportAsync(ImportParams p, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);

    void ExitNotification();

}
