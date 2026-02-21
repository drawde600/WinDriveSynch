using Core.Models;
using Master.Data;
using Microsoft.Data.Sqlite;

namespace Master.Data.Repositories;

public class IgnoreListRepository(MasterDatabase db)
{
    public List<IgnorePattern> GetAll()
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,Pattern,IsDefault FROM IgnorePattern ORDER BY IsDefault DESC, Pattern ASC";
        using var reader = cmd.ExecuteReader();
        var list = new List<IgnorePattern>();
        while (reader.Read())
            list.Add(new IgnorePattern { Id = reader.GetInt32(0), Pattern = reader.GetString(1), IsDefault = reader.GetInt32(2) == 1 });
        return list;
    }

    public void Add(string pattern)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO IgnorePattern(Pattern,IsDefault) VALUES(@p,0)";
        cmd.Parameters.AddWithValue("@p", pattern);
        cmd.ExecuteNonQuery();
    }

    public void Remove(int id)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM IgnorePattern WHERE Id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }
}
