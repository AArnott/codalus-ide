# Shell ↔ plugin host protocol (v1.0, plugin API 1.0)

This is the transport between the shell and `codalus-pluginhost`: **Nerdbank.JsonRpc with MessagePack** over stdio. Requests flow in both directions through generated proxies and implemented, shaped interfaces in `src/Codalus.Plugins.Protocol`: `IPluginRpc`, the proposed/hosting/language-model/AI-tool endpoint contracts, and `IPluginCallbacks`. Explicit method-name attributes preserve the names below. Object notation describes DTOs, not JSON framing. Initialization rejects a mismatched internal protocol version; the previous JSON wire is incompatible. This does not change plugin API 1.0. The design decisions are in [ADR 0003](adr/0003-plugin-api.md). JSON metadata remains only for plugin manifests and pending install state.

## Lifecycle

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `initialize` | shell → host | request | `{protocolVersion, shellVersion, hostGroup, settings: {key: value}}` → `{protocolVersion, hostVersion}` |
| `loadPlugins` | shell → host | request | `{plugins: [{id, version, installPath, assembly, entryType?, enableProposedApi}]}` → `{results: [{id, loaded, error?}]}` |
| `activatePlugin` | shell → host | request | `{id, reason}` → `{activated, error?}` |
| `deactivatePlugin` | shell → host | request | `{id}` → `{}` |
| `shutdown` | shell → host | request | no parameters → no result (deactivates every plugin) |
| `exit` | shell → host | notification | |

A protocol major mismatch in `initialize` is an error. On a minor mismatch, both sides use the lower minor.

## Commands

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `registerCommand` | host → shell | notification | `{pluginId, command}` |
| `unregisterCommand` | host → shell | notification | `{pluginId, command}` |
| `executeCommand` | shell → host | request | `{command, args: any[]}` → `{result?: any}` |
| `executeCommandInShell` | host → shell | request | `{command, args: any[]}` → `{result?: any}` (any command, built-in or contributed) |

## Window

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `showNotification` | host → shell | request | `{pluginId, severity: info\|warning\|error, message, actions: string[]}` → `{action?: string}`, resolved when the user picks an action or dismisses |
| `showQuickPick` | host → shell | request | `{pluginId, items: [{label, description?, detail?}], placeholder?}` → `{index?: number}` (null when cancelled). Since API 0.1.1. |
| `showInputBox` | host → shell | request | `{pluginId, title, prompt?, value?, browse?}` → `{value?: string}` (null when cancelled). Since API 0.1.1; `browse` (`folder` or `file`: the text is a path, with a Browse button) since API 1.1.0. |
| `outputAppend` | host → shell | notification | `{pluginId, channel, text}` (channels are created on first use) |
| `outputClear` | host → shell | notification | `{pluginId, channel}` |
| `outputShow` | host → shell | notification | `{pluginId, channel}` |
| `statusBarUpdate` | host → shell | notification | `{pluginId, itemId, text, tooltip?, command?, alignment: left\|right, priority, visible}` |
| `statusBarRemove` | host → shell | notification | `{pluginId, itemId}` |
| `treeViewRefresh` | host → shell | notification | `{viewId, handle?}` (`null` refreshes the whole view) |
| `getTreeChildren` | shell → host | request | `{viewId, handle?}` → `{items: [{handle, label, description?, tooltip?, icon?, collapsible: none\|collapsed\|expanded, command?: {id, args}}]}` |
| `markdownViewSet` | host → shell | notification | `{viewId, markdown}` |
| `log` | host → shell | notification | `{pluginId?, level: trace\|debug\|info\|warning\|error, message}` |

## Settings

| Method | Direction | Kind | Params |
|---|---|---|---|
| `settingsDidChange` | shell → host | notification | `{changes: {key: value \| null}}` (`null` = reset to the default) |

The host keeps a settings cache, seeded by `initialize`, and plugin `Settings.Get<T>` reads from that cache.

## Proposed APIs

Since protocol 0.2 (API 0.2.1). Only plugins loaded with `enableProposedApi` use them; see [ADR 0010](adr/0010-test-platform-integration.md) and `ProposedMessages.cs`. Ranges are zero-based `{startLine, startCharacter, endLine, endCharacter}`; documents are `file:` URIs; projects are paths.

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `proposedWorkspaceGetSolution` | host → shell | request | `{}` → `{solution?: {path, trusted, configuration?, platform?, sdkPath?, projects: [{path, name, state, targetFrameworks, outputType?, isTestProject, testPlatform?: vstest\|mtp, compileFiles, projectReferences}]}}` |
| `proposedWorkspaceProjectOutput` | host → shell | request | `{path, targetFramework?}` → `{path, targetFramework?, targetPath?, runCommand?, runArguments?, runWorkingDirectory?}` |
| `proposedWorkspacePackages` | host → shell | request | `{path}` → `{packages: [{id, requestedVersion?, resolvedVersion?, isTransitive, targetFrameworks}]}` (API 0.2.2) |
| `proposedWorkspaceProperties` | host → shell | request | `{path, names}` → `{values: {name: value}}`, evaluated with the active configuration (API 0.2.2) |
| `proposedWorkspaceTestCandidates` | host → shell | request | `{uris}` → `{documents: [{uri, candidates: [{kind: class\|method, name, type, namespace?, range, selectionRange, parameterized}]}]}` |
| `proposedWorkspaceTypeOutline` | host → shell | request | `{uri, line, character}` → `{outline?: {name, namespace?, nestedName, isStatic, hasParameterlessConstructor, methods: [{name, returnType, parameters: [{name, type}], isStatic, isAsync, line}], selectedMethod?}}` |
| `proposedWorkspaceSolutionChanged` | shell → host | notification | `{}` (coalesced) |
| `proposedWorkspaceDocumentsChanged` | shell → host | notification | `{uris}` (edited or saved, batched) |
| `proposedBuildStart` | host → shell | request | `{projects?}` → `{succeeded, canceled, errors, warnings}` (null projects: the solution) |
| `proposedBuildFinished` | shell → host | notification | `{target, project?, result}` (every build) |
| `proposedDebugLaunch` | host → shell | request | `{program, arguments, workingDirectory, environment?}` → `{sessionId, processId}` |
| `proposedDebugAttach` | host → shell | request | `{processId}` → `{sessionId, processId}` |
| `proposedDebugStop` | host → shell | request | `{sessionId}` → `{}` |
| `proposedDebugEnded` | shell → host | notification | `{sessionId, exitCode?}` |
| `proposedDebugRegisterVisualizer` | host → shell | notification | `{visualizerId, pluginId, title, types}`; `visualizerId` is `pluginId/id`, a type ending in `*` is a prefix (API 0.2.7) |
| `proposedDebugUnregisterVisualizer` | host → shell | notification | `{visualizerId}` (API 0.2.7) |
| `proposedDebugVisualize` | shell → host | request | `{visualizerId, expression, type?, value}` → `{text?, languageId?, columns?, rows?}` (API 0.2.7) |
| `proposedDebugEvaluate` | host → shell | request | `{expression}` → `{value, type?}`, in the paused program's selected frame; an error when it isn't paused or the evaluation fails (API 0.2.7) |
| `proposedTerminalCreate` | host → shell | request | `{name?, profile?, workingDirectory?, program?, arguments?, environment?, show, reportOutput}` → `{terminalId, processId}`: a shell (profile id, null for the default) or, with `program`, that program in a terminal (API 0.2.3) |
| `proposedTerminalSendText` | host → shell | request | `{terminalId, text}` → `{}` (as typed; `\r` runs a line) |
| `proposedTerminalKill` | host → shell | request | `{terminalId}` → `{}` (ends the program and closes the terminal) |
| `proposedTerminalOutput` | shell → host | notification | `{terminalId, text}` (UTF-8 decoded, escape sequences included; only with `reportOutput`; may arrive before the `proposedTerminalCreate` response) |
| `proposedTerminalExited` | shell → host | notification | `{terminalId, exitCode?}` |
| `proposedTestsCreateController` | host → shell | notification | `{pluginId, controllerId, label}` (`controllerId` is `pluginId:id`) |
| `proposedTestsDisposeController` | host → shell | notification | `{controllerId}` |
| `proposedTestsUpdateItems` | host → shell | notification | `{controllerId, items: [{id, parentId?, label, description?, uri?, range?, traits?: [{name, value?}], sortText?, error?}], removed: [id]}` (items after their parents; a removed id takes its descendants) |
| `proposedTestsUpdateProfiles` | host → shell | notification | `{controllerId, profiles: [{id, label, kind: run\|debug\|coverage, isDefault}], canRefresh}` |
| `proposedTestsRun` | shell → host | request | `{controllerId, profileId, requestId, include?: [id], exclude: [id]}` → `{runIds}`; `$/cancelRequest` cancels the run |
| `proposedTestsRefresh` | shell → host | request | `{controllerId}` → `{}` |
| `proposedTestsRunStarted` | host → shell | notification | `{controllerId, runId, name, requestId?, profileKind?}` |
| `proposedTestsRunUpdate` | host → shell | notification | `{runId, states: [{itemId, state: enqueued\|started\|passed\|failed\|errored\|skipped, durationMs?, messages?: [{message, expected?, actual?, stackTrace?, uri?, range?}]}], output: [{itemId?, text}], attachments: [{uri, displayName?}]}` |
| `proposedTestsRunCoverage` | host → shell | notification | `{runId, files: [{uri, lines: [{line, hits, branchesCovered, branchesTotal}]}], methods: [{assembly, namespace?, class, method, uri?, line, linesCovered, linesTotal, branchesCovered, branchesTotal}]}` |
| `proposedTestsRunEnded` | host → shell | notification | `{runId}` |

`proposedTestsRun` completes when the profile's handler completes and returns the runs it created. Their `proposedTestsRunEnded` may be processed after the response (notifications and responses are dispatched separately), so the shell waits for each.

### Hosting providers and secrets

Since API 0.2.6 (protocol 0.2), [ADR 0031](adr/0031-git-hosting-and-repository-features.md); messages in `HostingMessages.cs`. A provider is declared in the manifest (`contributes.hostingProviders`) and registered when its plugin activates (`onHostingProvider:<id>`). Every shell → host request names the provider (`providerId`); `repository` is `{id, owner, name, webUrl, host, remote?}` as the provider resolved it, and `$/cancelRequest` cancels any of them (the sign-in when the user cancels). Dates are ISO 8601.

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `hostingRegisterProvider` | host → shell | notification | `{pluginId, providerId}` |
| `hostingUnregisterProvider` | host → shell | notification | `{pluginId, providerId}` |
| `hostingDeviceCode` | host → shell | notification | `{providerId, userCode, verificationUri, verificationUriComplete?, expiresAt, message?}` while a sign-in waits for the user |
| `hostingSecretsGet` | host → shell | request | `{pluginId, key}` → `{value?}` |
| `hostingSecretsStore` | host → shell | request | `{pluginId, key, value}` → `{}` (the OS credential store, under the account `<pluginId>/<key>`) |
| `hostingSecretsDelete` | host → shell | request | `{pluginId, key}` → `{}` |
| `hostingResolve` | shell → host | request | `{providerId, remotes: [{remote, url}]}` → `{repository?}`: the first remote (in order) on the provider's host |
| `hostingAccount` | shell → host | request | `{providerId}` → `{account?: {name, host, displayName?, url?}}` from the stored session |
| `hostingSignIn` | shell → host | request | `{providerId, token?, integrated?}` → `{name, host, displayName?, url?}`: the device flow, a personal access token, or with `integrated` (since API 1.2.0) the operating system's account |
| `hostingSignOut` | shell → host | request | `{providerId}` → `{}` |
| `hostingRepositoryInfo` | shell → host | request | `{providerId, repository}` → `{defaultBranch, webUrl, isPrivate}` |
| `hostingPullRequests` | shell → host | request | `{providerId, repository, filter: all\|mine\|reviewRequested}` → `{pullRequests: [pullRequest]}` |
| `hostingPullRequest` | shell → host | request | `{providerId, repository, number}` → `{pullRequest, description, threads: [{id, path, line, startLine?, isResolved, isOutdated, url?, comments: [{author, body, createdAt, url?}]}], comments: [comment]}` |
| `hostingCheckout` | shell → host | request | `{providerId, repository, pullRequest}` → `{remote, sourceRef, localBranch, track}` |
| `hostingCreatePullRequest` | shell → host | request | `{providerId, repository, title, description, sourceBranch, targetBranch, isDraft}` → `pullRequest` |
| `hostingBranchStatus` | shell → host | request | `{providerId, repository, branch, commit?}` → `{state: success\|failure\|pending\|none, checks: [{name, state, description?, url?}], url?}` |
| `hostingWorkItems` | shell → host | request | `{providerId, repository, assignedToMe, text?, limit}` → `{workItems: [{number, title, reference, webUrl, state?, type?, assignedTo?}]}` |
| `hostingOwners` | shell → host | request | `{providerId}` → `{owners: [{id, name, kind: user\|organization\|group\|project}]}` |
| `hostingPublish` | shell → host | request | `{providerId, owner, name, description?, isPrivate}` → `{cloneUrl, webUrl, sshUrl?}` |

The `pluginId` of a `secrets/*` request must be one of that host's own plugins, and never an id under `codalus.shell.` (the shell's own, where external agents' keys are; ADR 0083): the shell refuses it otherwise (0.6.0). Plugins in the same host group can still name each other's ids.

A `pullRequest` is `{number, title, author, sourceBranch, targetBranch, webUrl, reference, isDraft, state, createdAt?, updatedAt?, sourceCommit?, sourceRepository?, sourceCloneUrl?, reviewers}`; `sourceRepository` is set for a fork's pull request. Thread paths are relative to the repository, with forward slashes; lines are one-based in the pull request's version of the file.

### Language model providers

Proposed (M28a), [ADR 0062](adr/0062-ai-provider-api-and-data-boundaries.md); messages in `LanguageModelMessages.cs`. A provider is declared in the manifest (`contributes.languageModelProviders: [{id, label, description?, local?}]`) and registered when its plugin activates (`onLanguageModelProvider:<id>`, implicit), which the shell does only once the user has chosen it. Every shell → host request names the provider; `$/cancelRequest` cancels any of them (Stop in AI Chat).

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `languageModelRegisterProvider` | host → shell | notification | `{pluginId, providerId}` |
| `languageModelUnregisterProvider` | host → shell | notification | `{pluginId, providerId}` |
| `languageModelModels` | shell → host | request | `{providerId}` → `{models: [{id, name, contextWindow?, maxOutputTokens?, supportsTools}]}` |
| `languageModelStatus` | shell → host | request | `{providerId}` → `{isReady, message?}` without a network call (a key is stored, the endpoint is set) |
| `languageModelConfigure` | shell → host | request | `{providerId}` → `{isReady, message?}` after the provider asked the user for what it needs (its own input boxes) |
| `languageModelChat` | shell → host | request | `{providerId, requestId, modelId, messages, tools?, maxOutputTokens?, stop?, options?}` → `{finishReason: stop\|length\|toolCalls\|refused, inputTokens?, outputTokens?, partCount}` |
| `languageModelChatPart` | host → shell | notification | `{requestId, text?, toolCall?: {id, name, arguments}}` while the chat runs |

A message is `{role: system\|user\|assistant\|tool, content, toolCalls?: [{id, name, arguments}], toolCallId?, isError}`; a tool is `{name, description, parameters}` with a JSON schema; `arguments` is a JSON object as text. The host posts every `chatPart` before it answers `chat`, but the shell may handle the answer first, so it waits until it has `partCount` parts. Errors: `-33020` no such provider, `-33021` the service failed (the message says why), `-33022` the provider needs configuring (a missing or refused key).

### AI tools

Proposed (Codalus IDE 0.13), [ADR 0092](adr/0092-the-ides-tools-for-agents-and-a-compact-ai-chat.md); messages in `AiToolMessages.cs`. A tool is declared in the manifest (`contributes.aiTools: [{name, description, inputSchema?}]`) and registered when its plugin activates (`onAiTool:<name>`, implicit), which the shell does at the tool's first call, after the user allowed it. `$/cancelRequest` cancels a call (the agent's turn stopped).

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `aiToolRegisterTool` | host → shell | notification | `{pluginId, name}` |
| `aiToolUnregisterTool` | host → shell | notification | `{pluginId, name}` |
| `aiToolInvoke` | shell → host | request | `{name, arguments}` → `{text, isError}` |

`arguments` is the agent's JSON object. An `AiToolException` answers `{text: its message, isError: true}`. Errors: `-33030` no such tool, `-33031` the tool failed unexpectedly (the message says why). The shell redacts `text` before an agent sees it.

## API 1.0 (M22a)

Progress, declarative views and custom editors ([plugins.md](plugins.md#progress)):

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `progressStart` | host → shell | notification | `{pluginId, id, title, cancellable}`: a task in the status bar |
| `progressReport` | host → shell | notification | `{pluginId, id, message?, percent?}` |
| `progressEnd` | host → shell | notification | `{pluginId, id}` |
| `progressCancel` | shell → host | notification | `{pluginId, id}`: the user cancelled the task |
| `viewSet` | host → shell | notification | `{pluginId, viewId, root}`: a declarative view's content; `root` is a view node |
| `viewEvent` | shell → host | request | `{viewId, elementId, kind: click\|change\|select\|activate, value?, row?}` → `{}` |
| `customEditorOpen` | shell → host | request | `{viewType, viewId, path, text}` → `{}`: the plugin fills `viewId` with `viewSet` |
| `customEditorClose` | shell → host | notification | `{viewId}` |
| `customEditorSetText` | host → shell | notification | `{pluginId, viewId, text}`: the document's new text (it shows as modified) |

A view node is `{kind, id?, text?, style?, value?, placeholder?, checked?, disabled, options?, columns?, rows?: string[][], children?, orientation?}`, `kind` one of `stack`, `text`, `button`, `textbox`, `checkbox`, `dropdown`, `table`, `toolbar` and `separator`. A `table`'s `value` is the index of its selected row (since 1.1), so a view set again keeps its selection.

File system providers:

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `fsRegister`, `fsUnregister` | host → shell | notification | `{pluginId, scheme}` |
| `fsChanged` | host → shell | notification | `{scheme, paths, kind: created\|changed\|deleted}` |
| `fsStat` | shell → host | request | `{scheme, path}` → `{exists, isDirectory, size, modified}` |
| `fsReadDirectory` | shell → host | request | `{scheme, path}` → `{entries: [{name, isDirectory, size, modified}]}` |
| `fsReadFile` | shell → host | request | `{scheme, path}` → `{content}` (MessagePack binary bytes) |
| `fsWriteFile` | shell → host | request | `{scheme, path, content}` → `{}` |
| `fsCreateDirectory` | shell → host | request | `{scheme, path}` → `{}` |
| `fsDelete` | shell → host | request | `{scheme, path, recursive}` → `{}` |
| `fsRename` | shell → host | request | `{scheme, path, target, overwrite}` → `{}` |

Authentication providers:

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `authRegister` | host → shell | notification | `{pluginId, providerId, label}` |
| `authUnregister`, `authSessionsChanged` | host → shell | notification | `{pluginId, providerId, label}` |
| `authGetSession` | host → shell | request | `{pluginId, providerId, scopes, createIfNone}` → `{session?}`: the shell asks the user's consent when the provider is another plugin's, activates the provider's plugin and asks it |
| `authGetSessions` | shell → host | request | `{providerId, scopes?}` → `{sessions: [session]}` |
| `authCreateSession` | shell → host | request | `{providerId, scopes}` → `{session}` |
| `authRemoveSession` | shell → host | request | `{providerId, sessionId}` → `{}` |

A `session` is `{id, accessToken, account, scopes}`.

Source control providers:

| Method | Direction | Kind | Params → Result |
|---|---|---|---|
| `scmRegister` | host → shell | notification | `{pluginId, providerId, label, root}` |
| `scmUpdate` | host → shell | notification | `{providerId, groups: [{id, label, resources: [{path, status, tooltip?}]}], inputPlaceholder?, acceptLabel?, status?}` |
| `scmUnregister` | host → shell | notification | `{pluginId, providerId, label, root}` |
| `scmAccept` | shell → host | request | `{providerId, message}` → `{}` |
| `scmOriginal` | shell → host | request | `{providerId, path}` → `{text?}` |

## Errors

These are JSON-RPC error codes. `-32601` means the method was not found. Codalus-specific codes:
- `-33000`: plugin not found
- `-33001`: plugin not activated
- `-33002`: activation failed
- `-33003`: command handler threw
- `-33004`: no tree data provider for the view
- `-33005`: a proposed API that the shell doesn't offer
- `-33010`: not signed in to the hosting provider, or the session expired (API 0.2.6)
- `-33011`: the hosting provider doesn't support the request
- `-33012`: the host refused or failed (the message says why)
- `-33013`: no hosting provider with that id is registered
- `-33100`: no such file or directory (file system providers, API 1.0)
- `-33101`: access denied, or a read-only file system
- `-33102`: the provider failed (the message says why)
