using Core.Models;
using Master.Data;
using Microsoft.Data.Sqlite;

namespace Master.Data.Repositories;

public class SessionRepository(MasterDatabase db)
{
    public int CreateSession(SyncSession session)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO SyncSession(ProfileId,Status,StartedAt,MasterScanId,ClientScanId,TotalNodes,CompletedNodes) VALUES(@pid,@st,@sa,@msi,@csi,@tn,@cn); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@pid", session.ProfileId);
        cmd.Parameters.AddWithValue("@st", session.Status);
        cmd.Parameters.AddWithValue("@sa", session.StartedAt.ToString("o"));
        cmd.Parameters.AddWithValue("@msi", session.MasterScanId.HasValue ? session.MasterScanId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@csi", session.ClientScanId.HasValue ? session.ClientScanId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@tn", session.TotalNodes);
        cmd.Parameters.AddWithValue("@cn", session.CompletedNodes);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void UpdateSessionStatus(int id, string status)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        bool completing = status == "Completed";
        cmd.CommandText = completing
            ? "UPDATE SyncSession SET Status=@st, CompletedAt=@ca WHERE Id=@id"
            : "UPDATE SyncSession SET Status=@st WHERE Id=@id";
        cmd.Parameters.AddWithValue("@st", status);
        cmd.Parameters.AddWithValue("@id", id);
        if (completing)
            cmd.Parameters.AddWithValue("@ca", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    public int CreateNode(SyncNode node)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO SyncNode(SessionId,NodePath,Direction,Status,FileCount,CompletedFiles) VALUES(@sid,@np,@dir,@st,@fc,@cf); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@sid", node.SessionId);
        cmd.Parameters.AddWithValue("@np", node.NodePath);
        cmd.Parameters.AddWithValue("@dir", node.Direction);
        cmd.Parameters.AddWithValue("@st", node.Status);
        cmd.Parameters.AddWithValue("@fc", node.FileCount);
        cmd.Parameters.AddWithValue("@cf", node.CompletedFiles);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void UpdateNodeStatus(int id, string status)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = status is "Completed" or "Failed"
            ? "UPDATE SyncNode SET Status=@st, CompletedAt=@ca WHERE Id=@id"
            : "UPDATE SyncNode SET Status=@st, StartedAt=@sa WHERE Id=@id";
        cmd.Parameters.AddWithValue("@st", status);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue(status is "Completed" or "Failed" ? "@ca" : "@sa", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    public int CreateFileRecord(SyncFileRecord record)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO SyncFileRecord(NodeId,RelativePath,FileSize,SortOrder,Status) VALUES(@nid,@rp,@fs,@so,@st); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@nid", record.NodeId);
        cmd.Parameters.AddWithValue("@rp", record.RelativePath);
        cmd.Parameters.AddWithValue("@fs", record.FileSize);
        cmd.Parameters.AddWithValue("@so", record.SortOrder);
        cmd.Parameters.AddWithValue("@st", record.Status);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void UpdateFileRecord(int id, string status, string? error, bool? verified)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE SyncFileRecord SET Status=@st, ErrorDetail=@err, VerificationPassed=@vp, TransferredAt=@ta WHERE Id=@id";
        cmd.Parameters.AddWithValue("@st", status);
        cmd.Parameters.AddWithValue("@err", error ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@vp", verified.HasValue ? (verified.Value ? 1 : 0) : DBNull.Value);
        cmd.Parameters.AddWithValue("@ta", status == "Completed" ? DateTime.UtcNow.ToString("o") : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public SyncSession? GetIncompleteSession()
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,ProfileId,Status,StartedAt,CompletedAt,MasterScanId,ClientScanId,TotalNodes,CompletedNodes FROM SyncSession WHERE Status IN ('InProgress','Paused','Interrupted') ORDER BY StartedAt DESC LIMIT 1";
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapSession(reader) : null;
    }

    public List<SyncNode> GetNodesForSession(int sessionId)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,SessionId,NodePath,Direction,Status,FileCount,CompletedFiles,StartedAt,CompletedAt FROM SyncNode WHERE SessionId=@id ORDER BY Id ASC";
        cmd.Parameters.AddWithValue("@id", sessionId);
        using var reader = cmd.ExecuteReader();
        var list = new List<SyncNode>();
        while (reader.Read())
            list.Add(MapNode(reader));
        return list;
    }

    public List<SyncFileRecord> GetFileRecordsForNode(int nodeId)
    {
        using var conn = db.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id,NodeId,RelativePath,FileSize,SortOrder,Status,ErrorDetail,TransferredAt,VerificationPassed FROM SyncFileRecord WHERE NodeId=@id ORDER BY SortOrder ASC";
        cmd.Parameters.AddWithValue("@id", nodeId);
        using var reader = cmd.ExecuteReader();
        var list = new List<SyncFileRecord>();
        while (reader.Read())
            list.Add(MapFileRecord(reader));
        return list;
    }

    private static SyncSession MapSession(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ProfileId = r.GetInt32(1),
        Status = r.GetString(2),
        StartedAt = DateTime.Parse(r.GetString(3)),
        CompletedAt = r.IsDBNull(4) ? null : DateTime.Parse(r.GetString(4)),
        MasterScanId = r.IsDBNull(5) ? null : r.GetInt32(5),
        ClientScanId = r.IsDBNull(6) ? null : r.GetInt32(6),
        TotalNodes = r.GetInt32(7),
        CompletedNodes = r.GetInt32(8)
    };

    private static SyncNode MapNode(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        SessionId = r.GetInt32(1),
        NodePath = r.GetString(2),
        Direction = r.GetString(3),
        Status = r.GetString(4),
        FileCount = r.GetInt32(5),
        CompletedFiles = r.GetInt32(6),
        StartedAt = r.IsDBNull(7) ? null : DateTime.Parse(r.GetString(7)),
        CompletedAt = r.IsDBNull(8) ? null : DateTime.Parse(r.GetString(8))
    };

    private static SyncFileRecord MapFileRecord(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        NodeId = r.GetInt32(1),
        RelativePath = r.GetString(2),
        FileSize = r.GetInt64(3),
        SortOrder = r.GetInt32(4),
        Status = r.GetString(5),
        ErrorDetail = r.IsDBNull(6) ? null : r.GetString(6),
        TransferredAt = r.IsDBNull(7) ? null : DateTime.Parse(r.GetString(7)),
        VerificationPassed = r.IsDBNull(8) ? null : r.GetInt32(8) == 1
    };
}
