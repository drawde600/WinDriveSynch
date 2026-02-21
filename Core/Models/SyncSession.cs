namespace Core.Models;

public class SyncSession
{
    public int Id { get; set; }
    public int ProfileId { get; set; }
    public string Status { get; set; } = string.Empty;  // "InProgress", "Paused", "Completed", "Interrupted"
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? MasterScanId { get; set; }
    public int? ClientScanId { get; set; }
    public int TotalNodes { get; set; }
    public int CompletedNodes { get; set; }
}
