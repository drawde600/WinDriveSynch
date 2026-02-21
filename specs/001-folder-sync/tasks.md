# Tasks: Network Folder Synchronizer

**Input**: Design documents from `/specs/001-folder-sync/`
**Stack**: C# 12 / .NET 8 · WinForms · SQLite · TCP (plain, fixed port) · MD5+FileSize fingerprinting
**Organization**: Tasks grouped by user story for independent implementation and testing
**Tests**: Not included (not requested in spec)

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Parallelizable — different files, no dependency on incomplete sibling tasks
- **[Story]**: User story this task belongs to ([US1]–[US6])
- No story label = Setup, Foundational, or Polish phase task

---

## Phase 1: Setup & Scaffold

**Purpose**: Create solution structure, empty projects, NuGet packages, and folder layout. Ends with the GitHub baseline commit.

- [x] T001 Create Visual Studio solution `WinDriveSynch.sln` with four projects: `Master` (WinForms App), `Client` (WinForms App), `Core` (Class Library), `Tests` (NUnit Test Project) — target `net8.0-windows` for Master/Client, `net8.0` for Core and Tests
- [x] T002 Add NuGet packages: `Microsoft.Data.Sqlite` to Master and Client; `NUnit`, `NSubstitute` to Tests; add `Core` project reference to Master, Client, and Tests
- [x] T003 [P] Create folder structure in `Master/` per plan.md: `Forms/`, `Controls/`, `Services/`, `Data/Repositories/`
- [x] T004 [P] Create folder structure in `Client/` per plan.md: `Forms/`, `Services/`, `Data/Repositories/`
- [x] T005 [P] Create folder structure in `Core/` per plan.md: `Models/`, `Protocol/Messages/`, `Utilities/`
- [x] T006 [P] Create folder structure in `Tests/` per plan.md: `Unit/`, `Integration/`
- [x] T007 Create `Core/Constants.cs` — define `TcpPort = 54321`, `SynchExtension = ".synch"`, `BackupRetentionDays = 7`, `DefaultIgnorePatterns` string array: `["Thumbs.db","desktop.ini","*.tmp","*.temp",".DS_Store","~$*","*.lnk"]`
- [x] T008 Push GitHub baseline commit — `git add .` then `git commit -m "docs: baseline spec, plan, and tasks"` then `git push -u origin master`

**Checkpoint**: Solution compiles with zero errors. Four empty projects exist. `Constants.cs` is readable from all projects.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: All shared models, protocol, utilities, database schemas, and repository stubs that every user story depends on. No user story work begins until this phase is complete.

**⚠️ CRITICAL**: Complete this phase before any Phase 3+ work.

### Core Models

- [x] T009 [P] Create `Core/Models/ScanFile.cs` — properties: `int Id`, `int ScanRecordId`, `string RelativePath`, `string FileName`, `string Md5Hash`, `long FileSize`
- [x] T010 [P] Create `Core/Models/ScanRecord.cs` — properties: `int Id`, `int? ProfileId`, `string Side`, `string FolderPath`, `DateTime ScannedAt`, `int FileCount`, `long TotalBytes`
- [x] T011 [P] Create `Core/Models/ChangeEvent.cs` — properties: `int Id`, `int? ProfileId`, `string Side`, `string ChangeType` (New/Deleted/Renamed/Conflict), `string FilePath`, `string? OldPath`, `string? Md5Hash`, `long? FileSize`, `DateTime DetectedAt`, `int DetectedByScanId`
- [x] T012 [P] Create `Core/Models/SyncProfile.cs` — properties: `int Id`, `string Name`, `string RemoteIp`, `string LocalFolder`, `string RemoteFolder`, `DateTime CreatedAt`, `DateTime? LastUsedAt`
- [x] T013 [P] Create `Core/Models/SyncSession.cs` — properties: `int Id`, `int ProfileId`, `string Status` (InProgress/Paused/Completed/Interrupted), `DateTime StartedAt`, `DateTime? CompletedAt`, `int? MasterScanId`, `int? ClientScanId`, `int TotalNodes`, `int CompletedNodes`
- [x] T014 [P] Create `Core/Models/SyncNode.cs` — properties: `int Id`, `int SessionId`, `string NodePath`, `string Direction` (MasterToClient/ClientToMaster), `string Status` (Pending/InProgress/Completed/Failed), `int FileCount`, `int CompletedFiles`, `DateTime? StartedAt`, `DateTime? CompletedAt`
- [x] T015 [P] Create `Core/Models/SyncFileRecord.cs` — properties: `int Id`, `int NodeId`, `string RelativePath`, `long FileSize`, `int SortOrder`, `string Status` (Pending/Completed/Failed/Skipped/Conflict), `string? ErrorDetail`, `DateTime? TransferredAt`, `bool? VerificationPassed`

### Core Protocol

- [x] T016 [P] Create `Core/Protocol/MessageType.cs` — enum with all 14 message types: `Connect`, `ConnectAck`, `Disconnect`, `IgnoreList`, `IgnoreListAck`, `ScanRequest`, `ScanProgress`, `ScanResult`, `FileSendRequest`, `FileSendReady`, `FileData`, `FileReceiveResult`, `FileFetchRequest`, `Error`
- [x] T017 [P] Create `Core/Protocol/MessageFrame.cs` — static helpers: `WriteMessage(NetworkStream stream, string json)` writes 4-byte little-endian length then UTF-8 bytes; `ReadMessage(NetworkStream stream) → string` reads 4-byte length then payload; `WriteFileFrame(NetworkStream, string headerJson, Stream fileData)` writes nested header length + header + raw bytes; `ReadFileHeader(NetworkStream) → (string headerJson, long fileDataLength)`
- [x] T018 [P] Create `Core/Protocol/Messages/ConnectMessage.cs` and `ConnectAckMessage.cs` — typed classes with `string Type`, version fields, `exposedFolder` in Ack; use `System.Text.Json` for serialization
- [x] T019 [P] Create `Core/Protocol/Messages/ScanMessages.cs` — `ScanRequestMessage`, `ScanProgressMessage` (filesScanned, currentFile), `ScanResultMessage` (scanId, scannedAt, fileCount, totalBytes, `List<ScanFile> Files`, `List<ChangeEvent> ChangeLog`)
- [x] T020 [P] Create `Core/Protocol/Messages/TransferMessages.cs` — `FileSendRequestMessage` (relativePath, fileSize, md5), `FileSendReadyMessage`, `FileDataHeaderMessage` (relativePath, fileSize, md5), `FileReceiveResultMessage` (relativePath, success, verificationPassed, error), `FileFetchRequestMessage` (relativePath)
- [x] T021 [P] Create `Core/Protocol/Messages/ControlMessages.cs` — `IgnoreListMessage` (patterns string[]), `IgnoreListAckMessage` (patternCount), `DisconnectMessage`, `ErrorMessage` (code, message)

### Core Utilities

- [x] T022 [P] Create `Core/Utilities/Md5Helper.cs` — `ComputeHash(string filePath) → string` reads file as stream using `MD5.TransformBlock` in 64KB chunks, returns lowercase hex; `ComputeHash(Stream stream) → string` for in-memory use during receive
- [x] T023 [P] Create `Core/Utilities/IgnoreMatcher.cs` — `IsIgnored(string fileName, IEnumerable<string> patterns) → bool`; supports exact name match (`Thumbs.db`) and simple wildcard (`*.tmp`, `~$*`); case-insensitive on Windows
- [x] T024 [P] Create `Core/Utilities/FileSizeComparer.cs` — `IComparer<SyncFileRecord>` implementation that sorts ascending by `FileSize`; used by `SyncService` to order files smallest-first within a node

### Master Database & Repositories

- [x] T025 Create `Master/Data/MasterDatabase.cs` — opens/creates `%APPDATA%\WinDriveSynch\master.db`; `Initialize()` creates all 9 tables (SyncProfile, ScanRecord, ScanFile, ChangeEvent, SyncSession, SyncNode, SyncFileRecord, IgnorePattern, DatabaseBackup) with columns and indexes from data-model.md; seeds default IgnorePattern rows from `Constants.DefaultIgnorePatterns`
- [x] T026 [P] Create `Master/Data/Repositories/ProfileRepository.cs` — `GetAll()`, `GetById(int)`, `Save(SyncProfile)`, `Delete(int)`, `UpdateLastUsed(int)` using `Microsoft.Data.Sqlite` parameterized queries
- [x] T027 [P] Create `Master/Data/Repositories/ScanRepository.cs` — `SaveScanRecord(ScanRecord) → int`, `SaveScanFiles(int scanRecordId, List<ScanFile>)`, `GetLatestScanRecord(string side, string folderPath) → ScanRecord?`, `GetScanFiles(int scanRecordId) → List<ScanFile>`, `GetAllScanRecords(string side, string folderPath) → List<ScanRecord>`
- [x] T028 [P] Create `Master/Data/Repositories/ChangeEventRepository.cs` — `Save(ChangeEvent)`, `GetAll(int profileId) → List<ChangeEvent>`, `DeleteForPath(string relativePath, int profileId)` (called after successful sync), `GetByType(int profileId, string changeType) → List<ChangeEvent>`
- [x] T029 [P] Create `Master/Data/Repositories/SessionRepository.cs` — `CreateSession(SyncSession) → int`, `UpdateSessionStatus(int id, string status)`, `CreateNode(SyncNode) → int`, `UpdateNodeStatus(int id, string status)`, `CreateFileRecord(SyncFileRecord) → int`, `UpdateFileRecord(int id, string status, string? error, bool? verified)`, `GetIncompleteSession() → SyncSession?`, `GetNodesForSession(int sessionId) → List<SyncNode>`, `GetFileRecordsForNode(int nodeId) → List<SyncFileRecord>`
- [x] T030 [P] Create `Master/Data/Repositories/IgnoreListRepository.cs` — `GetAll() → List<IgnorePattern>`, `Add(string pattern)`, `Remove(int id)`

### Client Database & Repositories

- [x] T031 Create `Client/Data/ClientDatabase.cs` — opens/creates `%APPDATA%\WinDriveSynch\client.db`; `Initialize()` creates tables: ScanRecord, ScanFile, ChangeEvent, ClientConfig (single row), DatabaseBackup with indexes from data-model.md; inserts default ClientConfig row if absent
- [x] T032 [P] Create `Client/Data/Repositories/ScanRepository.cs` — same interface as Master ScanRepository, scoped to client.db
- [x] T033 [P] Create `Client/Data/Repositories/ChangeEventRepository.cs` — same interface as Master, scoped to client.db; `Side` always 'Client'

### Backup Service (Both Apps)

- [x] T034 [P] Create `Master/Services/BackupService.cs` — `RunIfDue()`: checks DatabaseBackup table for latest entry; if >24h ago or no entries, calls `SqliteConnection.BackupDatabase()` to `%APPDATA%\WinDriveSynch\Backups\master-backup-YYYYMMDD.db`; inserts row into DatabaseBackup; queries all rows ordered by CreatedAt DESC and deletes files + rows beyond index 7; `StartDailyTimer()` launches 24h `System.Threading.Timer`
- [x] T035 [P] Create `Client/Services/BackupService.cs` — identical logic for `client.db`, backup named `client-backup-YYYYMMDD.db`

### WinForms Form Shells

- [x] T036 Create all empty Designer-editable form shells in `Master/Forms/`: `MainForm.cs`+`.Designer.cs`+`.resx`, `ProfileManagerForm.cs`+`.Designer.cs`+`.resx`, `IgnoreListForm.cs`+`.Designer.cs`+`.resx`, `SessionHistoryForm.cs`+`.Designer.cs`+`.resx` — each with `InitializeComponent()` only, no business logic; verify each opens in Visual Studio Designer
- [x] T037 Create empty Designer-editable form shell in `Client/Forms/`: `DebugForm.cs`+`.Designer.cs`+`.resx` — opens in Designer with no errors
- [x] T038 [P] Create empty Designer-compatible `Master/Controls/DiffTreeView.cs`+`.Designer.cs` and `Master/Controls/SyncProgressPanel.cs`+`.Designer.cs` — inherit `UserControl`, parameterless constructor, `InitializeComponent()` only, verify drag-onto-form works in Designer
- [x] T039 Push scaffold commit — `git commit -m "scaffold: solution structure, databases, shared models and protocol"` then `git push`

**Checkpoint**: Solution compiles. All table schemas created. All repositories have working CRUD. Form shells open in VS Designer. Backup service creates a backup file and prunes to 7.

---

## Phase 3: User Story 4 — Client Tray App (Priority: P1)

**Goal**: Client launches as a system tray agent (Release) or debug window (Debug). Accepts TCP connections from Master. User can configure the exposed folder via tray menu.

**Independent Test**: Launch Client in Debug build → DebugForm window appears. Launch in Release build → tray icon appears, no window. Right-click tray → Configure Folder → select a folder → verify saved in client.db ClientConfig table.

- [x] T040 [US4] Implement `Client/Forms/TrayApplicationContext.cs` — subclass `ApplicationContext`; create `NotifyIcon` with app icon and tooltip "WinDriveSynch Client"; create `ContextMenuStrip` with items: "View Status" (shows balloon with current folder + connection state), "Configure Folder" (opens `FolderBrowserDialog`, saves result to `ClientDatabase` via direct SQL call), "Exit" (hides tray icon, calls `Application.Exit()`); `notifyIcon.Visible = true` in constructor
- [x] T041 [US4] Implement `Client/Forms/DebugForm.cs` Designer layout — add via Designer: status strip at bottom, split panel (left = log `ListBox`, right = status `GroupBox` with labels for Folder, Connection, Last Activity); `if (DesignMode) return;` guard in `Load` handler
- [x] T042 [US4] Implement `Client/Program.cs` — `#if DEBUG`: `Application.Run(new DebugForm())`. `#else`: `Application.Run(new TrayApplicationContext())`. Both paths call `ClientDatabase.Initialize()` and `BackupService.RunIfDue()` before `Application.Run()`
- [x] T043 [US4] Implement `Client/Services/NetworkServer.cs` — `Start()` creates `TcpListener` on `Constants.TcpPort`; background `Thread` loop: `AcceptTcpClient()`, accept only one connection at a time (reject subsequent with ERROR message); `Stop()` disposes listener; `OnConnected` / `OnDisconnected` events fired for UI wiring; reads CONNECT message, responds CONNECT_ACK with `exposedFolder` from ClientConfig
- [x] T044 [US4] Wire `NetworkServer` events into `TrayApplicationContext` and `DebugForm` — on connect: update tray tooltip to show Master IP; show balloon "Master connected"; on disconnect: reset tooltip; DebugForm log appends each connection event
- [x] T045 [US4] Handle DISCONNECT message in `NetworkServer` — on receiving DISCONNECT or on socket close: fire `OnDisconnected`, dispose TcpClient, loop back to accepting new connections

**Checkpoint**: Client tray icon visible. Configure Folder saves path. Verify `ClientConfig.ExposedFolder` in client.db. Debug build shows DebugForm.
**Commit**: `git commit -m "feat: client tray app with TCP server"` then `git push`

---

## Phase 4: User Story 1 — Scan and Detect All Changes (Priority: P1)

**Goal**: Master connects to Client via IP, both sides scan their folders (MD5+size), Client sends manifest and change log, Master builds accumulated change events.

**Independent Test**: Connect Master to Client. Click Scan. Verify `ScanRecord`+`ScanFile` rows appear in both databases. Verify `ChangeEvent` table populated with correct types (New/Deleted/Renamed/Conflict) by making known file changes between scans.

- [ ] T046 [US1] Implement `Master/Services/NetworkClient.cs` — `Connect(string ip)` creates `TcpClient`, connects to `ip:Constants.TcpPort`, sends CONNECT, reads CONNECT_ACK into `ConnectedExposedFolder` property; `Disconnect()` sends DISCONNECT, closes socket; `SendMessage(string json)` / `ReceiveMessage() → string` using `MessageFrame`; `SendFileFrame` / `ReceiveFileFrame` for binary transfers; `IsConnected` property; `ConnectionLost` event
- [ ] T047 [US1] Implement IGNORE_LIST exchange in `NetworkClient` — `SendIgnoreList(string[] patterns)` sends `IgnoreListMessage`, reads `IgnoreListAckMessage`; called before every scan request
- [ ] T048 [US1] Implement `Master/Services/ScanService.cs` — `ScanFolder(string folderPath, string[] ignorePatterns, IProgress<(int count, string currentFile)> progress) → ScanRecord`: recursively enumerates files; for each: skip if `IgnoreMatcher.IsIgnored`; compute MD5 via `Md5Helper.ComputeHash`; collect `ScanFile`; saves `ScanRecord` + all `ScanFile` rows via `ScanRepository`; returns saved `ScanRecord`
- [ ] T049 [US1] Implement `Client/Services/ScanService.cs` — identical logic to Master ScanService, writes to client.db via Client `ScanRepository`; invoked by `NetworkServer` on receiving `ScanRequestMessage`; sends `ScanProgressMessage` every 100 files; sends `ScanResultMessage` on completion (includes files list and change log)
- [ ] T050 [US1] Handle SCAN_REQUEST / SCAN_PROGRESS / SCAN_RESULT in `Client/Services/NetworkServer.cs` — on `ScanRequestMessage`: call `Client.ScanService.ScanAsync()`, forward progress as `ScanProgressMessage`, send final `ScanResultMessage`; on `IgnoreListMessage`: store patterns in memory for the session
- [ ] T051 [US1] Implement `Master/Services/CompareService.cs` — `AnalyzeChanges(int currentScanId, string side, int profileId) → List<ChangeEvent>`: loads all prior `ScanRecord` for that side; compares current `ScanFile` list against history to detect: **New** (relativePath absent from all prior scans), **Deleted** (in prior scan, absent from current), **Renamed** (missing relativePath but matching Md5Hash+FileSize appears at new path), **Conflict** (same relativePath exists on both Master and Client current scans); saves new `ChangeEvent` rows; returns full accumulated list
- [ ] T052 [US1] Implement Client-side change analysis — add `BuildChangeLog(int currentScanId) → List<ChangeEvent>` to `Client/Services/ScanService.cs` using same four-type detection logic; called after scan completes, before sending `ScanResultMessage`; saves `ChangeEvent` rows to client.db
- [ ] T053 [US1] Implement full scan flow in `Master/Services/NetworkClient.cs` — `RequestClientScan(string[] ignorePatterns, IProgress<ScanProgressMessage> progress) → ScanResultMessage`: sends IGNORE_LIST, sends SCAN_REQUEST, reads SCAN_PROGRESS messages and forwards to progress, reads final SCAN_RESULT; deserializes manifest and change log
- [ ] T054 [US1] Implement scan trigger in `Master/Forms/MainForm.cs` Designer layout — add controls via Designer: IP address `TextBox`, port label (fixed, read-only), `Button` Connect, `Button` Scan (disabled until connected); two `ProgressBar` + `Label` pairs for Master and Client scan progress; `if (DesignMode) return;` in `Load`
- [ ] T055 [US1] Wire scan logic to `MainForm.cs` `Load` handler and button events — Connect button: calls `NetworkClient.Connect()`, updates UI state; Scan button: runs `Master.ScanService.ScanFolder()` on background thread updating Master progress bar; then calls `NetworkClient.RequestClientScan()` updating Client progress bar; then calls `CompareService.AnalyzeChanges()` for both sides

**Checkpoint**: Click Connect → success. Click Scan → both progress bars run. Open `master.db` and `client.db` and verify ScanRecord, ScanFile, ChangeEvent tables populated correctly.
**Commit**: `git commit -m "feat: folder scan and change detection"` then `git push`

---

## Phase 5: User Story 2 — Review Differences with Historical Context (Priority: P1)

**Goal**: Side-by-side tree view showing all change types, session context, per-file metadata, Conflict nodes blocked from selection, subtree checkbox atomicity.

**Independent Test**: After scan with known file differences, tree view groups files correctly. Conflict node is grey and non-checkable. Checking a folder checks entire subtree. "Show unchanged" toggle reveals identical files.

- [ ] T056 [US2] Implement `Master/Controls/DiffTreeView.cs` UserControl Designer layout — add `TreeView` (CheckBoxes=true, DrawMode=OwnerDrawAll) filling the control; expose `public event EventHandler SelectionChanged`; verify drag-onto-form works in VS Designer
- [ ] T057 [US2] Implement tri-state logic in `DiffTreeView.cs` code-behind — `AfterCheck`: set `_isUpdating` flag; recursively call `SetChildrenChecked(node, checked)`; call `UpdateParentState(node.Parent)`; clear flag. `BeforeCheck`: cancel if `node.Tag` is a conflict marker. `DrawNode` override: paint standard checkbox for normal nodes; paint filled square for indeterminate parent nodes
- [ ] T058 [US2] Implement `DiffTreeView.Populate(List<ChangeEvent> masterEvents, List<ChangeEvent> clientEvents, List<ScanFile> masterFiles, List<ScanFile> clientFiles)` method — builds `TreeNode` hierarchy grouped under top-level folders; each file node has `Tag = ChangeEvent`, `ForeColor` by change type (New=DarkGreen, Deleted=DarkOrange, Renamed=DarkBlue, Conflict=Gray); unchanged files added as hidden nodes (filtered by default); node `Text` includes change type label and session number detected
- [ ] T059 [US2] Implement Conflict node display in `DiffTreeView` — Conflict nodes: `Checked=false`, `ForeColor=Gray`; `BeforeCheck` cancels selection; node tooltip reads "Rename required — same filename exists on both sides"
- [ ] T060 [US2] Implement `Master/Controls/SyncProgressPanel.cs` UserControl Designer layout — add via Designer: `ProgressBar` (overall), `Label` (current file name), `Label` (bytes transferred / total), `Label` (elapsed time); expose `Update(int percent, string fileName, long bytesTransferred, long totalBytes)` method called on UI thread; verify opens in Designer
- [ ] T061 [US2] Wire `DiffTreeView` and `SyncProgressPanel` into `Master/Forms/MainForm.cs` Designer — drag both UserControls onto `MainForm` via Designer; add "Show Unchanged" `CheckBox`; add direction `ComboBox` (→ Client / ← Master) per selection; `Apply Sync` button (disabled until nodes checked); layout in `SplitContainer` (top=tree, bottom=progress)
- [ ] T062 [US2] Implement comparison view data binding in `MainForm.cs` — after scan completes: call `DiffTreeView.Populate()` with change events and scan files; wire `SelectionChanged` event to enable/disable Apply Sync button; wire "Show Unchanged" checkbox to `DiffTreeView.ShowUnchanged` property

**Checkpoint**: Scan completes → DiffTreeView populates. New files are green. Conflict files are grey and uncheckable. Check a folder → entire subtree checks. Progress panel renders in Designer.
**Commit**: `git commit -m "feat: diff tree view with historical context"` then `git push`

---

## Phase 6: User Story 3 — Select Files and Apply Sync (Priority: P1)

**Goal**: User selects nodes, sets direction, applies sync. Files copied smallest-first as `.synch`, verified by MD5, renamed on pass or deleted on fail. Pause/Resume. Node-level checkpointing. ChangeEvent cleanup on match.

**Independent Test**: Select mixed nodes (some → Client, some ← Master). Click Apply. Verify `.synch` files appear then disappear (renamed). Verify MD5 matches. Pause mid-transfer → resumes correctly. ChangeEvent rows deleted for synced files.

- [ ] T063 [US3] Implement `Client/Services/FileServer.cs` — handles `FileSendRequestMessage`: create directory if needed, respond `FileSendReadyMessage`, receive `FILE_DATA` binary frame via `MessageFrame.ReadFileFrame`, write to `path + Constants.SynchExtension`; compute MD5 of received `.synch` file via `Md5Helper`; compare with header md5; if match: `File.Move(synchPath, finalPath, overwrite: false)`; if no match or rename throws: `File.Delete(synchPath)`; send `FileReceiveResultMessage`; handles `FileFetchRequestMessage`: open file, send `FILE_DATA` binary frame
- [ ] T064 [US3] Register `FileServer` message handlers in `Client/Services/NetworkServer.cs` — route `FileSendRequest` and `FileFetchRequest` to `FileServer`; log activity to DebugForm if in Debug build
- [ ] T065 [US3] Implement `Master/Services/SyncService.cs` — `StartSync(List<SyncNode> nodes, SyncSession session, CancellationToken cancel, IProgress<SyncProgress> progress)`: iterates nodes in order; per node: set Status=InProgress in DB, sort `SyncFileRecord` list by `FileSize` ascending (SortOrder); per file: (1) ignore check via `IgnoreMatcher`; (2) conflict pre-check via `NetworkClient` or local file check; (3) if MasterToClient: `PushFile()`; if ClientToMaster: `PullFile()`; update `SyncFileRecord` status after each; set node Status=Completed or Failed; advance to next node
- [ ] T066 [US3] Implement `PushFile()` in `Master/Services/SyncService.cs` — send `FileSendRequestMessage`; wait `FileSendReadyMessage`; stream local file via `MessageFrame.WriteFileFrame` in 64KB chunks reporting progress via `IProgress`; receive `FileReceiveResultMessage`; update `SyncFileRecord.VerificationPassed` and Status
- [ ] T067 [US3] Implement `PullFile()` in `Master/Services/SyncService.cs` — send `FileFetchRequestMessage`; receive `FILE_DATA` binary frame; write to local `path + Constants.SynchExtension`; compute MD5 via `Md5Helper`; compare with header md5; if match: `File.Move(synchPath, finalPath, overwrite: false)` catching `IOException` for race condition; if mismatch or exception: `File.Delete(synchPath)`, set Status=Failed; send `FileReceiveResultMessage` back to Client; update `SyncFileRecord`
- [ ] T068 [US3] Implement `Master/Services/SessionManager.cs` — `CreateSession(int profileId, List<SyncNode> nodes) → SyncSession`: writes `SyncSession` + `SyncNode` + `SyncFileRecord` rows (files sorted by FileSize → SortOrder); `SaveNodeComplete(int nodeId)`: set Status=Completed; `SaveNodeInterrupted(int nodeId)`: set Status=Pending (reset for resume); `GetIncompleteSession() → SyncSession?`: query Status IN ('InProgress','Paused'); `CleanSynchFiles(string nodePath)`: delete all `*.synch` files under nodePath before node restart
- [ ] T069 [US3] Implement ChangeEvent cleanup after successful transfer in `SyncService` — after each `SyncFileRecord` Status=Completed: query both Master and Client `ScanRepository` for file at `RelativePath`; if both return matching Md5Hash+FileSize: call `ChangeEventRepository.DeleteForPath()` on both Master and Client databases
- [ ] T070 [US3] Implement Pause / Resume in `Master/Services/SyncService.cs` — expose `Pause()` sets `CancellationToken`; paused at next file boundary; `Resume(SyncSession session)`: reload session; skip Completed nodes; find first Pending node; call `SessionManager.CleanSynchFiles(node.NodePath)`; restart node from SortOrder 1
- [ ] T071 [US3] Wire Apply Sync, Pause, Resume buttons in `Master/Forms/MainForm.cs` — Apply Sync: collect selected `DiffTreeView` nodes + direction, create `SyncSession` via `SessionManager`, call `SyncService.StartSync()` on background thread; Pause: call `SyncService.Pause()`; Resume: call `SyncService.Resume()`; wire `IProgress<SyncProgress>` to `SyncProgressPanel.Update()` via `this.Invoke()` on UI thread
- [ ] T072 [US3] Implement results summary in `Master/Forms/MainForm.cs` — on sync completion: show `MessageBox` or inline panel with total Completed, Skipped, Failed counts; list any Failed files with error detail; enable re-scan button

**Checkpoint**: Full sync cycle works on both test PCs. `.synch` files appear then rename. MD5 verified. Pause and Resume work. ChangeEvent rows clean up. Results summary shows.
**Commit**: `git commit -m "feat: file sync with .synch verification and pause/resume"` then `git push`

---

## Phase 7: User Story 5 — Resume an Interrupted Session (Priority: P2)

**Goal**: On Master launch, detect incomplete session, offer resume. Skip completed nodes. Restart interrupted node from scratch after cleaning `.synch` files. Reuse saved scan manifests (no re-scan needed).

**Independent Test**: Start sync, kill Master mid-transfer. Relaunch Master, reconnect to Client. Resume prompt appears. Only remaining files transferred. Completed nodes skipped. Verify using session DB rows.

- [ ] T073 [US5] Implement incomplete session detection on launch in `Master/Forms/MainForm.cs` `Load` handler — call `SessionManager.GetIncompleteSession()`; if found: show `MessageBox.Show("Incomplete session found from [date]. Resume?", buttons: Yes/No)` before showing main UI; if Yes: load session and restore UI state (connected IP, folder paths from session's ProfileId)
- [ ] T074 [US5] Implement session restore UI state in `MainForm.cs` — on resume: populate IP field and folder labels from `SyncProfile` linked to `SyncSession.ProfileId`; show "Resuming session from [date]" status label; disable Connect/Scan buttons (not needed for resume); enable Resume button directly
- [ ] T075 [US5] Implement scan manifest reuse on resume in `Master/Services/SyncService.cs` — if `SyncSession.MasterScanId` and `ClientScanId` are set: load scan data from `ScanRepository` instead of re-scanning; display "Using saved scan from [date]" in Master status area; skip IGNORE_LIST + SCAN_REQUEST/RESULT exchange with Client
- [ ] T076 [US5] Handle post-reboot Client reconnect for resume — when Master reconnects to Client after reboot: send CONNECT with saved `sessionId` field; Client `NetworkServer` stores it; if Client's saved scan manifest matches sessionId in client.db: skip re-scan on Client side too

**Checkpoint**: Kill Master mid-sync, relaunch, reconnect, resume. Only pending files transfer. DB node statuses reflect correct state throughout.
**Commit**: `git commit -m "feat: session resume after interruption or reboot"` then `git push`

---

## Phase 8: User Story 6 — Save and Reuse Connection Profiles (Priority: P2)

**Goal**: User saves named profiles. Profiles load on launch. Selecting a profile populates all connection fields.

**Independent Test**: Enter IP and folder paths, save as "Work Laptop". Close Master. Reopen. Profile appears in dropdown. Select it → IP and folder fields populated correctly.

- [ ] T077 [US6] Implement `Master/Forms/ProfileManagerForm.cs` Designer layout — add via Designer: `ListBox` of profiles (left), `TextBox` fields for Name, IP, Local Folder (Browse button), Remote Folder; Add, Save, Delete buttons; opens from MainForm menu or toolbar
- [ ] T078 [US6] Wire `ProfileRepository` into `ProfileManagerForm.cs` — `Load` handler: populate ListBox from `ProfileRepository.GetAll()`; Add: create new `SyncProfile`, save, refresh list; Delete: confirm then `ProfileRepository.Delete()`; Save: update existing; `if (DesignMode) return;` guard
- [ ] T079 [US6] Add profile selector to `Master/Forms/MainForm.cs` Designer layout — add `ComboBox` (profile list) + "Manage Profiles" button in connection panel; on selection: populate IP TextBox and folder labels from selected profile; on Connect: call `ProfileRepository.UpdateLastUsed()`

**Checkpoint**: Create and save profile. Close and reopen Master. Select profile from dropdown. IP and folders populate. Verify `SyncProfile` row in master.db.
**Commit**: `git commit -m "feat: connection profiles save and reuse"` then `git push`

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Remaining UI forms, error handling, validation, end-to-end test walkthrough.

- [ ] T080 [P] Implement `Master/Forms/IgnoreListForm.cs` Designer layout and wiring — `ListView` showing patterns; checkmark for IsDefault; Add button opens input dialog; Remove button (disabled for defaults); saves via `IgnoreListRepository`; opened from MainForm Settings menu
- [ ] T081 [P] Implement `Master/Forms/SessionHistoryForm.cs` Designer layout and wiring — `ListView` of past `SyncSession` rows (date, profile, status, file counts); click row: lower panel shows `SyncFileRecord` detail for that session (file, status, error); data from `SessionRepository`
- [ ] T082 Add ERROR message handling to `Master/Services/NetworkClient.cs` — if any `ReadMessage()` returns an ERROR type message: throw typed `SyncNetworkException(code, message)`; `MainForm.cs` catches and shows user-friendly MessageBox per error code (FOLDER_NOT_FOUND, DISK_FULL, PERMISSION_DENIED, etc.)
- [ ] T083 Add `DesignMode` guards and null checks to all form `Load` handlers — audit each form: confirm `if (DesignMode) return;` present before any DB or network call; confirm no service calls in constructors
- [ ] T084 Validate daily backup on both test PCs — manually trigger `BackupService.RunIfDue()` by clearing the DatabaseBackup table; verify backup file created in `%APPDATA%\WinDriveSynch\Backups\`; add 8 entries and verify 7-day retention deletes the oldest
- [ ] T085 End-to-end quickstart.md walkthrough on both test PCs — follow every step in `quickstart.md`; verify first sync, resume, profiles, ignore list, and history all work; fix any discrepancies found
- [ ] T086 Push final polish commit — `git commit -m "feat: ignore list, session history, error handling"` then merge `001-folder-sync` into `main`: `git checkout main && git merge 001-folder-sync && git push`

---

## Dependencies & Execution Order

### Phase Dependencies

```
Phase 1 (Setup)       → no dependencies, start immediately
Phase 2 (Foundational)→ depends on Phase 1 · BLOCKS all user story phases
Phase 3 (US4 · Client)→ depends on Phase 2
Phase 4 (US1 · Scan)  → depends on Phase 2 + Phase 3 (Client must run to test scan)
Phase 5 (US2 · Tree)  → depends on Phase 4 (needs scan data to display)
Phase 6 (US3 · Sync)  → depends on Phase 5 (needs tree selection UI)
Phase 7 (US5 · Resume)→ depends on Phase 6 (needs sessions to resume)
Phase 8 (US6 · Profiles)→ depends on Phase 2 (DB ready); UI integrates with Phase 4
Phase 9 (Polish)      → depends on all phases complete
```

### User Story Dependencies

| Story | Depends On | Note |
|-------|-----------|------|
| US4 — Client Tray | Phase 2 | No story dependency; standalone |
| US1 — Scan | Phase 2, US4 | Client must be running to test end-to-end |
| US2 — Tree View | US1 | Needs scan data to populate |
| US3 — Apply Sync | US2 | Needs tree selection to drive transfer |
| US5 — Resume | US3 | Needs sessions to interrupt |
| US6 — Profiles | Phase 2 | Mostly independent; wire into US1 UI |

### Within Each Phase — Execution Order

```
Models [P] → Protocol [P] → Utilities [P]   (all parallel within Phase 2)
     ↓
Databases → Repositories [P]
     ↓
Form shells [P] → Scaffold commit
     ↓
Per story: Designer layout → Code-behind (Load guards) → Service wiring → Background thread → Commit
```

### Parallel Opportunities

- **Phase 2**: T009–T015 (models), T016–T021 (protocol), T022–T024 (utilities) — all three groups can run in parallel; within each group, all tasks are parallel
- **Phase 2**: T026–T030 (Master repositories) all parallel; T032–T033 (Client repositories) parallel; T034–T035 (backup services) parallel
- **Phase 9**: T080 (IgnoreListForm) and T081 (SessionHistoryForm) parallel

---

## Parallel Example: Phase 2 Foundation

```
# Run simultaneously — all different files, no shared dependencies:
Task T009: Core/Models/ScanFile.cs
Task T010: Core/Models/ScanRecord.cs
Task T011: Core/Models/ChangeEvent.cs
Task T012: Core/Models/SyncProfile.cs
Task T016: Core/Protocol/MessageType.cs
Task T017: Core/Protocol/MessageFrame.cs
Task T022: Core/Utilities/Md5Helper.cs
Task T023: Core/Utilities/IgnoreMatcher.cs
```

## Parallel Example: Phase 3 (US4)

```
# After T040 (TrayApplicationContext) completes:
Task T041: DebugForm Designer layout   [parallel with T040 if two devs]
Task T043: NetworkServer               [parallel with T041]
```

---

## Implementation Strategy

### MVP: Phases 1–6 (US4 + US1 + US2 + US3)

1. Complete **Phase 1** (Setup) → baseline commit pushed to GitHub
2. Complete **Phase 2** (Foundation) → scaffold commit pushed
3. Complete **Phase 3** (US4 — Client tray) → Client running and accepting connections
4. Complete **Phase 4** (US1 — Scan) → end-to-end scan working, DB populated
5. Complete **Phase 5** (US2 — Tree view) → differences visible in UI
6. Complete **Phase 6** (US3 — Apply sync) → files actually transfer and verify
7. **STOP and TEST on both PCs**: full sync cycle works, `.synch` naming correct, MD5 verified
8. Deploy to test PCs, gather feedback

### Incremental Post-MVP

9. **Phase 7** (US5 — Resume) → interruption recovery
10. **Phase 8** (US6 — Profiles) → convenience for regular use
11. **Phase 9** (Polish) → history, ignore list UI, error handling

### GitHub Commit Checkpoints

| After Phase | Commit Message |
|-------------|---------------|
| Phase 1 complete | `docs: baseline spec, plan, and tasks` |
| Phase 2 complete | `scaffold: solution structure, databases, shared models and protocol` |
| Phase 3 complete | `feat: client tray app with TCP server` |
| Phase 4 complete | `feat: folder scan and change detection` |
| Phase 5 complete | `feat: diff tree view with historical context` |
| Phase 6 complete | `feat: file sync with .synch verification and pause/resume` |
| Phase 7 complete | `feat: session resume after interruption or reboot` |
| Phase 8 complete | `feat: connection profiles save and reuse` |
| Phase 9 complete | `feat: ignore list, session history, error handling` → merge to `main` |

---

## Notes

- `[P]` = different files, no dependency on sibling tasks in same phase
- `[US#]` maps task to user story for traceability
- All forms: open in VS Designer before writing any code-behind logic
- `if (DesignMode) return;` required at top of every form `Load` handler that touches DB or network
- Services injected via properties after construction, never via constructor
- Commit only when the complete feature compiles and is verified on both test PCs
- Master test PC and Client test PC must both be running for Phases 3–9 end-to-end verification
