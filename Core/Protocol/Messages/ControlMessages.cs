using System.Text.Json;
using System.Text.Json.Serialization;

namespace Core.Protocol.Messages;

public class IgnoreListMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "IGNORE_LIST";

    [JsonPropertyName("data")]
    public IgnoreListData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static IgnoreListMessage FromJson(string json) => JsonSerializer.Deserialize<IgnoreListMessage>(json)!;
}

public class IgnoreListData
{
    [JsonPropertyName("patterns")]
    public string[] Patterns { get; set; } = [];
}

public class IgnoreListAckMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "IGNORE_LIST_ACK";

    [JsonPropertyName("data")]
    public IgnoreListAckData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static IgnoreListAckMessage FromJson(string json) => JsonSerializer.Deserialize<IgnoreListAckMessage>(json)!;
}

public class IgnoreListAckData
{
    [JsonPropertyName("patternCount")]
    public int PatternCount { get; set; }
}

public class DisconnectMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "DISCONNECT";

    [JsonPropertyName("data")]
    public object Data { get; set; } = new { };

    public string ToJson() => JsonSerializer.Serialize(this);
    public static DisconnectMessage FromJson(string json) => JsonSerializer.Deserialize<DisconnectMessage>(json)!;
}

public class ErrorMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "ERROR";

    [JsonPropertyName("data")]
    public ErrorData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static ErrorMessage FromJson(string json) => JsonSerializer.Deserialize<ErrorMessage>(json)!;
}

public class ErrorData
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

/// <summary>Helper to detect message type before full deserialization.</summary>
public static class MessageEnvelope
{
    private record TypeOnly([property: JsonPropertyName("type")] string Type);

    public static string GetType(string json)
    {
        var envelope = JsonSerializer.Deserialize<TypeOnly>(json);
        return envelope?.Type ?? string.Empty;
    }
}
