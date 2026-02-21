# Quickstart: Network Folder Synchronizer

**Branch**: `001-folder-sync` | **Date**: 2026-02-21

---

## Prerequisites

| Requirement | Detail |
|-------------|--------|
| OS | Windows 10 or Windows 11 (x64) |
| Runtime | .NET 8 Desktop Runtime (or SDK for development) |
| Network | Both PCs on the same local network (LAN/Wi-Fi) |
| Firewall | TCP port `54321` open on the Client PC (inbound) |

---

## Solution Structure

```
WinDriveSynch.sln
├── Master/          — Full WinForms UI application (run on your primary PC)
├── Client/          — Tray agent application (run on the remote PC)
├── Core/            — Shared models, protocol, utilities
└── Tests/           — Unit and integration tests
```

---

## WinForms Designer Rules

All forms in this project are **Designer-editable**. Follow these rules to keep them that way:

| Rule | Detail |
|------|--------|
| Partial class pattern | Every form has `.cs` (logic) + `.Designer.cs` (generated) + `.resx` (resources) |
| No controls in constructors | Only `InitializeComponent()` goes in the constructor |
| Services via properties | Inject services after construction, use them in `Load` handler — never in constructor |
| `DesignMode` guard | Wrap any DB/network calls in `if (DesignMode) return;` at the top of `Load` handlers |
| Custom controls = UserControls | `DiffTreeView` and `SyncProgressPanel` are `UserControl` subclasses — parameterless constructors, designer-settable properties |

Opening in Designer: right-click any `.cs` form file in Solution Explorer → **View Designer** (`Shift+F7`).

---

## Development Setup

### 1. Clone and open

```bash
git clone <repo-url>
cd WinDriveSynch
```

Open `WinDriveSynch.sln` in Visual Studio 2022+ (or Rider).

### 2. Restore packages

```bash
dotnet restore
```

### 3. Build

```bash
dotnet build
```

### 4. Run tests

```bash
dotnet test
```

---

## Running in Development (Debug Mode)

### Start the Client (Debug)

In Visual Studio, set **Client** as the startup project and run in **Debug** configuration.

The Client launches with a **full debug UI window** showing:
- Connection status
- Real-time message log from Master
- Current scan progress
- File transfer activity
- Configured folder path

This is intentional — the debug UI is only shown in the `Debug` build. In `Release`, the Client goes straight to the system tray.

### Start the Master

Set **Master** as the startup project and run. The Master UI opens.

For testing on a single machine, run both projects simultaneously (e.g., use "Multiple Startup Projects" in Visual Studio).

---

## Running in Production (Release Mode)

### Client PC setup

1. Publish the Client project in Release mode:
   ```bash
   dotnet publish Client -c Release -r win-x64 --self-contained false -o ./publish/client
   ```
2. Copy the `publish/client` folder to the remote PC.
3. Run `Client.exe` — it starts directly in the **system tray** (no window).
4. Right-click the tray icon → **Configure Folder** → select the folder to expose.

### Master PC setup

1. Publish the Master project:
   ```bash
   dotnet publish Master -c Release -r win-x64 --self-contained false -o ./publish/master
   ```
2. Run `Master.exe` on the primary PC.

---

## First Sync Walkthrough

1. **Start Client** on the remote PC (tray icon appears).
2. Right-click tray icon → **Configure Folder** → select the folder to expose.
3. **Open Master** on the primary PC.
4. Enter the remote PC's **IP address** in the connection field.
5. Click **Connect** — Master connects to Client and confirms ready.
6. Select your **local folder** (Browse button).
7. Click **Scan** — both sides scan concurrently. Progress is shown for each side.
8. Review the **side-by-side tree view**:
   - **New** (green) — exists on one side only, eligible to copy
   - **Deleted** (orange) — existed before, now gone on one side
   - **Renamed** (blue) — same content, different path
   - **Conflict** (grey, locked) — same filename on both sides; rename externally first
9. **Check nodes** to include in sync. Checking a folder selects its entire subtree.
10. For each checked node, set the **copy direction** (→ Client or ← Master).
11. Click **Apply Sync** — files transfer smallest-to-largest within each node.
12. Monitor **progress bar** and per-file status.
13. Click **Pause** at any time; click **Resume** to continue.
14. On completion, review the **Results Summary**.

---

## Resuming an Interrupted Session

If the session was interrupted (network drop, app closed, PC rebooted):

1. Relaunch Master (and ensure Client is running).
2. Connect to the Client.
3. Master detects the incomplete session and prompts: **"Resume previous session?"**
4. Click **Resume** — completed nodes are skipped; the last incomplete node restarts from scratch (smallest file first). Any leftover `.synch` temp files are cleaned up automatically.

---

## Data Storage Locations

| Location | Contents |
|----------|----------|
| `%APPDATA%\WinDriveSynch\master.db` | Master SQLite database |
| `%APPDATA%\WinDriveSynch\client.db` | Client SQLite database |
| `%APPDATA%\WinDriveSynch\Backups\` | Daily SQLite backups (7-day rolling) |

Backups are created automatically:
- On application startup if last backup was more than 24 hours ago
- Every 24 hours while the application is running
- Backups older than 7 days are deleted automatically

---

## Firewall Configuration

The Client listens on a fixed TCP port. If Windows Firewall blocks the connection:

```powershell
# Run as Administrator on the Client PC
New-NetFirewallRule -DisplayName "WinDriveSynch Client" `
  -Direction Inbound -Protocol TCP -LocalPort 54321 -Action Allow
```

---

## Ignore List

The Master maintains an ignore list (pre-populated defaults):

| Pattern | What it excludes |
|---------|-----------------|
| `Thumbs.db` | Windows thumbnail cache |
| `desktop.ini` | Windows folder settings |
| `*.tmp` | Temporary files |
| `*.temp` | Temporary files |
| `.DS_Store` | macOS metadata (if folders are shared) |
| `~$*` | Office temporary files |
| `*.lnk` | Windows shortcut files |

Manage the ignore list in Master → **Settings → Ignore List**.

---

## Test PC Sync Workflow

### Commit cadence

| When | Action |
|------|--------|
| After `tasks.md` created | `git commit -m "docs: baseline spec, plan, and tasks"` then push |
| After scaffold code compiles | `git commit -m "scaffold: solution structure and empty projects"` then push |
| After each feature verified on both PCs | `git commit -m "feat: <feature name>"` then push |

### Getting the latest build onto the Client test PC

**If Git is installed on the Client PC:**
```bash
git pull
dotnet build Client
# Run Client\bin\Debug\net8.0-windows\Client.exe
```

**If no Git on the Client PC (robocopy from dev machine):**
```powershell
# From your development PC — publish then push over the network
dotnet publish Client -c Release -r win-x64 --self-contained false -o .\publish\client
robocopy .\publish\client \\ClientPC\Share\WinDriveSynch /MIR /Z
```
Replace `\\ClientPC\Share\WinDriveSynch` with the actual UNC path or mapped drive to the Client PC.

**Once file transfer is working:** use WinDriveSynch itself to push the Client build output to the Client PC's sync folder, then manually restart `Client.exe`. See `plan.md → Option C`.

---

## Key Behaviours to Know

- **Conflict files** (same filename on both sides) are shown in the tree but **cannot be selected**. Rename the file externally on one side, then re-scan.
- **File transfer uses `.synch` temp names** — e.g., `report.docx` arrives as `report.docx.synch`. After MD5 verification, it is renamed to `report.docx`. If verification fails, the `.synch` file is deleted and the error is logged.
- **Node-level resume** — if a node (folder) is partially transferred when interrupted, the entire node restarts on resume. Files already completed in previous nodes are not re-transferred.
- **Change events persist** across sessions until both sides have the same file (matching MD5 + file size). Then the event is removed from the database automatically.
