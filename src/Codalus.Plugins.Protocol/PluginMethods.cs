namespace Codalus.Plugins.Protocol;

/// <summary>Method names of the shell ↔ plugin host protocol (docs/plugin-protocol.md).</summary>
public static class PluginMethods
{
    /// <summary>Protocol version (major.minor), negotiated in <see cref="Initialize"/>.</summary>
    public const string ProtocolVersion = "1.0";

    /// <summary>The plugin API version that <c>engines.codalus</c> ranges are checked against.</summary>
    public const string ApiVersion = "1.2.0";

    // shell → host
    public const string Initialize = "initialize";
    public const string LoadPlugins = "loadPlugins";
    public const string ActivatePlugin = "activatePlugin";
    public const string DeactivatePlugin = "deactivatePlugin";
    public const string ExecuteCommand = "executeCommand";
    public const string GetTreeChildren = "getTreeChildren";
    public const string SettingsDidChange = "settingsDidChange";
    public const string Shutdown = "shutdown";
    public const string Exit = "exit";

    // host → shell
    public const string RegisterCommand = "registerCommand";
    public const string UnregisterCommand = "unregisterCommand";
    public const string ExecuteCommandInShell = "executeCommandInShell";
    public const string ShowNotification = "showNotification";

    /// <summary>Since API 0.1.1.</summary>
    public const string ShowQuickPick = "showQuickPick";

    /// <summary>Since API 0.1.1.</summary>
    public const string ShowInputBox = "showInputBox";

    /// <summary>Host → shell: a plugin's task starts (API 1.0); <c>progressReport</c> and <c>progressEnd</c> follow.</summary>
    public const string ProgressStart = "progressStart";
    public const string ProgressReport = "progressReport";
    public const string ProgressEnd = "progressEnd";

    /// <summary>Shell → host: the user cancelled a cancellable task.</summary>
    public const string ProgressCancel = "progressCancel";

    /// <summary>Host → shell: a declarative view's content (API 1.0).</summary>
    public const string ViewSet = "viewSet";

    /// <summary>Shell → host (request): the user acted in a declarative view.</summary>
    public const string ViewEvent = "viewEvent";

    /// <summary>Shell → host (request): a file opens in the plugin's custom editor.</summary>
    public const string CustomEditorOpen = "customEditorOpen";

    /// <summary>Shell → host: a custom editor's document closed.</summary>
    public const string CustomEditorClose = "customEditorClose";

    /// <summary>Host → shell: a custom editor's file has new text.</summary>
    public const string CustomEditorSetText = "customEditorSetText";

    /// <summary>Host → shell: a plugin serves a file system scheme (API 1.0), or stops (<c>fsUnregister</c>).</summary>
    public const string FsRegister = "fsRegister";
    public const string FsUnregister = "fsUnregister";

    /// <summary>Host → shell: files of a scheme changed.</summary>
    public const string FsChanged = "fsChanged";

    /// <summary>Host → shell: a source control provider (API 1.0) comes, shows its state, or goes.</summary>
    public const string ScmRegister = "scmRegister";
    public const string ScmUpdate = "scmUpdate";
    public const string ScmUnregister = "scmUnregister";

    /// <summary>Shell → host (requests): commit with the message; a file's original.</summary>
    public const string ScmAccept = "scmAccept";
    public const string ScmOriginal = "scmOriginal";

    /// <summary>Host → shell: an authentication provider is offered (API 1.0), withdrawn, or its sessions changed.</summary>
    public const string AuthRegister = "authRegister";
    public const string AuthUnregister = "authUnregister";
    public const string AuthSessionsChanged = "authSessionsChanged";

    /// <summary>Host → shell (request): a plugin asks for a session of a provider.</summary>
    public const string AuthGetSession = "authGetSession";

    /// <summary>Shell → host (requests): a provider's operations.</summary>
    public const string AuthGetSessions = "authGetSessions";
    public const string AuthCreateSession = "authCreateSession";
    public const string AuthRemoveSession = "authRemoveSession";

    /// <summary>Shell → host (requests): the provider's operations.</summary>
    public const string FsStat = "fsStat";
    public const string FsReadDirectory = "fsReadDirectory";
    public const string FsReadFile = "fsReadFile";
    public const string FsWriteFile = "fsWriteFile";
    public const string FsCreateDirectory = "fsCreateDirectory";
    public const string FsDelete = "fsDelete";
    public const string FsRename = "fsRename";
    public const string OutputAppend = "outputAppend";
    public const string OutputClear = "outputClear";
    public const string OutputShow = "outputShow";
    public const string StatusBarUpdate = "statusBarUpdate";
    public const string StatusBarRemove = "statusBarRemove";
    public const string TreeViewRefresh = "treeViewRefresh";
    public const string MarkdownViewSet = "markdownViewSet";
    public const string Log = "log";
}

/// <summary>Codalus-specific JSON-RPC error codes.</summary>
public static class PluginErrorCodes
{
    public const int PluginNotFound = -33000;
    public const int PluginNotActivated = -33001;
    public const int ActivationFailed = -33002;
    public const int CommandFailed = -33003;
    public const int ViewNotFound = -33004;

    /// <summary>A proposed API the shell doesn't offer (here), or a plugin that didn't enable proposed APIs.</summary>
    public const int ProposedApiUnavailable = -33005;
}

/// <summary>Where a plugin's file system scheme shows on this machine (API 1.0): a root the editor's file systems mount.</summary>
public static class FileSystemRoots
{
    public static string RootOf(string scheme) =>
        OperatingSystem.IsWindows() ? @"\\codalus-plugin.invalid\" + scheme : "/codalus-plugin/" + scheme;
}

/// <summary>JSON-RPC error codes of file system operations (the shell maps them back to exceptions).</summary>
public static class FsErrors
{
    public const int NotFound = -33100;
    public const int Denied = -33101;
    public const int Failed = -33102;
}
