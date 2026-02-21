using Core.Models;
using Master.Data;
using Microsoft.Data.Sqlite;

namespace Master.Data.Repositories;

public class ChangeEventRepository(MasterDatabase db)
{
    public void Save(ChangeEvent evt)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ChangeEvent(ProfileId,Side,ChangeType,FilePath,OldPath,Md5Hash,FileSize,DetectedAt,DetectedByScanId) VALUES(@pid,@side,@ct,@fp,@op,@md5,@fs,@da,@dsid)";
        cmd.Parameters.AddWithValue("@pid", evt.ProfileId.HasValue ? evt.ProfileId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@side", evt.Side);
        cmd.Parameters.AddWithValue("@ct", evt.ChangeType);
        cmd.Parameters.AddWithValue("@fp", evt.FilePath);
        cmd.Parameters.AddWithValue("@op", evt.OldPath ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@md5", evt.Md5Hash ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@fs", evt.FileSize.HasValue ? evt.FileSize.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@da", evt.DetectedAt.ToString("o"));
        cmd.Parameters.AddWithValue("@dsid", evt.DetectedByScanId);
        cmd.ExecuteNonQuery();
    }

    public List<ChangeEvent> GetAll(int profileId)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,ProfileId,Side,ChangeType,FilePath,OldPath,Md5Hash,FileSize,DetectedAt,DetectedByScanId FROM ChangeEvent WHERE ProfileId=@pid ORDER BY DetectedAt ASC";
        cmd.Parameters.AddWithValue("@pid", profileId);
        using var reader = cmd.ExecuteReader();
        var list = new List<ChangeEvent>();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    public void DeleteForPath(string relativePath, int profileId)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ChangeEvent WHERE FilePath=@fp AND ProfileId=@pid";
        cmd.Parameters.AddWithValue("@fp", relativePath);
        cmd.Parameters.AddWithValue("@pid", profileId);
        cmd.ExecuteNonQuery();
    }

    public List<ChangeEvent> GetByType(int profileId, string changeType)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,ProfileId,Side,ChangeType,FilePath,OldPath,Md5Hash,FileSize,DetectedAt,DetectedByScanId FROM ChangeEvent WHERE ProfileId=@pid AND ChangeType=@ct ORDER BY DetectedAt ASC";
        cmd.Parameters.AddWithValue("@pid", profileId);
        cmd.Parameters.AddWithValue("@ct", changeType);
        using var reader = cmd.ExecuteReader();
        var list = new List<ChangeEvent>();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    private static ChangeEvent Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ProfileId = r.IsDBNull(1) ? null : r.GetInt32(1),
        Side = r.GetString(2),
        ChangeType = r.GetString(3),
        FilePath = r.GetString(4),
        OldPath = r.IsDBNull(5) ? null : r.GetString(5),
        Md5Hash = r.IsDBNull(6) ? null : r.GetString(6),
        FileSize = r.IsDBNull(7) ? null : r.GetInt64(7),
        DetectedAt = DateTime.Parse(r.GetString(8)),
        DetectedByScanId = r.GetInt32(9)
    };
}
