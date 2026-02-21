using Core.Models;
using Master.Data;
using Microsoft.Data.Sqlite;

namespace Master.Data.Repositories;

public class ProfileRepository(MasterDatabase db)
{
    public List<SyncProfile> GetAll()
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,Name,RemoteIp,LocalFolder,RemoteFolder,CreatedAt,LastUsedAt FROM SyncProfile ORDER BY LastUsedAt DESC, CreatedAt DESC";
        using var reader = cmd.ExecuteReader();
        var list = new List<SyncProfile>();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    public SyncProfile? GetById(int id)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,Name,RemoteIp,LocalFolder,RemoteFolder,CreatedAt,LastUsedAt FROM SyncProfile WHERE Id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public int Save(SyncProfile profile)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        if (profile.Id == 0)
        {
            cmd.CommandText = "INSERT INTO SyncProfile(Name,RemoteIp,LocalFolder,RemoteFolder,CreatedAt,LastUsedAt) VALUES(@n,@ip,@lf,@rf,@ca,@lu); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@ca", DateTime.UtcNow.ToString("o"));
            cmd.Parameters.AddWithValue("@lu", profile.LastUsedAt.HasValue ? profile.LastUsedAt.Value.ToString("o") : (object)DBNull.Value);
        }
        else
        {
            cmd.CommandText = "UPDATE SyncProfile SET Name=@n,RemoteIp=@ip,LocalFolder=@lf,RemoteFolder=@rf WHERE Id=@id; SELECT @id;";
            cmd.Parameters.AddWithValue("@id", profile.Id);
        }
        cmd.Parameters.AddWithValue("@n", profile.Name);
        cmd.Parameters.AddWithValue("@ip", profile.RemoteIp);
        cmd.Parameters.AddWithValue("@lf", profile.LocalFolder);
        cmd.Parameters.AddWithValue("@rf", profile.RemoteFolder);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Delete(int id)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM SyncProfile WHERE Id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateLastUsed(int id)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE SyncProfile SET LastUsedAt=@d WHERE Id=@id";
        cmd.Parameters.AddWithValue("@d", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    private static SyncProfile Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Name = r.GetString(1),
        RemoteIp = r.GetString(2),
        LocalFolder = r.GetString(3),
        RemoteFolder = r.GetString(4),
        CreatedAt = DateTime.Parse(r.GetString(5)),
        LastUsedAt = r.IsDBNull(6) ? null : DateTime.Parse(r.GetString(6))
    };
}
