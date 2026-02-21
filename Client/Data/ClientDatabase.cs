using Microsoft.Data.Sqlite;

namespace Client.Data;

public class ClientDatabase
{
    private readonly string _connectionString;

    public ClientDatabase()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string dir = Path.Combine(appData, "WinDriveSynch");
        Directory.CreateDirectory(dir);
        string dbPath = Path.Combine(dir, "client.db");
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
        SeedDefaultConfig(conn);
    }

    private static string GetSchema() => """
        PRAGMA journal_mode=WAL;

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

        CREATE TABLE IF NOT EXISTS ClientConfig (
            Id            INTEGER PRIMARY KEY,
            ExposedFolder TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS DatabaseBackup (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            BackupPath  TEXT    NOT NULL,
            CreatedAt   TEXT    NOT NULL
        );
        """;

    private static void SeedDefaultConfig(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO ClientConfig(Id, ExposedFolder) VALUES(1, '')";
        cmd.ExecuteNonQuery();
    }
}
