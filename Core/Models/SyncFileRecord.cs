namespace Core.Models;

public class SyncFileRecord
{
    public int Id { get; set; }
    public int NodeId { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int SortOrder { get; set; }
    public string Status { get; set; } = string.Empty;  // "Pending", "Completed", "Failed", "Skipped", "Conflict"
    public string? ErrorDetail { get; set; }
    public DateTime? TransferredAt { get; set; }
    public bool? VerificationPassed { get; set; }
}
