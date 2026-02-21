using System.Text.Json;
using System.Text.Json.Serialization;
using Core.Models;

namespace Core.Protocol.Messages;

public class ScanRequestMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "SCAN_REQUEST";

    [JsonPropertyName("data")]
    public ScanRequestData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static ScanRequestMessage FromJson(string json) => JsonSerializer.Deserialize<ScanRequestMessage>(json)!;
}

public class ScanRequestData
{
    /// <summary>The ClientFolder.Id the Master wants scanned.</summary>
    [JsonPropertyName("folderId")]
    public int FolderId { get; set; }

    /// <summary>Resolved path (echoed back for confirmation / fallback).</summary>
    [JsonPropertyName("folderPath")]
    public string FolderPath { get; set; } = string.Empty;
}

public class ScanProgressMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "SCAN_PROGRESS";

    [JsonPropertyName("data")]
    public ScanProgressData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static ScanProgressMessage FromJson(string json) => JsonSerializer.Deserialize<ScanProgressMessage>(json)!;
}

public class ScanProgressData
{
    [JsonPropertyName("filesScanned")]
    public int FilesScanned { get; set; }

    [JsonPropertyName("currentFile")]
    public string CurrentFile { get; set; } = string.Empty;
}

public class ScanResultMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "SCAN_RESULT";

    [JsonPropertyName("data")]
    public ScanResultData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static ScanResultMessage FromJson(string json) => JsonSerializer.Deserialize<ScanResultMessage>(json)!;
}

public class ScanResultData
{
    [JsonPropertyName("scanId")]
    public int ScanId { get; set; }

    [JsonPropertyName("scannedAt")]
    public DateTime ScannedAt { get; set; }

    [JsonPropertyName("fileCount")]
    public int FileCount { get; set; }

    [JsonPropertyName("totalBytes")]
    public long TotalBytes { get; set; }

    [JsonPropertyName("files")]
    public List<ScanFile> Files { get; set; } = [];

    [JsonPropertyName("changeLog")]
    public List<ChangeEvent> ChangeLog { get; set; } = [];
}
