using System.Text.Json;
using System.Text.Json.Serialization;

namespace Core.Protocol.Messages;

public class FileSendRequestMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "FILE_SEND_REQUEST";

    [JsonPropertyName("data")]
    public FileSendRequestData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static FileSendRequestMessage FromJson(string json) => JsonSerializer.Deserialize<FileSendRequestMessage>(json)!;
}

public class FileSendRequestData
{
    [JsonPropertyName("relativePath")]
    public string RelativePath { get; set; } = string.Empty;

    [JsonPropertyName("fileSize")]
    public long FileSize { get; set; }

    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = string.Empty;
}

public class FileSendReadyMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "FILE_SEND_READY";

    [JsonPropertyName("data")]
    public object Data { get; set; } = new { };

    public string ToJson() => JsonSerializer.Serialize(this);
    public static FileSendReadyMessage FromJson(string json) => JsonSerializer.Deserialize<FileSendReadyMessage>(json)!;
}

public class FileDataHeaderMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "FILE_DATA";

    [JsonPropertyName("relativePath")]
    public string RelativePath { get; set; } = string.Empty;

    [JsonPropertyName("fileSize")]
    public long FileSize { get; set; }

    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = string.Empty;

    public string ToJson() => JsonSerializer.Serialize(this);
    public static FileDataHeaderMessage FromJson(string json) => JsonSerializer.Deserialize<FileDataHeaderMessage>(json)!;
}

public class FileReceiveResultMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "FILE_RECEIVE_RESULT";

    [JsonPropertyName("data")]
    public FileReceiveResultData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static FileReceiveResultMessage FromJson(string json) => JsonSerializer.Deserialize<FileReceiveResultMessage>(json)!;
}

public class FileReceiveResultData
{
    [JsonPropertyName("relativePath")]
    public string RelativePath { get; set; } = string.Empty;

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("verificationPassed")]
    public bool VerificationPassed { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

public class FileFetchRequestMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "FILE_FETCH_REQUEST";

    [JsonPropertyName("data")]
    public FileFetchRequestData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static FileFetchRequestMessage FromJson(string json) => JsonSerializer.Deserialize<FileFetchRequestMessage>(json)!;
}

public class FileFetchRequestData
{
    [JsonPropertyName("relativePath")]
    public string RelativePath { get; set; } = string.Empty;
}
