namespace Core.Models;

public class IgnorePattern
{
    public int Id { get; set; }
    public string Pattern { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}
