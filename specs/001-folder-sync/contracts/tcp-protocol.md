# TCP Protocol Contract: Master ↔ Client

**Branch**: `001-folder-sync` | **Date**: 2026-02-21

All communication between the Master and Client applications uses a custom binary TCP protocol over a fixed port defined in `Core/Constants.cs`.

---

## Transport

| Property | Value |
|----------|-------|
| Protocol | TCP |
| Port | `Constants.TcpPort` (e.g., 54321 — fixed, not user-configurable) |
| Encryption | None (trusted LAN only) |
| Initiator | Master (always connects to Client) |
| Listener | Client (accepts one connection at a time) |

---

## Message Framing

Every message uses a 4-byte length-prefix frame:

```
┌─────────────────────────────────────────────────┐
│ [4 bytes] Payload length (Int32, little-endian)  │
│ [N bytes] Payload                                 │
└─────────────────────────────────────────────────┘
```

**Control messages** (no binary body):
```
Payload = UTF-8 JSON string
{
  "type": "<MessageType>",
  "data": { ... }   // message-specific fields
}
```

**File data messages** (have binary body):
```
Payload = [JSON header bytes][binary file bytes]
Header format:
{
  "type": "FILE_DATA",
  "fileName": "<relative path>",
  "fileSize": <int64>,
  "md5": "<scanned md5 hex>"
}
Header is length-prefixed within the payload:
  [4 bytes: header JSON length][header JSON bytes][raw file bytes up to fileSize]
```

---

## Message Types

### Session Management

#### `CONNECT` — Master → Client
Sent immediately after TCP connection is established.

```json
{
  "type": "CONNECT",
  "data": {
    "masterVersion": "1.0.0"
  }
}
```

**Client response**: `CONNECT_ACK`

---

#### `CONNECT_ACK` — Client → Master

```json
{
  "type": "CONNECT_ACK",
  "data": {
    "clientVersion": "1.0.0",
    "exposedFolder": "C:\\Users\\User\\Documents\\SyncFolder",
    "status": "Ready"
  }
}
```

---

#### `DISCONNECT` — Master → Client
Sent before Master closes the connection cleanly.

```json
{
  "type": "DISCONNECT",
  "data": {}
}
```

No response expected. Client closes its end and returns to ready state.

---

### Ignore List Sync

#### `IGNORE_LIST` — Master → Client
Sent before each scan request so Client applies identical exclusions.

```json
{
  "type": "IGNORE_LIST",
  "data": {
    "patterns": ["Thumbs.db", "desktop.ini", "*.tmp", "*.temp", ".DS_Store", "~$*", "*.lnk"]
  }
}
```

**Client response**: `IGNORE_LIST_ACK`

---

#### `IGNORE_LIST_ACK` — Client → Master

```json
{
  "type": "IGNORE_LIST_ACK",
  "data": {
    "patternCount": 7
  }
}
```

---

### Scanning

#### `SCAN_REQUEST` — Master → Client
Instructs Client to scan its exposed folder.

```json
{
  "type": "SCAN_REQUEST",
  "data": {
    "folderPath": "C:\\Users\\User\\Documents\\SyncFolder"
  }
}
```

---

#### `SCAN_PROGRESS` — Client → Master
Sent periodically during scan to report progress.

```json
{
  "type": "SCAN_PROGRESS",
  "data": {
    "filesScanned": 1240,
    "currentFile": "subfolder\\report.docx"
  }
}
```

---

#### `SCAN_RESULT` — Client → Master
Sent when Client scan completes. Contains the full manifest and accumulated change log.

```json
{
  "type": "SCAN_RESULT",
  "data": {
    "scanId": 42,
    "scannedAt": "2026-02-21T10:30:00Z",
    "fileCount": 3847,
    "totalBytes": 2147483648,
    "files": [
      {
        "relativePath": "docs\\report.docx",
        "fileName": "report.docx",
        "md5": "d41d8cd98f00b204e9800998ecf8427e",
        "fileSize": 204800
      }
    ],
    "changeLog": [
      {
        "changeType": "New",
        "filePath": "docs\\newfile.txt",
        "oldPath": null,
        "md5": "abc123...",
        "fileSize": 1024,
        "detectedAt": "2026-02-21T10:30:00Z"
      },
      {
        "changeType": "Renamed",
        "filePath": "docs\\renamed.txt",
        "oldPath": "docs\\original.txt",
        "md5": "def456...",
        "fileSize": 2048,
        "detectedAt": "2026-02-20T08:00:00Z"
      }
    ]
  }
}
```

---

### File Transfer — Master to Client (Push)

#### `FILE_SEND_REQUEST` — Master → Client
Master notifies Client it is about to push a file.

```json
{
  "type": "FILE_SEND_REQUEST",
  "data": {
    "relativePath": "docs\\report.docx",
    "fileSize": 204800,
    "md5": "d41d8cd98f00b204e9800998ecf8427e"
  }
}
```

**Client response**: `FILE_SEND_READY`

---

#### `FILE_SEND_READY` — Client → Master

```json
{
  "type": "FILE_SEND_READY",
  "data": {}
}
```

---

#### `FILE_DATA` — Master → Client
Binary file content. Written by Client as `relativePath + ".synch"`.

```
[4 bytes: header JSON length]
[header JSON: { "type": "FILE_DATA", "relativePath": "...", "fileSize": N, "md5": "..." }]
[raw binary file bytes — exactly fileSize bytes]
```

---

#### `FILE_RECEIVE_RESULT` — Client → Master
Sent after Client writes and verifies the `.synch` file.

```json
{
  "type": "FILE_RECEIVE_RESULT",
  "data": {
    "relativePath": "docs\\report.docx",
    "success": true,
    "verificationPassed": true,
    "error": null
  }
}
```

On failure:
```json
{
  "type": "FILE_RECEIVE_RESULT",
  "data": {
    "relativePath": "docs\\report.docx",
    "success": false,
    "verificationPassed": false,
    "error": "MD5 mismatch: expected d41d8cd9..., got 3b4c5d6e..."
  }
}
```

---

### File Transfer — Client to Master (Pull)

#### `FILE_FETCH_REQUEST` — Master → Client
Master requests Client to send a specific file.

```json
{
  "type": "FILE_FETCH_REQUEST",
  "data": {
    "relativePath": "docs\\clientfile.txt"
  }
}
```

---

#### `FILE_DATA` — Client → Master
Same binary framing as push direction. Written by Master as `relativePath + ".synch"`.

---

#### `FILE_RECEIVE_RESULT` — Master → Client
Same structure as above — confirms receipt and verification.

---

### Error Handling

#### `ERROR` — Either → Either
Sent when an unexpected condition occurs that cannot be expressed in a normal response.

```json
{
  "type": "ERROR",
  "data": {
    "code": "FOLDER_NOT_FOUND",
    "message": "The exposed folder no longer exists: C:\\SyncFolder"
  }
}
```

**Error codes**:
| Code | Meaning |
|------|---------|
| `FOLDER_NOT_FOUND` | Configured folder path does not exist |
| `SCAN_FAILED` | Unrecoverable error during scan |
| `FILE_NOT_FOUND` | Requested file no longer exists |
| `PERMISSION_DENIED` | Cannot read/write file due to OS permissions |
| `DISK_FULL` | Destination has insufficient space |
| `UNEXPECTED` | Catch-all for unclassified errors |

---

## Session Flow Sequence

```
Master                                    Client
  │──── TCP Connect ─────────────────────────│
  │──── CONNECT ──────────────────────────────│
  │←─── CONNECT_ACK ─────────────────────────│
  │                                           │
  │──── IGNORE_LIST ──────────────────────────│
  │←─── IGNORE_LIST_ACK ─────────────────────│
  │                                           │
  │  [Master scans local folder concurrently] │
  │──── SCAN_REQUEST ─────────────────────────│
  │←─── SCAN_PROGRESS (repeated) ────────────│
  │←─── SCAN_RESULT ──────────────────────────│
  │                                           │
  │  [User reviews diff tree, selects nodes]  │
  │                                           │
  │  [For each file in selected nodes,        │
  │   smallest to largest:]                   │
  │                                           │
  │  [Push: Master → Client]                  │
  │──── FILE_SEND_REQUEST ────────────────────│
  │←─── FILE_SEND_READY ──────────────────────│
  │──── FILE_DATA (binary) ───────────────────│
  │←─── FILE_RECEIVE_RESULT ─────────────────│
  │                                           │
  │  [Pull: Client → Master]                  │
  │──── FILE_FETCH_REQUEST ───────────────────│
  │←─── FILE_DATA (binary) ───────────────────│
  │──── FILE_RECEIVE_RESULT ──────────────────│
  │                                           │
  │──── DISCONNECT ───────────────────────────│
  │──── TCP Close ────────────────────────────│
```

---

## Implementation Notes

- **MessageFrame class** (`Core/Protocol/MessageFrame.cs`): static helpers `WriteMessage(NetworkStream, string json)` and `ReadMessage(NetworkStream) → string` using the 4-byte length prefix.
- **FileFrame class** (`Core/Protocol/FileFrame.cs`): handles the nested header + binary payload for `FILE_DATA` messages.
- **All JSON**: Use `System.Text.Json` (built into .NET 8); no Newtonsoft dependency.
- **Timeout**: Set `TcpClient.ReceiveTimeout = 30000` (30s) for control messages; no timeout on file data streams (large files may take minutes).
- **Thread safety**: One connection at a time per Client; no concurrent message handling required.
