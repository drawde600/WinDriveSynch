using Core.Models;
using Master.Data;
using Microsoft.Data.Sqlite;

namespace Master.Data.Repositories;

public class ScanRepository(MasterDatabase db)
{
    public int SaveScanRecord(ScanRecord record)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ScanRecord(ProfileId,Side,FolderPath,ScannedAt,FileCount,TotalBytes) VALUES(@pid,@side,@fp,@sa,@fc,@tb); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@pid", record.ProfileId.HasValue ? record.ProfileId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@side", record.Side);
        cmd.Parameters.AddWithValue("@fp", record.FolderPath);
        cmd.Parameters.AddWithValue("@sa", record.ScannedAt.ToString("o"));
        cmd.Parameters.AddWithValue("@fc", record.FileCount);
        cmd.Parameters.AddWithValue("@tb", record.TotalBytes);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void SaveScanFiles(int scanRecordId, List<ScanFile> files)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO ScanFile(ScanRecordId,RelativePath,FileName,Md5Hash,FileSize) VALUES(@rid,@rp,@fn,@md5,@fs)";
        foreach (var f in files)
        {
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@rid", scanRecordId);
            cmd.Parameters.AddWithValue("@rp", f.RelativePath);
            cmd.Parameters.AddWithValue("@fn", f.FileName);
            cmd.Parameters.AddWithValue("@md5", f.Md5Hash);
            cmd.Parameters.AddWithValue("@fs", f.FileSize);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public ScanRecord? GetLatestScanRecord(string side, string folderPath)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,ProfileId,Side,FolderPath,ScannedAt,FileCount,TotalBytes FROM ScanRecord WHERE Side=@side AND FolderPath=@fp ORDER BY ScannedAt DESC LIMIT 1";
        cmd.Parameters.AddWithValue("@side", side);
        cmd.Parameters.AddWithValue("@fp", folderPath);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapRecord(reader) : null;
    }

    public List<ScanFile> GetScanFiles(int scanRecordId)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,ScanRecordId,RelativePath,FileName,Md5Hash,FileSize FROM ScanFile WHERE ScanRecordId=@id";
        cmd.Parameters.AddWithValue("@id", scanRecordId);
        using var reader = cmd.ExecuteReader();
        var list = new List<ScanFile>();
        while (reader.Read())
            list.Add(MapFile(reader));
        return list;
    }

    public List<ScanRecord> GetAllScanRecords(string side, string folderPath)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,ProfileId,Side,FolderPath,ScannedAt,FileCount,TotalBytes FROM ScanRecord WHERE Side=@side AND FolderPath=@fp ORDER BY ScannedAt ASC";
        cmd.Parameters.AddWithValue("@side", side);
        cmd.Parameters.AddWithValue("@fp", folderPath);
        using var reader = cmd.ExecuteReader();
        var list = new List<ScanRecord>();
        while (reader.Read())
            list.Add(MapRecord(reader));
        return list;
    }

    private static ScanRecord MapRecord(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ProfileId = r.IsDBNull(1) ? null : r.GetInt32(1),
        Side = r.GetString(2),
        FolderPath = r.GetString(3),
        ScannedAt = DateTime.Parse(r.GetString(4)),
        FileCount = r.GetInt32(5),
        TotalBytes = r.GetInt64(6)
    };

    private static ScanFile MapFile(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ScanRecordId = r.GetInt32(1),
        RelativePath = r.GetString(2),
        FileName = r.GetString(3),
        Md5Hash = r.GetString(4),
        FileSize = r.GetInt64(5)
    };
}
