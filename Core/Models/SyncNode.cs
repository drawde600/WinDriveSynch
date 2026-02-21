namespace Core.Models;

public class SyncNode
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public string NodePath { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;  // "MasterToClient" or "ClientToMaster"
    public string Status { get; set; } = string.Empty;     // "Pending", "InProgress", "Completed", "Failed"
    public int FileCount { get; set; }
    public int CompletedFiles { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
