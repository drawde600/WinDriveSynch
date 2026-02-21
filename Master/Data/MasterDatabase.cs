using Microsoft.Data.Sqlite;

namespace Master.Data;

public class MasterDatabase
{
    private readonly string _connectionString;

    public MasterDatabase()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string dir = Path.Combine(appData, "WinDriveSynch");
        Directory.CreateDirectory(dir);
        string dbPath = Path.Combine(dir, "master.db");
        _connectionString = $"Data Source={dbPath};Cache=Shared";
    }

    public SqliteConnection CreateConnection() => new(_connectionString);

    public void Initialize()
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = GetSchema();
        cmd.ExecuteNonQuery();
        SeedDefaultIgnorePatterns(conn);
    }

    private static string GetSchema() => """
        PRAGMA journal_mode=WAL;

        CREATE TABLE IF NOT EXISTS SyncProfile (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            Name        TEXT    NOT NULL,
            RemoteIp    TEXT    NOT NULL,
            LocalFolder TEXT    NOT NULL,
            RemoteFolder TEXT   NOT NULL,
            CreatedAt   TEXT    NOT NULL,
            LastUsedAt  TEXT
        );

        CREATE TABLE IF NOT EXISTS ScanRecord (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            ProfileId   INTEGER,
            Side        TEXT    NOT NULL,
            FolderPath  TEXT    NOT NULL,
            ScannedAt   TEXT    NOT NULL,
            FileCount   INTEGER NOT NULL DEFAULT 0,
            TotalBytes  INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS ScanFile (
            Id             INTEGER PRIMARY KEY AUTOINCREMENT,
            ScanRecordId   INTEGER NOT NULL,
            RelativePath   TEXT    NOT NULL,
            FileName       TEXT    NOT NULL,
            Md5Hash        TEXT    NOT NULL,
            FileSize       INTEGER NOT NULL,
            UNIQUE(ScanRecordId, RelativePath)
        );
        CREATE INDEX IF NOT EXISTS IX_ScanFile_ScanRecord ON ScanFile(ScanRecordId);

        CREATE TABLE IF NOT EXISTS ChangeEvent (
            Id               INTEGER PRIMARY KEY AUTOINCREMENT,
            ProfileId        INTEGER,
            Side             TEXT    NOT NULL,
            ChangeType       TEXT    NOT NULL,
            FilePath         TEXT    NOT NULL,
            OldPath          TEXT,
            Md5Hash          TEXT,
            FileSize         INTEGER,
            DetectedAt       TEXT    NOT NULL,
            DetectedByScanId INTEGER NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_ChangeEvent_Profile ON ChangeEvent(ProfileId, Side, FilePath);

        CREATE TABLE IF NOT EXISTS SyncSession (
            Id             INTEGER PRIMARY KEY AUTOINCREMENT,
            ProfileId      INTEGER NOT NULL,
            Status         TEXT    NOT NULL,
            StartedAt      TEXT    NOT NULL,
            CompletedAt    TEXT,
            MasterScanId   INTEGER,
            ClientScanId   INTEGER,
            TotalNodes     INTEGER NOT NULL DEFAULT 0,
            CompletedNodes INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS SyncNode (
            Id             INTEGER PRIMARY KEY AUTOINCREMENT,
            SessionId      INTEGER NOT NULL,
            NodePath       TEXT    NOT NULL,
            Direction      TEXT    NOT NULL,
            Status         TEXT    NOT NULL,
            FileCount      INTEGER NOT NULL DEFAULT 0,
            CompletedFiles INTEGER NOT NULL DEFAULT 0,
            StartedAt      TEXT,
            CompletedAt    TEXT
        );

        CREATE TABLE IF NOT EXISTS SyncFileRecord (
            Id                 INTEGER PRIMARY KEY AUTOINCREMENT,
            NodeId             INTEGER NOT NULL,
            RelativePath       TEXT    NOT NULL,
            FileSize           INTEGER NOT NULL,
            SortOrder          INTEGER NOT NULL,
            Status             TEXT    NOT NULL DEFAULT 'Pending',
            ErrorDetail        TEXT,
            TransferredAt      TEXT,
            VerificationPassed INTEGER
        );
        CREATE INDEX IF NOT EXISTS IX_SyncFileRecord_Node ON SyncFileRecord(NodeId, SortOrder);

        CREATE TABLE IF NOT EXISTS IgnorePattern (
            Id        INTEGER PRIMARY KEY AUTOINCREMENT,
            Pattern   TEXT    NOT NULL UNIQUE,
            IsDefault INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS DatabaseBackup (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            BackupPath  TEXT    NOT NULL,
            CreatedAt   TEXT    NOT NULL
        );
        """;

    private static void SeedDefaultIgnorePatterns(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        foreach (string pattern in Core.Constants.DefaultIgnorePatterns)
        {
            cmd.CommandText = "INSERT OR IGNORE INTO IgnorePattern (Pattern, IsDefault) VALUES (@p, 1)";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@p", pattern);
            cmd.ExecuteNonQuery();
        }
    }
}
