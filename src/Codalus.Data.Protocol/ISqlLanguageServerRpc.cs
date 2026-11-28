using Codalus.LanguageServices.Protocol;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Data.Protocol;

/// <summary>The built-in SQL language server's schema-context and formatting extensions to its markup contract.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ISqlLanguageServerRpc
{
    /// <summary>Updates the document's dialect and cached database schema.</summary>
    [MethodShape(Name = Methods.SqlContext)]
    void SqlContext(SqlContextParams parameters);

    /// <summary>Formats a T-SQL document when doing so preserves its content.</summary>
    [MethodShape(Name = Methods.Formatting)]
    Task<TextEdit[]> FormattingAsync(DocumentFormattingParams parameters, CancellationToken cancellationToken = default);
}
