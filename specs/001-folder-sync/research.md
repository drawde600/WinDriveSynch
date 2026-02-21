# Research: Network Folder Synchronizer

**Branch**: `001-folder-sync` | **Date**: 2026-02-21
**Purpose**: Resolve all technical unknowns before Phase 1 design

---

## 1. SQLite Backup Strategy (.NET 8)

**Decision**: Use the SQLite Online Backup API via `SqliteConnection.BackupDatabase()` (available in `Microsoft.Data.Sqlite`). Trigger daily via a `System.Threading.Timer` or on application startup if last backup was >24h ago. Retain only the last 7 backups; delete older files sorted by creation date.

**Approach**:
```
- Backup file naming: master-backup-YYYYMMDD.db (one per day, overwrites same-day)
- On backup: call connection.BackupDatabase(destConnection, "main", "main", -1, null, 0)
- After backup: list all backup files, sort by date, delete any beyond the 7 most recent
- Backup directory: <AppData>\WinDriveSynch\Backups\
- Run at: app startup (if last backup > 24h) + 24h timer while running
```

**Rationale**: `BackupDatabase()` is the official safe online backup method — it works even while the database is in use, uses SQLite's internal backup API, and produces a valid consistent database file. File copy during use is unsafe. WAL checkpoint is for WAL-mode optimization, not backup.

**Alternatives considered**:
- `File.Copy()` — unsafe during active connections; can produce corrupt backup
- Third-party backup libraries — unnecessary overhead; built-in API is sufficient

---

## 2. WinForms System Tray (NotifyIcon)

**Decision**: Use `NotifyIcon` with a custom `ApplicationContext` subclass (`TrayApplicationContext`). The `ApplicationContext` manages application lifetime without a visible form. In Debug builds, show a `DebugForm` on startup. In Release builds, suppress all windows and run tray-only.

**Approach**:
```csharp
// Program.cs — Debug build
#if DEBUG
    Application.Run(new DebugForm());    // Shows a full WinForms window
#else
    Application.Run(new TrayApplicationContext());  // Tray-only
#endif
```

**TrayApplicationContext**:
- Instantiate `NotifyIcon` with icon, tooltip, and `ContextMenuStrip`
- Handle `NotifyIcon.DoubleClick` to show status (optional)
- Tray menu items: "View Status", "Configure Folder", "Exit"
- For balloon notifications: `notifyIcon.ShowBalloonTip(duration, title, text, icon)`
- On exit: `notifyIcon.Visible = false; Application.Exit()`

**Rationale**: `ApplicationContext` is the correct WinForms pattern for tray apps — it keeps the message loop running without a visible form. Using conditional compilation (`#if DEBUG`) for the debug UI is the simplest, zero-config approach.

**Alternatives considered**:
- Command-line `--debug` flag — more flexible but adds argument parsing complexity; build-mode is simpler for this use case
- Hiding the main form (`Form.ShowInTaskbar = false; Form.WindowState = Minimized`) — works but leaves the window in memory; ApplicationContext is cleaner

---

## 3. TCP File Transfer Protocol (.NET 8)

**Decision**: Use `TcpListener` (server/Client) and `TcpClient` (initiator/Master) with `NetworkStream`. Frame all messages with a 4-byte little-endian length prefix followed by a JSON header (message type + metadata), then raw binary payload for file data. Use a background `Thread` (not async/await) for the server loop to keep WinForms compatibility simple.

**Message framing**:
```
[4 bytes: total payload length (int32, little-endian)]
[N bytes: payload]

Payload structure per message type:
  - Control messages: pure JSON (UTF-8)
  - FILE_DATA: JSON header (with filename, fileSize, md5) + binary file bytes
```

**Fixed port**: Defined as a constant in `Core/Constants.cs` (e.g., `TcpPort = 54321`).

**File streaming pattern**:
```
Sender: open FileStream → read in 64KB chunks → write each chunk to NetworkStream
Receiver: read chunks from NetworkStream → write to <filename>.synch → compute MD5 incrementally
```

**Progress reporting**: Sender reports bytes sent to the Master UI via `Progress<long>` callback; UI updates every 2 seconds via timer to avoid flooding.

**Rationale**: Length-prefix framing is the standard approach for binary TCP protocols — avoids delimiter-in-data problems, works with any payload type (JSON or binary). 64KB chunks balance memory use vs throughput. Background thread avoids WinForms async complications.

**Alternatives considered**:
- `SignalR` / HTTP — heavyweight, requires web server, not appropriate for LAN desktop app
- Named pipes — only works on same machine; rules out cross-PC communication
- `async/await` with `await networkStream.ReadAsync()` — viable but requires careful SynchronizationContext management in WinForms; sync thread is simpler for this scope

---

## 4. MD5 Hash Computation (Streaming, Large Files)

**Decision**: Use `System.Security.Cryptography.MD5.Create()` with `ComputeHash(Stream)`. The stream-based overload processes the file in internal chunks without loading it fully into memory.

**Pattern**:
```csharp
using var md5 = MD5.Create();
using var stream = File.OpenRead(filePath);
byte[] hash = md5.ComputeHash(stream);
string hex = Convert.ToHexString(hash).ToLowerInvariant();
```

**For post-transfer incremental verification**: Use `MD5.TransformBlock` / `MD5.TransformFinalBlock` while receiving chunks, so the hash is computed as bytes arrive without a second file read.

**Performance for 10,000 files**: MD5 computation is I/O-bound. For scan performance, scan files in parallel using `Parallel.ForEach` with a degree of parallelism capped at `Environment.ProcessorCount` (or 4, whichever is less) to avoid saturating disk I/O. Expected: ~10,000 small files in under 30 seconds on a standard SSD.

**Alternatives considered**:
- SHA256 — more collision-resistant but ~30% slower; MD5 + file size dual-fingerprint is sufficient per spec
- xxHash / MurmurHash — faster but not in BCL; adds dependency; MD5 is adequate

---

## 5. WinForms TreeView with Tri-State Checkboxes

**Decision**: Use `TreeView` with `CheckBoxes = true` and implement tri-state (checked / unchecked / indeterminate) via custom owner-draw or by intercepting `AfterCheck`. For subtree atomicity, handle `AfterCheck` to recursively check/uncheck all child nodes. Conflict nodes are made non-selectable by disabling their `TreeNode` and applying a distinct `ForeColor`.

**Pattern**:
```csharp
treeView.AfterCheck += (s, e) => {
    if (_isUpdating) return;
    _isUpdating = true;
    SetChildChecked(e.Node, e.Node.Checked);  // Propagate to subtree
    UpdateParentState(e.Node.Parent);           // Set parent to indeterminate if mixed
    _isUpdating = false;
};
```

**Conflict node (non-selectable)**:
```csharp
conflictNode.ForeColor = Color.Gray;
conflictNode.Checked = false;
// Override: in BeforeCheck event, cancel if node is a conflict
treeView.BeforeCheck += (s, e) => { if (e.Node.Tag is ConflictFile) e.Cancel = true; };
```

**Tri-state indeterminate state**: WinForms `TreeView` does not natively support indeterminate checkbox state. Implement by owner-drawing the checkbox using `TreeViewDrawMode.OwnerDrawAll` and painting a filled square for the indeterminate state.

**Rationale**: Built-in TreeView is sufficient; no third-party control needed. The `AfterCheck` + `BeforeCheck` pattern handles subtree atomicity cleanly.

---

## 6. Safe Atomic File Rename on Windows (.NET)

**Decision**: Use `File.Move(sourcePath, destPath, overwrite: false)` for the final rename from `.synch` to the target filename. On Windows, `File.Move()` within the same drive/volume is atomic at the OS level (single `MoveFile` syscall). Cross-drive moves are not atomic but are not expected in this scenario (both the `.synch` file and the final destination are in the same folder).

**Sequence**:
```
1. Receive file → write to destination\filename.ext.synch
2. Compute MD5 of received .synch file
3. If MD5 matches scanned value:
     File.Move("filename.ext.synch", "filename.ext", overwrite: false)
     → if File.Move throws (destination appeared): delete .synch, record conflict error
4. If MD5 mismatch:
     File.Delete("filename.ext.synch")
     Record transfer error
```

**On resume — stale .synch cleanup**:
```csharp
// Before restarting an interrupted node, delete any .synch files in the node's subtree
foreach (var synchFile in Directory.GetFiles(nodePath, "*.synch", SearchOption.AllDirectories))
    File.Delete(synchFile);
```

**Rationale**: Same-volume `File.Move` is atomic on Windows NTFS. `overwrite: false` ensures we never silently overwrite a file that appeared between verification and rename — instead it throws, which we catch and treat as a conflict error. This matches the spec's safety requirement.

**Alternatives considered**:
- `FileStream` + manual copy then delete source — not atomic, risks partial writes being visible
- Transactions (TxF) — Windows transactional file system is deprecated since Windows 10; avoid

---

## 7. Client Debug vs Production Mode

**Decision**: Use `#if DEBUG` / `#else` conditional compilation in `Client/Program.cs`. Debug build shows a `DebugForm` (full WinForms window with connection log, scan progress, file transfer log). Release build runs `TrayApplicationContext` (tray-only, no window).

**DebugForm contents** (debug mode only):
- Connection status panel
- Real-time log of messages received from Master
- Current scan progress
- File transfer activity log
- Current exposed folder path

**Rationale**: Build-mode is zero friction — no flags to pass, no settings to configure. Developers always get the debug UI; production deployments are always tray-only. This mirrors the user's intent: "initially while we are debugging provide UI to client, when already production level minimized to tray."

---

## 8. WinForms Designer Compatibility

**Decision**: All forms use the standard partial-class pattern (`Form.cs` + `Form.Designer.cs` + `Form.resx`). No control instantiation in constructors or `Load` handlers beyond what the Designer generates. Custom reusable controls are implemented as `UserControl` subclasses.

**Rules for Designer compatibility**:

1. **Never instantiate controls in code** — all controls are added via the Designer; only event handlers and data-binding go in `.cs`.
2. **UserControl for all reusable UI** — the tri-state `DiffTreeView` and `SyncProgressPanel` are `UserControl` subclasses with:
   - Public parameterless constructor
   - All designer-settable properties with sensible defaults
   - No constructor-injected services (use property injection or `Initialize(service)` method called from the parent form's `Load` event)
3. **Service injection pattern for forms**:
   ```csharp
   // Constructor takes only what the Designer needs (nothing)
   public MainForm() { InitializeComponent(); }

   // Services set after construction, before Show()
   public ISyncService SyncService { get; set; }
   public ISessionManager SessionManager { get; set; }

   // Used in Load event, never in constructor
   private void MainForm_Load(object sender, EventArgs e) { ... }
   ```
4. **Design-time guards**: Any code that would fail at design time (e.g., database access, network calls) is wrapped with `if (DesignMode) return;` at the top of `Load` handlers.
5. **Resources via .resx**: Icons, images, and localizable strings go in the `.resx` file — not hardcoded in `.Designer.cs`.

**Rationale**: Designer-editable forms are essential for rapid UI iteration. The partial-class pattern ensures generated layout code is never mixed with business logic, and both can coexist safely. UserControls for `DiffTreeView` and `SyncProgressPanel` allow them to be dragged onto forms in the Designer like any standard control.

---

## 9. SQLite Schema Approach

**Decision**: Use `Microsoft.Data.Sqlite` (official Microsoft package, lightweight, no ORM). Define schema migrations inline in the database initialization class. Use parameterized queries throughout (no string interpolation in SQL). Two separate databases: `master.db` (on Master PC) and `client.db` (on Client PC).

**NuGet packages**:
- `Microsoft.Data.Sqlite` (v8.x) — SQLite access
- `NUnit` + `NSubstitute` — testing

**Connection string**: `Data Source=<AppData>\WinDriveSynch\master.db` with `Cache=Shared` for same-process reuse.

**Rationale**: Lightweight, no EF Core overhead, full control over SQL. Appropriate for a desktop utility with simple relational needs.
