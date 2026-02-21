namespace Core.Models;

public class ClientFolder
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;      // Display name e.g. "Work Docs"
    public string FolderPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
