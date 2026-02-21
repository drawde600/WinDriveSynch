namespace Core.Models;

public class ScanFile
{
    public int Id { get; set; }
    public int ScanRecordId { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Md5Hash { get; set; } = string.Empty;
    public long FileSize { get; set; }
}
