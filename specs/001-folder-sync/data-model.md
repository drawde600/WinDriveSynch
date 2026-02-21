# Data Model: Network Folder Synchronizer

**Branch**: `001-folder-sync` | **Date**: 2026-02-21

Two separate SQLite databases — `master.db` on the Master PC and `client.db` on the Client PC. Tables marked **[Master only]**, **[Client only]**, or **[Both]**.

---

## master.db — Master Application Database

### SyncProfile [Master only]

Stores named connection configurations.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| Name | TEXT | NOT NULL, UNIQUE | User-assigned profile name |
| RemoteIp | TEXT | NOT NULL | IPv4 address of Client PC |
| LocalFolder | TEXT | NOT NULL | Absolute path on Master |
| RemoteFolder | TEXT | NOT NULL | Absolute path on Client |
| CreatedAt | TEXT | NOT NULL | ISO-8601 UTC datetime |
| LastUsedAt | TEXT | NULL | Updated on each connection |

---

### ScanRecord [Both — mirrored structure]

One record per scan run on one side.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| ProfileId | INTEGER | FK → SyncProfile.Id | Master DB only; NULL in client.db |
| Side | TEXT | NOT NULL | 'Master' or 'Client' |
| FolderPath | TEXT | NOT NULL | Absolute path scanned |
| ScannedAt | TEXT | NOT NULL | ISO-8601 UTC datetime |
| FileCount | INTEGER | NOT NULL | Total files found |
| TotalBytes | INTEGER | NOT NULL | Sum of all file sizes |

---

### ScanFile [Both — mirrored structure]

One record per file in a scan.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| ScanRecordId | INTEGER | FK → ScanRecord.Id, NOT NULL | |
| RelativePath | TEXT | NOT NULL | Relative to scanned folder root |
| FileName | TEXT | NOT NULL | Filename only (no directory) |
| Md5Hash | TEXT | NOT NULL | 32-char lowercase hex |
| FileSize | INTEGER | NOT NULL | Bytes |

**Index**: `(ScanRecordId, RelativePath)` — UNIQUE

---

### ChangeEvent [Both — mirrored structure]

Accumulated change log. Records persist until both sides match (deleted on sync confirmation).

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| ProfileId | INTEGER | FK → SyncProfile.Id | Master DB only; NULL in client.db |
| Side | TEXT | NOT NULL | 'Master' or 'Client' — the side where the change was detected |
| ChangeType | TEXT | NOT NULL | 'New', 'Deleted', 'Renamed', 'Conflict' |
| FilePath | TEXT | NOT NULL | Current relative path of the file |
| OldPath | TEXT | NULL | Previous path (Renamed events only) |
| Md5Hash | TEXT | NULL | Hash at detection time |
| FileSize | INTEGER | NULL | Size at detection time |
| DetectedAt | TEXT | NOT NULL | ISO-8601 UTC — when first detected |
| DetectedByScanId | INTEGER | FK → ScanRecord.Id | Scan that first produced this event |

**Deletion rule**: When a sync transfer completes and both sides are confirmed to have a file with matching `Md5Hash` and `FileSize` at the same `RelativePath`, all ChangeEvent rows for that `RelativePath` on both sides are deleted.

---

### SyncSession [Master only]

One record per sync operation lifecycle.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| ProfileId | INTEGER | FK → SyncProfile.Id, NOT NULL | |
| Status | TEXT | NOT NULL | 'InProgress', 'Paused', 'Completed', 'Interrupted' |
| StartedAt | TEXT | NOT NULL | ISO-8601 UTC |
| CompletedAt | TEXT | NULL | Set when Status = 'Completed' |
| MasterScanId | INTEGER | FK → ScanRecord.Id, NULL | Scan used for this session |
| ClientScanId | INTEGER | FK → ScanRecord.Id, NULL | Client scan received for this session |
| TotalNodes | INTEGER | NOT NULL DEFAULT 0 | |
| CompletedNodes | INTEGER | NOT NULL DEFAULT 0 | |

---

### SyncNode [Master only]

One record per selected tree node in a session. Node is the atomic checkpoint unit.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| SessionId | INTEGER | FK → SyncSession.Id, NOT NULL | |
| NodePath | TEXT | NOT NULL | Relative path of the selected folder or file |
| Direction | TEXT | NOT NULL | 'MasterToClient' or 'ClientToMaster' |
| Status | TEXT | NOT NULL | 'Pending', 'InProgress', 'Completed', 'Failed' |
| FileCount | INTEGER | NOT NULL DEFAULT 0 | Total eligible files in node |
| CompletedFiles | INTEGER | NOT NULL DEFAULT 0 | Successfully transferred |
| StartedAt | TEXT | NULL | |
| CompletedAt | TEXT | NULL | |

**Checkpoint rule**: Status updated to 'InProgress' when node begins, 'Completed' when all files done. On resume: node with Status = 'InProgress' is reset to 'Pending' and restarted fully.

---

### SyncFileRecord [Master only]

Per-file transfer tracking within a node.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| NodeId | INTEGER | FK → SyncNode.Id, NOT NULL | |
| RelativePath | TEXT | NOT NULL | |
| FileSize | INTEGER | NOT NULL | Used for sort order (ascending) |
| SortOrder | INTEGER | NOT NULL | Pre-computed ascending size order within node |
| Status | TEXT | NOT NULL | 'Pending', 'Completed', 'Failed', 'Skipped', 'Conflict' |
| ErrorDetail | TEXT | NULL | Error message if Status is Failed or Conflict |
| TransferredAt | TEXT | NULL | ISO-8601 UTC |
| VerificationPassed | INTEGER | NULL | 1 = verified, 0 = mismatch |

---

### IgnorePattern [Master only]

User-configurable ignore list applied to both sides during scan.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| Pattern | TEXT | NOT NULL, UNIQUE | Exact filename or glob (e.g., `Thumbs.db`, `*.tmp`) |
| IsDefault | INTEGER | NOT NULL DEFAULT 0 | 1 = pre-populated default; 0 = user-added |
| CreatedAt | TEXT | NOT NULL | |

**Default patterns** (seeded on first run):
`Thumbs.db`, `desktop.ini`, `*.tmp`, `*.temp`, `.DS_Store`, `~$*`, `*.lnk`

---

### DatabaseBackup [Master only — also in client.db]

Tracks backup file history for retention management.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, AUTOINCREMENT | |
| BackupPath | TEXT | NOT NULL | Absolute path to backup file |
| CreatedAt | TEXT | NOT NULL | ISO-8601 UTC |
| FileSizeBytes | INTEGER | NOT NULL | |

**Retention rule**: After each backup, query all rows ordered by `CreatedAt` DESC. Delete rows (and their backup files) beyond the 7th most recent.

---

## client.db — Client Application Database

Client database mirrors a subset of master.db with the same schema for:

- **ScanRecord** — same columns, `ProfileId` always NULL
- **ScanFile** — identical
- **ChangeEvent** — same columns, `ProfileId` always NULL; `Side` always 'Client'
- **DatabaseBackup** — identical

Additionally:

### ClientConfig [Client only]

Single-row configuration table.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | INTEGER | PK, DEFAULT 1 | Always row 1 |
| ExposedFolder | TEXT | NULL | Absolute path of folder exposed to Master |
| ListenPort | INTEGER | NOT NULL | Fixed port constant (read-only; always matches Core constant) |
| LastConnectedMasterIp | TEXT | NULL | For display in debug UI |
| LastConnectedAt | TEXT | NULL | |

---

## State Transition Diagrams

### SyncSession.Status

```
[New] → InProgress → Paused ↔ InProgress → Completed
                  ↘ Interrupted → [resume] → InProgress
```

### SyncNode.Status

```
Pending → InProgress → Completed
                    ↘ Failed
[On resume: InProgress → reset to Pending → InProgress]
```

### SyncFileRecord.Status

```
Pending → Completed (transfer + verify passed)
        → Failed (transfer error or verify mismatch)
        → Skipped (ignore list match)
        → Conflict (same filename exists at destination)
```

### ChangeEvent lifecycle

```
[Detected by scan] → persists across sessions
→ [Both sides match after transfer] → DELETE row
```

---

## Indexes

```sql
-- ScanFile: fast lookup by scan + path
CREATE UNIQUE INDEX idx_scanfile_scan_path ON ScanFile(ScanRecordId, RelativePath);

-- ChangeEvent: fast lookup by profile + side + path
CREATE INDEX idx_changeevent_profile_side_path ON ChangeEvent(ProfileId, Side, FilePath);

-- SyncFileRecord: fast ordered retrieval for node transfer
CREATE INDEX idx_syncfilerecord_node_sort ON SyncFileRecord(NodeId, SortOrder);

-- DatabaseBackup: fast retention query
CREATE INDEX idx_backup_created ON DatabaseBackup(CreatedAt DESC);
```
