using Client.Data;
using Core.Models;

namespace Client.Data.Repositories;

public class ClientConfigRepository(ClientDatabase db)
{
    public ClientConfig Get()
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, ExposedFolder FROM ClientConfig WHERE Id=1";
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
            return new ClientConfig { Id = reader.GetInt32(0), ExposedFolder = reader.GetString(1) };
        return new ClientConfig();
    }

    public void SetExposedFolder(string folder)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE ClientConfig SET ExposedFolder=@f WHERE Id=1";
        cmd.Parameters.AddWithValue("@f", folder);
        cmd.ExecuteNonQuery();
    }
}
