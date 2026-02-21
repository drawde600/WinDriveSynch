namespace Core.Models;

public class ScanRecord
{
    public int Id { get; set; }
    public int? ProfileId { get; set; }
    public string Side { get; set; } = string.Empty;   // "Master" or "Client"
    public string FolderPath { get; set; } = string.Empty;
    public DateTime ScannedAt { get; set; }
    public int FileCount { get; set; }
    public long TotalBytes { get; set; }
}
