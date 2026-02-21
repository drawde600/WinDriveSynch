using Master.Data;
using Microsoft.Data.Sqlite;

namespace Master.Services;

public class BackupService(MasterDatabase db)
{
    private System.Threading.Timer? _timer;

    private string BackupDir
    {
        get
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WinDriveSynch", "Backups");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public void RunIfDue()
    {
        using var conn = db.CreateConnection();
        conn.Open();

        DateTime? lastBackup = GetLastBackupTime(conn);
        if (lastBackup.HasValue && (DateTime.UtcNow - lastBackup.Value).TotalHours < 24)
            return;

        PerformBackup(conn);
    }

    public void StartDailyTimer()
    {
        _timer = new System.Threading.Timer(_ => RunIfDue(), null,
            TimeSpan.FromHours(24),
            TimeSpan.FromHours(24));
    }

    public void Stop() => _timer?.Dispose();

    private void PerformBackup(SqliteConnection sourceConn)
    {
        string fileName = $"master-backup-{DateTime.UtcNow:yyyyMMdd}.db";
        string backupPath = Path.Combine(BackupDir, fileName);

        using var destConn = new SqliteConnection($"Data Source={backupPath}");
        destConn.Open();
        sourceConn.BackupDatabase(destConn);

        RecordBackup(sourceConn, backupPath);
        PruneOldBackups(sourceConn);
    }

    private static DateTime? GetLastBackupTime(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CreatedAt FROM DatabaseBackup ORDER BY CreatedAt DESC LIMIT 1";
        var result = cmd.ExecuteScalar();
        return result is null or DBNull ? null : DateTime.Parse((string)result);
    }

    private static void RecordBackup(SqliteConnection conn, string backupPath)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO DatabaseBackup(BackupPath,CreatedAt) VALUES(@p,@d)";
        cmd.Parameters.AddWithValue("@p", backupPath);
        cmd.Parameters.AddWithValue("@d", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    private void PruneOldBackups(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,BackupPath FROM DatabaseBackup ORDER BY CreatedAt DESC";
        using var reader = cmd.ExecuteReader();
        var all = new List<(int Id, string Path)>();
        while (reader.Read())
            all.Add((reader.GetInt32(0), reader.GetString(1)));

        for (int i = Core.Constants.BackupRetentionDays; i < all.Count; i++)
        {
            var (id, path) = all[i];
            if (File.Exists(path)) File.Delete(path);

            using var del = conn.CreateCommand();
            del.CommandText = "DELETE FROM DatabaseBackup WHERE Id=@id";
            del.Parameters.AddWithValue("@id", id);
            del.ExecuteNonQuery();
        }
    }
}
