namespace Core.Models;

public class SyncProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RemoteIp { get; set; } = string.Empty;
    public string LocalFolder { get; set; } = string.Empty;
    public string RemoteFolder { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}
