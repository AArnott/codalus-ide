using System.Text.Json;
using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.LanguageServices.Protocol;

/// <summary>The common lifecycle and document synchronization contract of language servers.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ILanguageServerLifecycleRpc
{
    Task<InitializeResult> InitializeAsync(InitializeParams parameters, CancellationToken cancellationToken = default);

    void Initialized(EmptyObject parameters);

    Task<JsonElement?> ShutdownAsync(CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.Exit)]
    void ExitNotification();

    [MethodShape(Name = Methods.DidChangeConfiguration)]
    void DidChangeConfiguration(DidChangeConfigurationParams parameters);

    [MethodShape(Name = Methods.DidOpen)]
    void DidOpen(DidOpenTextDocumentParams parameters);

    [MethodShape(Name = Methods.DidChange)]
    void DidChange(DidChangeTextDocumentParams parameters);

    [MethodShape(Name = Methods.DidClose)]
    void DidClose(DidCloseTextDocumentParams parameters);

    [MethodShape(Name = Methods.DidSave)]
    void DidSave(DidSaveTextDocumentParams parameters);
}

/// <summary>The features implemented by the built-in markup server.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IMarkupLanguageServerRpc : ILanguageServerLifecycleRpc
{
    [MethodShape(Name = Methods.Completion)]
    Task<CompletionList> CompletionAsync(CompletionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.Hover)]
    Task<Hover?> HoverAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);
}

/// <summary>LSP features and Codalus language-host extensions, with generated client proxies.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ILanguageServerRpc : IMarkupLanguageServerRpc
{
    void ProjectsUpdate(ProjectsUpdateParams parameters);

    void ProjectsRemove(ProjectsRemoveParams parameters);

    void SqlContext(SqlContextParams parameters);

    [MethodShape(Name = Methods.CompletionResolve)]
    Task<CompletionItem> CompletionResolveAsync(CompletionItem parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.SignatureHelp)]
    Task<SignatureHelp?> SignatureHelpAsync(SignatureHelpParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.Definition)]
    Task<Location[]?> DefinitionAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.Implementation)]
    Task<Location[]?> ImplementationAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.DocumentHighlight)]
    Task<DocumentHighlight[]?> DocumentHighlightAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.FoldingRange)]
    Task<FoldingRange[]?> FoldingRangeAsync(FoldingRangeParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.SemanticTokensFull)]
    Task<SemanticTokens> SemanticTokensFullAsync(SemanticTokensParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.SemanticTokensRange)]
    Task<SemanticTokens> SemanticTokensRangeAsync(SemanticTokensRangeParams parameters, CancellationToken cancellationToken = default);

    Task<DocumentOptions?> DocumentOptionsAsync(DocumentOptionsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.References)]
    Task<Location[]?> ReferencesAsync(ReferenceParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.PrepareRename)]
    Task<PrepareRenameResult?> PrepareRenameAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.Rename)]
    Task<WorkspaceEdit?> RenameAsync(RenameParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.CodeAction)]
    Task<CodeAction[]?> CodeActionAsync(CodeActionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.CodeActionResolve)]
    Task<CodeAction> CodeActionResolveAsync(CodeAction parameters, CancellationToken cancellationToken = default);

    Task<CodeActionOptions?> CodeActionOptionsAsync(CodeActionOptionsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.Formatting)]
    Task<TextEdit[]?> FormattingAsync(DocumentFormattingParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.RangeFormatting)]
    Task<TextEdit[]?> RangeFormattingAsync(DocumentRangeFormattingParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.OnTypeFormatting)]
    Task<TextEdit[]?> OnTypeFormattingAsync(DocumentOnTypeFormattingParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.WorkspaceSymbol)]
    Task<SymbolInformation[]?> WorkspaceSymbolAsync(WorkspaceSymbolParams parameters, CancellationToken cancellationToken = default);

    Task<SymbolIndexResult?> SymbolIndexAsync(SymbolIndexParams parameters, CancellationToken cancellationToken = default);

    Task<SymbolInformation[]?> ExternalSymbolsAsync(ExternalSymbolsParams parameters, CancellationToken cancellationToken = default);

    Task<MetadataText?> MetadataTextAsync(MetadataTextParams parameters, CancellationToken cancellationToken = default);

    Task<SourceGeneratedText?> SourceGeneratedTextAsync(SourceGeneratedTextParams parameters, CancellationToken cancellationToken = default);

    Task<GeneratedDocumentsResult> GeneratedDocumentsAsync(GeneratedDocumentsParams parameters, CancellationToken cancellationToken = default);

    Task<BrowseResult> BrowseAsync(BrowseParams parameters, CancellationToken cancellationToken = default);

    Task<BrowseDescription?> BrowseDescribeAsync(BrowseDescribeParams parameters, CancellationToken cancellationToken = default);

    Task<TestCandidatesResult> TestCandidatesAsync(TestCandidatesParams parameters, CancellationToken cancellationToken = default);

    Task<TypeOutline?> TypeOutlineAsync(TypeOutlineParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.DocumentSymbol)]
    Task<DocumentSymbol[]?> DocumentSymbolAsync(DocumentSymbolParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.PrepareCallHierarchy)]
    Task<CallHierarchyItem[]?> PrepareCallHierarchyAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.CallHierarchyIncomingCalls)]
    Task<CallHierarchyIncomingCall[]?> CallHierarchyIncomingCallsAsync(CallHierarchyCallsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.CallHierarchyOutgoingCalls)]
    Task<CallHierarchyOutgoingCall[]?> CallHierarchyOutgoingCallsAsync(CallHierarchyCallsParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.PrepareTypeHierarchy)]
    Task<TypeHierarchyItem[]?> PrepareTypeHierarchyAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.TypeHierarchySupertypes)]
    Task<TypeHierarchyItem[]?> TypeHierarchySupertypesAsync(TypeHierarchyParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.TypeHierarchySubtypes)]
    Task<TypeHierarchyItem[]?> TypeHierarchySubtypesAsync(TypeHierarchyParams parameters, CancellationToken cancellationToken = default);

    Task<Location[]?> GoToBaseAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    Task<InheritanceMarginItem[]?> InheritanceMarginAsync(InheritanceMarginParams parameters, CancellationToken cancellationToken = default);

    Task<SymbolDetails?> SymbolInfoAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.InlineValue)]
    Task<InlineValue[]?> InlineValueAsync(InlineValueParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.InlayHint)]
    Task<InlayHint[]?> InlayHintAsync(InlayHintParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.CodeLens)]
    Task<CodeLens[]?> CodeLensAsync(CodeLensParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.CodeLensResolve)]
    Task<CodeLens> CodeLensResolveAsync(CodeLens parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = Methods.SelectionRange)]
    Task<SelectionRange[]?> SelectionRangeAsync(SelectionRangeParams parameters, CancellationToken cancellationToken = default);

    Task<WorkspaceEdit?> CodeCleanupAsync(CodeCleanupParams parameters, CancellationToken cancellationToken = default);

    Task<WorkspaceEdit?> PasteImportsAsync(PasteImportsParams parameters, CancellationToken cancellationToken = default);

    Task<DocCommentTemplate?> DocCommentTemplateAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    Task<ReferenceItemsResult?> ReferenceItemsAsync(TextDocumentPositionParams parameters, CancellationToken cancellationToken = default);

    Task<SyntaxTreeResult?> SyntaxTreeAsync(SyntaxTreeParams parameters, CancellationToken cancellationToken = default);

    Task<CodeMetricsResult?> CodeMetricsAsync(CodeMetricsParams parameters, CancellationToken cancellationToken = default);

    Task<bool> HotReloadStartAsync(HotReloadStartParams parameters, CancellationToken cancellationToken = default);

    Task<HotReloadUpdateResult> HotReloadUpdateAsync(HotReloadSessionParams parameters, CancellationToken cancellationToken = default);

    Task<bool> HotReloadCommitAsync(HotReloadSessionParams parameters, CancellationToken cancellationToken = default);

    Task<bool> HotReloadDiscardAsync(HotReloadSessionParams parameters, CancellationToken cancellationToken = default);

    Task<bool> HotReloadEndAsync(HotReloadSessionParams parameters, CancellationToken cancellationToken = default);

    Task<CompileExpressionResult> CompileExpressionAsync(CompileExpressionParams parameters, CancellationToken cancellationToken = default);

    Task<AspNetEndpointsResult> AspNetEndpointsAsync(AspNetEndpointsParams parameters, CancellationToken cancellationToken = default);

    Task<EfDiscoveredContextsResult> EfContextsAsync(EfContextsParams parameters, CancellationToken cancellationToken = default);

    Task<WinFormsReadResult> WinFormsReadAsync(WinFormsReadParams parameters, CancellationToken cancellationToken = default);

    Task<WinFormsEditResult> WinFormsEditAsync(WinFormsEditParams parameters, CancellationToken cancellationToken = default);

    Task<WinFormsToolboxResult> WinFormsToolboxAsync(WinFormsToolboxParams parameters, CancellationToken cancellationToken = default);

    Task<XamlLogicalTreeResult> XamlLogicalTreeAsync(XamlLogicalTreeParams parameters, CancellationToken cancellationToken = default);
}

/// <summary>Optional LSP operations offered by external language servers.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ILanguageServerCommandsRpc
{
    [MethodShape(Name = "workspace/executeCommand")]
    Task<JsonElement?> ExecuteCommandAsync(ExecuteCommandParams parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "textDocument/diagnostic")]
    Task<JsonElement?> PullDiagnosticsAsync(FoldingRangeParams parameters, CancellationToken cancellationToken = default);
}

/// <summary>Server-to-client notifications and standard LSP callbacks.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ILanguageClientRpc
{
    [MethodShape(Name = Methods.PublishDiagnostics)]
    void PublishDiagnostics(PublishDiagnosticsParams parameters);

    void WorkspaceStatus(WorkspaceStatusParams parameters);

    [MethodShape(Name = Methods.LogMessage)]
    void LogMessage(LogMessageParams parameters);

    [MethodShape(Name = "window/showMessage")]
    void ShowMessage(LogMessageParams parameters);

    [MethodShape(Name = "$/progress")]
    void Progress(JsonElement parameters);

    [MethodShape(Name = "telemetry/event")]
    void Telemetry(JsonElement parameters);

    [MethodShape(Name = "workspace/configuration")]
    Task<JsonElement?> ConfigurationAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "workspace/applyEdit")]
    Task<JsonElement?> ApplyEditAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    [MethodShape(Name = "workspace/diagnostic/refresh")]
    Task<JsonElement?> DiagnosticRefreshAsync(EmptyObject? parameters = null, CancellationToken cancellationToken = default);

    [MethodShape(Name = "window/showMessageRequest")]
    Task<JsonElement?> ShowMessageRequestAsync(JsonElement parameters, CancellationToken cancellationToken = default);

    Task<EvaluatedPropertyResult?> EvaluatePropertyAsync(EvaluatePropertyParams parameters, CancellationToken cancellationToken = default);
}

/// <summary>An evaluated MSBuild property, requested without loading MSBuild into a language host.</summary>
public sealed record EvaluatePropertyParams(string Project, string Name);

/// <summary>The property's evaluated value and origin.</summary>
public sealed record EvaluatedPropertyResult(string? Value, string? Origin);

/// <summary>A third-party server command and its protocol-defined, dynamic arguments.</summary>
public sealed record ExecuteCommandParams(string Command, JsonElement[]? Arguments);

/// <summary>A shaped extension callback registered under a third-party method's wire name.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ILanguageExtensionRpc
{
    Task<JsonElement?> InvokeAsync(JsonElement parameters = default, CancellationToken cancellationToken = default);
}
