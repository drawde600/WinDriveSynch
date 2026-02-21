using Client.Data;
using Core.Models;
using Microsoft.Data.Sqlite;

namespace Client.Data.Repositories;

public class ClientFolderRepository(ClientDatabase db)
{
    public List<ClientFolder> GetAll()
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, FolderPath, CreatedAt FROM ClientFolder ORDER BY Name ASC";
        using var reader = cmd.ExecuteReader();
        var list = new List<ClientFolder>();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    public ClientFolder? GetById(int id)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, FolderPath, CreatedAt FROM ClientFolder WHERE Id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public int Add(string name, string folderPath)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO ClientFolder(Name, FolderPath, CreatedAt) VALUES(@n, @fp, @ca); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@n", name);
        cmd.Parameters.AddWithValue("@fp", folderPath);
        cmd.Parameters.AddWithValue("@ca", DateTime.UtcNow.ToString("o"));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Remove(int id)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ClientFolder WHERE Id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    private static ClientFolder Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Name = r.GetString(1),
        FolderPath = r.GetString(2),
        CreatedAt = DateTime.Parse(r.GetString(3))
    };
}
