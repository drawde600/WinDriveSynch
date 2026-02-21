# Feature Specification: Network Folder Synchronizer

**Feature Branch**: `001-folder-sync`
**Created**: 2026-02-21
**Status**: Draft
**Input**: User description: "I want to create a windows winform that will synch two folders from two separate PC via ipaddress"

## Clarifications

### Session 2026-02-21

- Q: When is a change event resolved or removed from the accumulated change log? → A: Change events are deleted from the database once both sides have the same file (matching MD5 and file size) after a successful sync. Until both sides match, the change event persists and is shown in the comparison UI. The UI always shows the Master-side and Client-side file state for each change type, and the user decides what to copy each session.
- Q: What happens when a file is modified between the scan phase and the copy phase? → A: The copy proceeds using the scanned values. No special mid-copy detection is required. After the transfer, if both sides match, the change event is cleaned up from the database. If a difference remains (because the source changed after scanning), the next scan will detect it and surface it as a new change event.
- Q: Is the Master-Client network communication encrypted? → A: No encryption. Plain TCP is used, consistent with the trusted local-network model. No TLS or SSL is required.
- Q: Is the Client's listening port fixed or user-configurable? → A: Fixed port, not configurable. The Master always connects to the same predetermined port; no port entry is required from the user.
- Q: Is post-transfer integrity verification always performed or optional? → A: Always performed. After each file transfer, the receiver computes the MD5 and file size of the received file and compares against the scanned values. A mismatch is reported as a transfer error.
- Q: What happens when the same filename exists on both sides? → A: Do not copy in either direction, regardless of whether the content (MD5) matches or differs. If both sides have the same filename, the file is blocked from sync. The user must rename the file externally on one side before it can be included in a future sync. Only files that exist exclusively on one side (Master-only or Client-only) are eligible for copying. Exception: files on the ignore list (thumbnails, OS-generated files, etc.) are skipped silently and exempt from conflict checking.
- Q: How does tree node selection work, and is the same-name conflict rule always applied? → A: Checking a node in the tree selects that node and its entire subtree as a single atomic unit — the whole subtree is treated as one selection. The same-name conflict rule applies to all files except those matching the ignore list. Ignored files (e.g., Thumbs.db, desktop.ini, and similar OS/application-generated files) are silently excluded from sync and from conflict detection entirely.
- Q: In what order are files copied within a node, and what is the session resume granularity? → A: Within each selected node, files are copied in ascending order by file size — smallest first, largest last. Session checkpoints are saved at node level. If the session is interrupted mid-node, resuming restarts that entire node from the beginning (smallest file first); partially transferred files from the interrupted attempt are discarded.
- Q: How are files handled during transfer to prevent partial or corrupt files from being visible? → A: Each file is transferred to the destination under a temporary name: the original filename with `.synch` appended (e.g., `photo.jpg` transfers as `photo.jpg.synch`). After the transfer completes, the receiver computes the MD5 and file size of the `.synch` file. If verification passes, the `.synch` file is renamed to the final filename. If verification fails, the `.synch` file is deleted and the transfer is recorded as an error. The final filename is never written until integrity is confirmed.

## Overview

The application is a two-component folder synchronization tool for Windows. It consists of a **Master** (full UI) and a **Client** (system tray agent). The user works entirely through the Master. Sync is not one-click automation — it follows a deliberate, phase-based workflow: scan both folders, review differences side by side, select what to sync, then apply. Sessions are fully persistent and can be paused, resumed, and recovered after a reboot of either PC.

A key capability is the **scan history system**. Every scan is stored permanently for each side. When a new scan runs, it is compared against the full history of previous scans to detect not just what is currently different, but *how* it got that way — whether a file was added, deleted, renamed (same MD5, different path), or edited (same path, different MD5). These change events accumulate across sessions: if a file was deleted two sessions ago, that deletion remains in the change record and is surfaced in the comparison view so the user understands the full picture before deciding what to sync.

### Application Components

- **Master**: The primary Windows application with a full user interface. The user configures connections, reviews scan results and change history, selects files to sync, and controls all sync operations from here.
- **Client**: A minimal companion app installed on the remote PC. It runs silently in the Windows system notification tray, handles scan requests from the Master, and transfers files on demand. No interaction is required from the person at the remote PC during sync.

### Sync Workflow Phases

1. **Connect** — Master connects to the Client on the remote PC via IP address.
2. **Select Folders** — User selects the local folder (on Master) and the remote folder (on Client).
3. **Scan** — Both sides independently scan their folder, capturing full path, MD5 hash, and file size for every file. Each scan result is saved permanently to the scan history on its respective side.
4. **Change Analysis** — Each side compares the new scan against its full scan history to produce a change log: new files, deleted files, renamed files (same MD5, different path), and edited files (same path, different MD5). Change events accumulate — a file deleted two sessions ago is still recorded.
5. **Exchange** — The Client sends its current scan manifest and accumulated change log to the Master.
6. **Compare & Review** — The Master displays a side-by-side tree view showing current differences enriched with historical context (e.g., "deleted on Client 2 sessions ago", "renamed from X to Y last session").
7. **Select** — The user selects which files to sync and in which direction (Master → Client or Client → Master).
8. **Apply** — The user starts the copy. Files are transferred per the user's selection. The user can pause and resume at any time.
9. **Complete / Save Session** — The session result is saved. If interrupted at any phase, the session can be resumed — even after a reboot of either PC.

---

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Scan and Detect All Changes Across Sessions (Priority: P1)

The Master user triggers a scan on both sides. Each side scans its folder and compares the result against its stored scan history to detect: new files, deleted files, renamed files (same MD5 hash, different path), and edited files (same file path, different MD5 hash). These changes accumulate across sessions — if a file was deleted two sessions ago, that event is still reflected in the current change report. The Client sends its scan manifest and change log to the Master.

**Why this priority**: Accurate, history-aware change detection is the foundation of all decision-making. Without it, the user cannot understand why two sides differ — they only see the current state, missing critical context like intentional deletions or renames.

**Independent Test**: Set up a folder pair with a known history: add files in session 1, delete some in session 2, rename others in session 3. Run session 4 and verify the comparison view correctly attributes each change to the right session and type.

**Acceptance Scenarios**:

1. **Given** both sides are connected and folders selected, **When** the user triggers a scan, **Then** both sides scan concurrently and each saves the scan result to its persistent scan history.
2. **Given** a new scan is saved, **When** the system analyses the history, **Then** it correctly identifies each file change as one of: new, deleted, renamed, or edited, and records it as a change event with the session it was first detected.
3. **Given** a file was deleted two sessions ago, **When** the current comparison is generated, **Then** the deletion is still present in the change log and visible in the comparison view with the session it was detected.
4. **Given** a file appears under a new path with the same MD5 as a missing file, **When** the system analyses the scan, **Then** it classifies the change as a rename (not a deletion + addition) and records the old and new path.
5. **Given** scanning completes on both sides, **When** the Client sends its manifest and change log to the Master, **Then** the Master has a complete picture of all current and historical changes on both sides.

---

### User Story 2 - Review Differences with Historical Context (Priority: P1)

The Master displays the comparison as a side-by-side tree view. Each entry shows not just whether a file differs now, but why — indicating the detected change type (new, deleted, renamed, edited) and the session in which the change was first observed. Files identical on both sides with no change history are hidden by default.

**Why this priority**: Raw file differences are ambiguous — a file missing on one side could mean it was intentionally deleted or was never synced. Historical context turns ambiguity into a clear, actionable picture.

**Independent Test**: Prepare a folder with a mix of change types across sessions. Verify the tree view labels each entry with its correct change type and the session it was detected in.

**Acceptance Scenarios**:

1. **Given** the comparison is generated, **When** the tree view is displayed, **Then** files are grouped and labelled by change type: New, Deleted, Renamed, Conflict, and Unchanged (hidden by default). Conflict entries display a "Rename required" indicator and cannot be selected for copy.
2. **Given** a deleted file is present in the change log, **When** the user views that entry in the tree, **Then** it shows the file name, the side it was deleted from, and which session the deletion was detected.
3. **Given** a renamed file is in the change log, **When** the user views that entry, **Then** it shows both the old path and the new path, and the session the rename was detected.
4. **Given** a file with the same name exists on both sides (Conflict), **When** the user views that entry, **Then** both sides' file sizes, MD5 hashes, and last-modified dates are shown, along with a "Rename required" notice indicating the file cannot be copied until renamed externally on one side.
5. **Given** unchanged files exist, **When** the user opts to show all files, **Then** unchanged files are displayed alongside changed ones, clearly distinguished.

---

### User Story 3 - Select Files and Apply Sync (Priority: P1)

After reviewing the differences, the user selects which files to copy and in which direction. The user applies the sync. The Master transfers selected files with real-time progress. The user can pause and resume at any time.

**Why this priority**: Selective, direction-aware sync with full user control is the core value proposition. The historical context informs the user's selections.

**Independent Test**: Set up a known diff with multiple change types, select a subset with mixed directions, apply sync, then verify exactly those files transferred in the correct direction and nothing else changed.

**Acceptance Scenarios**:

1. **Given** the diff tree is displayed, **When** the user selects individual files or entire folders, **Then** the selected items are highlighted and the intended copy direction is shown per item.
2. **Given** files are selected, **When** the user clicks Apply Sync, **Then** the Master copies files in the order and direction specified, showing the current file name and overall progress.
3. **Given** a sync is in progress, **When** the user clicks Pause, **Then** the transfer stops cleanly after the current file completes and the session state is saved to disk.
4. **Given** a paused session, **When** the user clicks Resume, **Then** copying continues from the next pending file — no file already transferred is re-sent.
5. **Given** a sync completes, **When** the user views the results, **Then** a summary shows files copied, skipped, and failed, with error details for any failures.

---

### User Story 4 - Client Runs Silently in Background (Priority: P1)

On the remote PC, the Client is installed and launched. It minimizes to the Windows system notification tray with no window. It accepts connections from the Master and participates in scans and file transfers without requiring any action from the person at the remote PC.

**Why this priority**: The Client must be running for any sync activity to occur. Its tray-only presence is what makes the remote PC experience non-intrusive.

**Independent Test**: Launch the Client, confirm it appears only as a tray icon, connect from the Master, and complete a full scan and sync cycle without touching the remote PC again.

**Acceptance Scenarios**:

1. **Given** the Client is launched, **When** it starts, **Then** it appears only in the system notification tray — no main window is shown.
2. **Given** the Client is in the tray, **When** the Master connects, **Then** the Client accepts the connection and indicates it is connected via tray icon or tooltip.
3. **Given** a scan or sync is in progress, **When** the Client is actively processing, **Then** the tray icon or a tray notification reflects the active state.
4. **Given** the user right-clicks the tray icon, **When** the context menu appears, **Then** options include: View Status, Configure Folder, and Exit.

---

### User Story 5 - Resume an Interrupted Session (Priority: P2)

If a sync session is interrupted at any phase — by a network drop, the user closing the Master, or either PC rebooting — the user can reopen the Master, reconnect, and resume from where the session left off. Already-transferred files are not re-transferred.

**Why this priority**: Large folder syncs can take a long time. Without resume, any interruption forces a full restart, making the tool impractical for large datasets.

**Independent Test**: Start a sync, forcibly close the Master mid-transfer, relaunch, reconnect, and resume. Verify only remaining files are transferred.

**Acceptance Scenarios**:

1. **Given** a sync session is in progress, **When** the Master is closed or the network is interrupted, **Then** session state (completed and pending files) is saved to disk immediately.
2. **Given** a saved incomplete session exists, **When** the user relaunches the Master and reconnects to the same Client, **Then** the Master detects the incomplete session and offers to resume it.
3. **Given** the user chooses to resume, **When** the sync restarts, **Then** fully completed nodes are skipped; the last incomplete node is restarted from the beginning in size order (smallest first), with any leftover `.synch` files from the previous attempt cleaned up first.
4. **Given** either PC rebooted since the interruption, **When** both are back online and reconnected, **Then** the session resumes using the previously saved scan manifests — no re-scan is required.

---

### User Story 6 - Save and Reuse Connection Profiles (Priority: P2)

A Master user who syncs the same folders regularly can save a named profile so that on the next launch they can connect and scan without re-entering settings.

**Why this priority**: Repeated manual entry is friction for daily use; profiles make the tool practical for ongoing workflows.

**Independent Test**: Save a profile, close and reopen the Master, select the profile, and verify all fields are pre-filled correctly.

**Acceptance Scenarios**:

1. **Given** the user has configured connection details, **When** they save the configuration as a named profile, **Then** the profile persists across application restarts.
2. **Given** saved profiles exist, **When** the user opens the Master, **Then** available profiles are listed and selecting one populates all connection fields.

---

### Edge Cases

- What happens when the Client is not running when the Master attempts to connect?
- What happens when the network drops during an active scan on either side?
- What happens when the network drops during file transfer mid-session?
- What happens when a file is locked or in use on either PC during scan or transfer?
- What happens when the destination folder has insufficient disk space during sync?
- If a file is modified between scan and copy: the copy proceeds using the scanned values. After the transfer, both sides are compared (MD5 + size); if they match, the change event is deleted. If they still differ, the next scan will detect and surface the remaining difference as a new change event.
- What happens when folder paths contain special characters or exceed system path length limits?
- What happens when the Client is closed while a sync is in progress?
- What happens when the MD5 scan of a very large folder takes a long time — can the user cancel mid-scan?
- What happens when a resumed session's saved manifests are stale (files changed since last scan)?
- What happens when two different files happen to share both the same MD5 hash and the same file size (collision on both attributes), causing a deletion + addition to be misclassified as a rename?
- What happens when the scan history database on either side becomes corrupted or unavailable?
- If a `.synch` temp file already exists at the destination when a transfer begins (from a previously failed attempt): the system MUST overwrite it and proceed with the fresh transfer.
- If renaming a verified `.synch` file to its final name fails (e.g., destination file was created externally between verification and rename): the transfer is recorded as a conflict error and the `.synch` file is deleted.
- If a node is restarted on resume, any `.synch` files left from the previous interrupted attempt MUST be deleted before the node begins again.
- If a file is marked Conflict (same filename on both sides) and the user attempts to select it for copy: the system must reject the selection and display a "Rename required" message.
- If a file appears as New (one side only) but by the time copying begins the other side has created a file with the same name: the pre-copy destination check catches it, skips the file, and records a conflict error.
- What happens when a file is renamed multiple times across sessions — is each rename step recorded individually?

## Requirements *(mandatory)*

### Functional Requirements

**Master Application**

- **FR-001**: The Master MUST allow the user to enter the remote PC's IP address and connect to the Client.
- **FR-002**: The Master MUST verify the Client is reachable before proceeding and display a clear error if it is not.
- **FR-003**: The Master MUST allow the user to select a local folder via a folder browser dialog.
- **FR-004**: The Master MUST allow the user to specify or browse the remote folder path as provided by the connected Client.
- **FR-005**: The Master MUST scan the local folder recursively, collecting for each file: full relative path, MD5 hash, and file size.
- **FR-006**: The Master MUST save each local scan result as a permanent, timestamped entry in the local scan history.
- **FR-007**: The Master MUST compare the latest local scan against the full local scan history to produce a local change log, classifying each change as one of:
  - **New**: File present in current scan, absent from all prior scans.
  - **Deleted**: File present in a prior scan, absent from current scan.
  - **Renamed**: File absent from current scan by its previous path but present under a new path with the same MD5 hash **and** the same file size. Both attributes must match to classify a change as a rename.
  - **Conflict**: File present at the same path on both Master and Client, whether the content (MD5) matches or differs. Conflict files are displayed in the comparison view but are NOT eligible for copying in either direction. The user must rename the file externally on one side before it can be synced.
- **FR-008**: The Master MUST accumulate change events across sessions. A change event MUST be deleted from the database once both sides have the same file (matching MD5 hash and file size) after a successful file transfer. Until that condition is met, the change event persists across sessions. Each session the UI shows the full set of unresolved change events, displaying both the Master-side and Client-side file state per entry, so the user can decide what to copy and in which direction.
- **FR-009**: The Master MUST request the Client to scan its folder (same attributes: relative path, MD5 hash, file size), receive the resulting manifest, and receive the Client's accumulated change log.
- **FR-010**: The Master MUST display the comparison of both sides as a side-by-side tree view, with each file entry labelled with its change type and the session number in which the change was first detected. Change types are:
  - **New** (exists on one side only) — eligible for copy.
  - **Deleted** (existed previously, now absent on one side) — eligible for copy from the side that still has it.
  - **Renamed** (same MD5 and file size, different path) — eligible for copy of the new path if not already present on the destination.
  - **Conflict** (same filename present on both sides, whether content matches or differs) — NOT eligible for copy; displayed with a clear "Rename required" indicator. The user must rename the file externally on one side before it can be synced.
- **FR-011**: The Master MUST hide files that are identical on both sides with no change history by default, with an option to show them.
- **FR-012**: The Master MUST allow the user to expand and collapse folders in the tree view.
- **FR-013**: The Master MUST display per-file metadata in the tree view: file name, size, and last-modified date for whichever side(s) the file exists on, plus the old and new path for renamed files.
- **FR-014**: The Master MUST allow the user to select or deselect nodes in the tree for inclusion in the sync. Selecting a folder node MUST select that folder and its entire subtree as a single atomic unit — the whole subtree is included or excluded together. Files marked as Conflict (same filename on both sides, not on the ignore list) MUST be non-selectable and displayed with a "Rename required" label. Files on the ignore list MUST NOT appear as selectable nodes.
- **FR-015**: The Master MUST allow the user to specify the copy direction per selection (Master → Client or Client → Master).
- **FR-016**: The Master MUST begin file transfer when the user applies the sync, processing selected nodes in order. The following rules govern each node and each file within it:
  1. **Copy order**: Within each selected node, files MUST be transferred in ascending order of file size — smallest file first, largest last.
  2. **Temp file naming**: Each file MUST be written to the destination under a temporary name formed by appending `.synch` to the original filename (e.g., `report.docx` → `report.docx.synch`). The final filename is never written until integrity is confirmed.
  3. **Post-transfer verification**: After the `.synch` file is fully received, the receiving side MUST compute its MD5 hash and file size and compare against the scanned values. If verification passes, the `.synch` file MUST be renamed to the final filename. If verification fails, the `.synch` file MUST be deleted and the transfer recorded as an error; processing continues with the next file.
  4. **Ignore check**: If a file matches the ignore list, skip silently — do not copy, do not record as error.
  5. **Conflict pre-check**: Before transferring any file, confirm the destination does not already contain the final filename at that path. If it does, skip and record a conflict error; processing continues with the next file.
  6. **Subtree atomicity**: All eligible files within a selected node's subtree are processed together as part of that node.
- **FR-017**: The Master MUST display real-time progress during transfer: overall percentage, current file name, and bytes transferred.
- **FR-018**: The Master MUST allow the user to pause a sync in progress; the transfer MUST stop cleanly after the current file completes (after its `.synch` file is either renamed or deleted).
- **FR-019**: The Master MUST save session state to disk at node-level checkpoints. If a session is interrupted mid-node, resuming MUST restart that entire node from the beginning — in size order, smallest first — discarding any partially transferred `.synch` files from the interrupted attempt.
- **FR-020**: The Master MUST detect incomplete sessions on launch and offer the user the option to resume them.
- **FR-021**: The Master MUST handle individual file errors gracefully — a single file failure must not abort the entire session.
- **FR-022**: The Master MUST display a results summary on session completion: total files copied, skipped, and failed, with error details for failures.
- **FR-024**: The Master MUST maintain an ignore list of file name patterns (exact names and wildcards) that are excluded from scanning, comparison, conflict detection, and copying. The ignore list MUST be pre-populated with common OS and application-generated files (including but not limited to: Thumbs.db, desktop.ini, *.tmp, .DS_Store). The user MUST be able to view, add to, and remove entries from the ignore list via the Master UI.
- **FR-025**: The Master MUST apply the ignore list during scanning — files matching any ignore pattern MUST NOT be included in the scan manifest or change log, and MUST NOT appear in the comparison tree view.
- **FR-026**: The Master MUST save connection settings (IP address, local folder, remote folder) as named profiles.
- **FR-027**: The Master MUST load and display saved profiles on application launch.
- **FR-028**: The Master MUST record a persistent log for each completed or partial session, including timestamps and per-file operation results.

**Client Application**

- **FR-029**: The Client MUST launch directly into the Windows system notification tray with no visible window.
- **FR-030**: The Client MUST accept incoming connections from the Master on a fixed, predetermined network port. The port is not configurable by the user.
- **FR-031**: The Client MUST scan its local folder (full relative path, MD5 hash, file size) on request from the Master, applying the same ignore list as the Master, and send the resulting manifest back.
- **FR-032**: The Client MUST save each scan result as a permanent, timestamped entry in its local scan history.
- **FR-033**: The Client MUST compare the latest scan against its full scan history to produce an accumulated change log (same change types: new, deleted, renamed, conflict) and send it to the Master along with the scan manifest. Rename detection on the Client uses the same dual-attribute match: identical MD5 hash AND identical file size. Files present at the same path on both sides are classified as Conflict and cannot be copied.
- **FR-034**: The Client MUST send and receive files as directed by the Master during the sync phase.
- **FR-035**: The Client MUST save its scan manifest and change log to disk so they can be sent again if the session is resumed after a reboot, without requiring a re-scan.
- **FR-036**: The Client MUST allow the user to configure which local folder it exposes, via the tray icon right-click menu.
- **FR-037**: The Client MUST indicate active scan or transfer state via the tray icon or a tray notification.
- **FR-038**: The Client MUST allow the user to exit via the tray icon right-click menu.
- **FR-039**: The Client MUST return to a ready state cleanly if the Master disconnects or the session is interrupted, without requiring a restart.

### Key Entities

- **Sync Profile**: A named configuration stored on the Master, pairing a local folder with a remote IP address and remote folder path.
- **Scan Record**: A single scan snapshot — timestamp, side (Master or Client), and the complete list of files with their relative paths, MD5 hashes, and file sizes. Stored permanently on the side that performed the scan.
- **Scan History**: The chronological collection of all Scan Records for a given folder on one side. Used as the basis for change analysis across sessions.
- **Change Event**: A detected change between the current scan and prior scan history — change type (new, deleted, renamed, conflict), the file(s) involved, old path if renamed, and the session in which it was first detected. Rename events are identified by a dual-attribute fingerprint: matching MD5 hash and matching file size. Conflict events represent files present at the same path on both sides (copy blocked; external rename required).
- **Accumulated Change Log**: The running set of unresolved Change Events across all sessions. A change event is removed from the log once both sides have the same file (matching MD5 and file size) after a successful transfer — not before. Until then it persists and is shown every session. The UI presents both the Master-side and Client-side file state per event so the user can decide what to copy.
- **Sync Session**: The full lifecycle of one sync operation — connection, scan, comparison, user selections, file transfers, and result. Persisted to disk so it survives interruptions and reboots.
- **Session File Transfer Record**: Per-file tracking within a session — file path, direction, status (pending, completed, failed, skipped), and error detail if applicable.
- **Sync Log**: A persistent record of all sessions with summary and per-file detail for review after the fact.
- **Ignore List**: A configurable set of file name patterns (exact names and wildcards) stored on the Master. Files matching any pattern are excluded from scanning, change detection, comparison display, and copying on both sides. Pre-populated with common OS/application-generated files (e.g., Thumbs.db, desktop.ini, *.tmp).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user can connect, scan, review differences, select files, and begin copying within 5 minutes on first use (excluding actual transfer time).
- **SC-002**: Scan results accurately reflect 100% of files in the folder — no files are missed or incorrectly included.
- **SC-003**: All transferred files arrive without corruption — 100% of successfully completed transfers are verified byte-identical to their source via mandatory post-transfer MD5 and file size comparison. Any mismatch is reported as an error, not silently accepted.
- **SC-004**: Change detection accuracy is 100% for new, deleted, and edited files. Rename detection correctly identifies renames when files share both the same MD5 hash and the same file size — the dual-attribute fingerprint makes false positives highly unlikely and acceptable as a known edge case.
- **SC-005**: The diff tree view renders and is navigable within 5 seconds of both manifests being available, for folders with up to 10,000 files.
- **SC-006**: Change events from previous sessions (e.g., a deletion from 2 sessions ago) are correctly carried forward and visible in the current comparison view.
- **SC-007**: Sync progress in the Master UI updates at least every 2 seconds during an active transfer.
- **SC-008**: A paused sync resumes and the first new file begins transferring within 3 seconds of the user clicking Resume.
- **SC-009**: A session interrupted by a reboot of either PC can be resumed without re-scanning, provided scan manifests were saved before the interruption.
- **SC-010**: A single file error does not stop the session — at least 95% of selected files complete successfully in the presence of individual file failures.
- **SC-011**: Saved profiles load correctly in the Master on every application restart.

## Assumptions

- Both PCs are on the same local network and can reach each other by IP address; no VPN or firewall configuration is in scope.
- Master-Client communication uses plain TCP on a fixed, predetermined port. The port is not configurable by the user. The application is designed for trusted local-network use only; transmitting sensitive files over untrusted networks is outside the intended use case.
- The user has sufficient operating system permissions to read and write the chosen folders on both PCs.
- MD5 hashes are computed at scan time. If files change after scanning but before copying, the copy proceeds with the scan-time values; the user is not automatically alerted unless the MD5 of the copied file does not match the manifest.
- Rename detection uses a dual-attribute fingerprint: a file is classified as a rename only when both the MD5 hash and the file size match a missing file from a prior scan. This makes false positive renames highly unlikely; the residual risk of a collision on both attributes simultaneously is a known and accepted limitation.
- Change events are deleted from the database when both sides have the same file (matching MD5 and file size) after a successful transfer. Until both sides match, change events persist across sessions. If a file is modified between scan and copy, the copy proceeds using scan-time values; any residual difference is detected on the next scan and surfaced as a new change event.
- Both the Master and Client run on Windows only; cross-platform support is out of scope.
- The Client exposes one folder at a time; exposing multiple folders from a single Client is out of scope.
- Only one Master can be connected to a Client at a time.
- The system surfaces deleted files in the comparison view so the user is aware, but does NOT automatically delete files on either side. Any deletion action is out of scope for this version.
- Files present at the same path on both sides (Conflict) are never copied in either direction, regardless of content. The user must rename one copy externally before the file becomes eligible for sync. This rule is enforced both in the UI (non-selectable) and at copy time (pre-copy destination check). Files on the ignore list are exempt from this rule and are silently skipped.
- The ignore list is defined and managed on the Master and is sent to the Client before each scan so both sides apply the same exclusions consistently.
- Checking a folder node in the tree selects that folder and its entire subtree as an atomic unit — all eligible files within are included or excluded together.
- The Client is launched manually by the user before the Master connects; auto-start with Windows is out of scope for this version.

## Out of Scope

- Cloud storage or internet-based synchronization
- Auto-start of the Client on Windows boot
- Credential management for Windows network shares
- Mobile or macOS clients
- Multiple simultaneous Master connections to the same Client
- Automated file deletion propagation during sync (deletions are detected and surfaced, not applied)
- Manual clearing of scan history or change log entries (cleanup is automatic only when both sides match after a successful transfer)
- Version history or file rollback beyond sync session logs
- Automatic background sync without user initiation
