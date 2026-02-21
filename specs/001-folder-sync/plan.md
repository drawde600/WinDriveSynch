# Implementation Plan: Network Folder Synchronizer

**Branch**: `001-folder-sync` | **Date**: 2026-02-21 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-folder-sync/spec.md`

## Summary

Build a two-component Windows desktop synchronization tool consisting of a **Master** (WinForms full UI) and a **Client** (WinForms tray agent). The Master drives all operations: it connects to the Client via plain TCP, triggers scans on both sides (collecting MD5 hash + file size per file), receives the Client's scan manifest and accumulated change log, and presents a side-by-side tree view for the user to review differences and select what to copy. Files are transferred smallest-first per node using a safe `.synch` temp-file naming strategy with mandatory post-copy MD5 verification. Sessions are checkpointed at node level and survive reboots of either PC. All state — scan history, change log, sessions, profiles, ignore list — is stored in SQLite databases on each side, with daily automated backups (7-day rolling retention).

## Technical Context

**Language/Version**: C# 12 / .NET 8 (LTS)
**Primary Dependencies**:
- `System.Windows.Forms` — WinForms UI for Master and Client debug mode
- `Microsoft.Data.Sqlite` — SQLite database access (NuGet)
- `System.Net.Sockets` (TcpListener / TcpClient / NetworkStream) — custom TCP protocol
- `System.Security.Cryptography.MD5` — streaming MD5 hash computation
- `System.IO.Compression` — optional for backup archiving

**Storage**: SQLite — one database per application (Master DB, Client DB). Daily automated backup with 7-day rolling retention using SQLite Online Backup API.
**Testing**: NUnit 4 + NSubstitute (mocking)
**Target Platform**: Windows 10/11 x64, .NET 8 Runtime
**Project Type**: Multi-project Visual Studio Solution — 2 WinForms apps + 1 shared library + 1 test project
**Performance Goals**:
- Scan 10,000 files in under 30 seconds
- Diff tree view renders and is navigable within 5 seconds of manifests being available
- Progress updates at minimum every 2 seconds during transfer
- Resume starts transferring within 3 seconds of user clicking Resume

**Constraints**:
- Fixed TCP port (not user-configurable)
- No network encryption (plain TCP, trusted LAN)
- Session checkpointed at node level (interrupted node restarts fully)
- File transfer uses `.synch` temp file; final name written only after MD5 verification passes
- Client runs tray-only in Release builds; shows full debug UI window in Debug builds
- SQLite daily backup: 7-day rolling retention, auto-delete oldest
- **All WinForms forms must be Designer-editable**: every form follows the standard partial-class pattern — `FormName.cs` (logic) + `FormName.Designer.cs` (generated layout) + `FormName.resx` (resources). No programmatic control creation inside constructors or load handlers that would break designer compatibility.
- **Custom controls must be Designer-compatible**: any reusable control (e.g., tri-state TreeView, side-by-side diff panel) is implemented as a `UserControl` or `Control` subclass with a public parameterless constructor, design-time defaults, and no dependencies on runtime-only services injected via constructor.

**Scale/Scope**: Single folder pair per sync session; 1 Master connected to 1 Client at a time

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

> Constitution is a blank template — no project-specific principles have been ratified. No gates apply. Proceeding without violations.

## Project Structure

### Documentation (this feature)

```text
specs/001-folder-sync/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output — TCP protocol definitions
│   └── tcp-protocol.md
└── tasks.md             # Phase 2 output (/speckit.tasks — NOT created here)
```

### Source Code (repository root)

```text
WinDriveSynch.sln

Master/                                  # WinForms Master application
├── Program.cs
├── Forms/
│   ├── MainForm.cs                      # Primary UI: connect, scan, tree view, sync controls
│   ├── MainForm.Designer.cs             # [Designer-generated — do not edit manually]
│   ├── MainForm.resx
│   ├── ProfileManagerForm.cs            # Saved profile CRUD
│   ├── ProfileManagerForm.Designer.cs
│   ├── ProfileManagerForm.resx
│   ├── IgnoreListForm.cs                # Ignore pattern management
│   ├── IgnoreListForm.Designer.cs
│   ├── IgnoreListForm.resx
│   ├── SessionHistoryForm.cs            # Past sync session log viewer
│   ├── SessionHistoryForm.Designer.cs
│   └── SessionHistoryForm.resx
├── Controls/
│   ├── DiffTreeView.cs                  # Designer-compatible UserControl — tri-state tree with conflict colouring
│   ├── DiffTreeView.Designer.cs
│   ├── SyncProgressPanel.cs             # Designer-compatible UserControl — progress bar + file label
│   └── SyncProgressPanel.Designer.cs
├── Services/
│   ├── ScanService.cs                   # Local folder scan (MD5 + size)
│   ├── CompareService.cs                # Manifest diff + change event accumulation
│   ├── SyncService.cs                   # File transfer orchestration (node order, .synch, verify)
│   ├── NetworkClient.cs                 # TCP client — connects to Client app
│   ├── BackupService.cs                 # Daily SQLite backup + 7-day retention
│   └── SessionManager.cs               # Session checkpoint save/load/resume
└── Data/
    ├── MasterDatabase.cs                # SQLite connection + migrations
    └── Repositories/
        ├── ProfileRepository.cs
        ├── ScanRepository.cs
        ├── ChangeEventRepository.cs
        ├── SessionRepository.cs
        └── IgnoreListRepository.cs

Client/                                  # WinForms Client application (tray / debug UI)
├── Program.cs                           # Startup: Debug build = show form; Release = tray only
├── Forms/
│   ├── DebugForm.cs                     # Full debug UI (visible in Debug build only)
│   ├── DebugForm.Designer.cs            # [Designer-generated — do not edit manually]
│   ├── DebugForm.resx
│   └── TrayApplicationContext.cs        # NotifyIcon, context menu, tray management (no form, no Designer file needed)
├── Services/
│   ├── ScanService.cs                   # Local folder scan (MD5 + size)
│   ├── NetworkServer.cs                 # TCP server — listens for Master connections
│   ├── FileServer.cs                    # Sends/receives files on Master direction
│   └── BackupService.cs                 # Daily SQLite backup + 7-day retention
└── Data/
    ├── ClientDatabase.cs                # SQLite connection + migrations
    └── Repositories/
        ├── ScanRepository.cs
        └── ChangeEventRepository.cs

Core/                                    # Shared library (no UI dependencies)
├── Models/
│   ├── ScanFile.cs                      # RelativePath, FileName, MD5Hash, FileSize
│   ├── ChangeEvent.cs                   # ChangeType enum, file paths, session ref
│   ├── SyncSession.cs                   # Session state, node list, status enum
│   ├── SyncNode.cs                      # Node path, direction, files, status
│   └── SyncProfile.cs                   # IP, local folder, remote folder
├── Protocol/
│   ├── MessageType.cs                   # Enum of all TCP message types
│   ├── MessageFrame.cs                  # Length-prefixed binary frame read/write
│   └── Messages/                        # Typed message classes per message type
├── Utilities/
│   ├── Md5Helper.cs                     # Streaming MD5 computation
│   ├── IgnoreMatcher.cs                 # Glob/exact pattern matching for ignore list
│   └── FileSizeComparer.cs              # Ascending file size sort for node transfer order
└── Constants.cs                         # Fixed TCP port, default ignore patterns, .synch extension

Tests/
├── Unit/
│   ├── ScanServiceTests.cs
│   ├── CompareServiceTests.cs
│   ├── IgnoreMatcherTests.cs
│   ├── Md5HelperTests.cs
│   └── SyncNodeOrderTests.cs
└── Integration/
    ├── TcpProtocolTests.cs
    └── SessionResumeTests.cs
```

**Structure Decision**: Multi-project solution with `Core` shared library to avoid duplicating models, protocol definitions, MD5 utilities, and ignore list logic between Master and Client. Master and Client are separate WinForms apps in the same solution, sharing a fixed TCP port constant and all message types via `Core`. Tests cover unit logic and integration of the TCP protocol and session resume behaviour.

## Development Workflow & Git Strategy

### GitHub Setup (one-time)

```bash
# Create a new GitHub repository (empty, no README) then:
git remote add origin https://github.com/<your-username>/WinDriveSynch.git
git push -u origin master
```

---

### Commit Milestones

| Milestone | When to commit | Commit message convention |
|-----------|---------------|--------------------------|
| **Baseline** | After `tasks.md` is generated — before any code is written | `docs: baseline spec, plan, and tasks` |
| **Scaffold** | After solution structure + empty projects are created (compiles, no business logic) | `scaffold: solution structure, empty projects, shared constants` |
| **Per feature** | After each feature task is complete and manually verified on both test PCs | `feat: <feature name>` (e.g., `feat: TCP connect/disconnect`) |
| **Bug fix** | Any fix found during test PC verification | `fix: <description>` |

**Rule**: Only commit code that compiles. Never commit a half-finished feature — complete the full feature task first, verify on both test PCs, then commit.

---

### Deploying to Test PCs

**Master test PC** — likely the developer's own machine. Pull and run directly from the repo.

**Client test PC** — separate PC on the same LAN. Two options:

#### Option A — Git on Client PC (recommended during development)

1. Install [Git for Windows](https://git-scm.com/) and [.NET 8 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) on the Client PC.
2. Clone the repo once:
   ```bash
   git clone https://github.com/<your-username>/WinDriveSynch.git
   ```
3. After each feature commit, on the Client PC:
   ```bash
   git pull
   dotnet build Client
   # Run Client\bin\Debug\net8.0-windows\Client.exe
   ```

#### Option B — Robocopy publish (no Git on Client PC)

After each feature is complete, publish and push from the dev machine:

```powershell
# Build Release Client output
dotnet publish Client -c Release -r win-x64 --self-contained false -o .\publish\client

# Push to Client PC over the network (adjust \\ClientPC\Share as needed)
robocopy .\publish\client \\ClientPC\Share\WinDriveSynch /MIR /Z
```

Run `Client.exe` on the Client PC from the shared folder (or copy locally first).

#### Option C — Use WinDriveSynch itself (once file transfer works)

Once the file transfer feature is implemented, you can use the Master to push the compiled Client output to the Client PC's sync folder — and restart `Client.exe` manually. This is the "eat your own dog food" workflow.

---

### Branch Strategy

```
main          ← stable, tested on both PCs
  └── 001-folder-sync  ← active feature development (current branch)
```

When a milestone is stable on both test PCs, merge `001-folder-sync` into `main`:

```bash
git checkout main
git merge 001-folder-sync
git push
```

---

## Complexity Tracking

> No constitution violations — table omitted.
