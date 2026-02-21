namespace Core.Models;

public class ChangeEvent
{
    public int Id { get; set; }
    public int? ProfileId { get; set; }
    public string Side { get; set; } = string.Empty;           // "Master" or "Client"
    public string ChangeType { get; set; } = string.Empty;     // "New", "Deleted", "Renamed", "Conflict"
    public string FilePath { get; set; } = string.Empty;
    public string? OldPath { get; set; }
    public string? Md5Hash { get; set; }
    public long? FileSize { get; set; }
    public DateTime DetectedAt { get; set; }
    public int DetectedByScanId { get; set; }
}
