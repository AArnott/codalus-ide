namespace Codalus.LanguageServices.Protocol;

/// <summary>
/// JSON-RPC method names: LSP 3.17 where it has a message, and <c>codalus/</c> extensions (docs/protocol.md) where it
/// doesn't.
/// </summary>
public static class Methods
{
    public const string Initialize = "initialize";
    public const string Initialized = "initialized";
    public const string Shutdown = "shutdown";
    public const string Exit = "exit";

    public const string DidOpen = "textDocument/didOpen";
    public const string DidChange = "textDocument/didChange";
    public const string DidClose = "textDocument/didClose";
    public const string DidSave = "textDocument/didSave";
    public const string DidChangeConfiguration = "workspace/didChangeConfiguration";

    public const string Completion = "textDocument/completion";
    public const string CompletionResolve = "completionItem/resolve";
    public const string Hover = "textDocument/hover";
    public const string SignatureHelp = "textDocument/signatureHelp";
    public const string Definition = "textDocument/definition";
    public const string Implementation = "textDocument/implementation";
    public const string DocumentHighlight = "textDocument/documentHighlight";
    public const string FoldingRange = "textDocument/foldingRange";
    public const string SemanticTokensFull = "textDocument/semanticTokens/full";
    public const string SemanticTokensRange = "textDocument/semanticTokens/range";
    public const string References = "textDocument/references";
    public const string PrepareRename = "textDocument/prepareRename";
    public const string Rename = "textDocument/rename";
    public const string CodeAction = "textDocument/codeAction";
    public const string CodeActionResolve = "codeAction/resolve";
    public const string Formatting = "textDocument/formatting";
    public const string RangeFormatting = "textDocument/rangeFormatting";
    public const string OnTypeFormatting = "textDocument/onTypeFormatting";
    public const string WorkspaceSymbol = "workspace/symbol";
    public const string DocumentSymbol = "textDocument/documentSymbol";
    public const string PrepareCallHierarchy = "textDocument/prepareCallHierarchy";
    public const string CallHierarchyIncomingCalls = "callHierarchy/incomingCalls";
    public const string CallHierarchyOutgoingCalls = "callHierarchy/outgoingCalls";
    public const string PrepareTypeHierarchy = "textDocument/prepareTypeHierarchy";
    public const string TypeHierarchySupertypes = "typeHierarchy/supertypes";
    public const string TypeHierarchySubtypes = "typeHierarchy/subtypes";
    public const string InlayHint = "textDocument/inlayHint";
    public const string InlineValue = "textDocument/inlineValue";
    public const string CodeLens = "textDocument/codeLens";
    public const string CodeLensResolve = "codeLens/resolve";
    public const string SelectionRange = "textDocument/selectionRange";

    // server → client
    public const string PublishDiagnostics = "textDocument/publishDiagnostics";
    public const string LogMessage = "window/logMessage";

    // Codalus extensions
    public const string ProjectsUpdate = "projectsUpdate";
    public const string ProjectsRemove = "projectsRemove";
    public const string DocumentOptions = "documentOptions";
    public const string SourceGeneratedText = "sourceGeneratedText";
    public const string GeneratedDocuments = "generatedDocuments";
    public const string Browse = "browse";
    public const string BrowseDescribe = "browseDescribe";
    public const string MetadataText = "metadataText";
    public const string WorkspaceStatus = "workspaceStatus";
    public const string TestCandidates = "testCandidates";
    public const string TypeOutline = "typeOutline";
    public const string SymbolIndex = "symbolIndex";
    public const string ExternalSymbols = "externalSymbols";
    public const string ReferenceItems = "referenceItems";
    public const string GoToBase = "goToBase";
    public const string InheritanceMargin = "inheritanceMargin";
    public const string SymbolInfo = "symbolInfo";
    public const string DocCommentTemplate = "docCommentTemplate";
    public const string CodeCleanup = "codeCleanup";
    public const string PasteImports = "pasteImports";
    public const string CodeActionOptions = "codeActionOptions";
    public const string SyntaxTree = "syntaxTree";
    public const string CodeMetrics = "codeMetrics";

    /// <summary>ASP.NET Core endpoints in the solution: minimal API routes and controller actions (M15a).</summary>
    public const string AspNetEndpoints = "aspNetEndpoints";

    /// <summary>EF Core DbContext types in the solution, with their provider and connection name (M27a).</summary>
    public const string EfContexts = "efContexts";

    /// <summary>Client → SQL server notification: a SQL document's dialect and schema (M27b).</summary>
    public const string SqlContext = "sqlContext";

    /// <summary>An Avalonia XAML file's logical tree, for the previewer's selection (M19a, ADR 0047).</summary>
    public const string XamlLogicalTree = "xamlLogicalTree";

    /// <summary>A form's or user control's designer model, read from InitializeComponent (M41a, ADR 0073).</summary>
    public const string WinFormsRead = "winFormsRead";

    /// <summary>The Windows Forms designer's changes as minimal text edits of the designer file (M41a, ADR 0073).</summary>
    public const string WinFormsEdit = "winFormsEdit";

    /// <summary>A project's own components and controls, for the Toolbox (M41a, ADR 0073).</summary>
    public const string WinFormsToolbox = "winFormsToolbox";

    /// <summary>
    /// Hot Reload while debugging (M55, ADR 0086): a session of Roslyn's Edit and Continue service for a debugged
    /// program, from the build it runs. <see cref="HotReloadUpdate"/> gives the edits since as deltas (or rude edits);
    /// <see cref="HotReloadCommit"/> after the debugger applied them, <see cref="HotReloadDiscard"/> when it didn't.
    /// </summary>
    public const string HotReloadStart = "hotReloadStart";

    public const string HotReloadUpdate = "hotReloadUpdate";

    public const string HotReloadCommit = "hotReloadCommit";

    public const string HotReloadDiscard = "hotReloadDiscard";

    public const string HotReloadEnd = "hotReloadEnd";

    /// <summary>
    /// Compiles a debugger expression against the place a frame is stopped at (M58, ADR 0094): what the Codalus
    /// debugger's own evaluator doesn't read (lambdas, LINQ, Visual Basic).
    /// </summary>
    public const string CompileExpression = "compileExpression";
}
