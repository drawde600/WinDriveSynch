using System.Text.Json;
using System.Text.Json.Serialization;
using Core.Models;

namespace Core.Protocol.Messages;

public class ConnectMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "CONNECT";

    [JsonPropertyName("data")]
    public ConnectData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static ConnectMessage FromJson(string json) => JsonSerializer.Deserialize<ConnectMessage>(json)!;
}

public class ConnectData
{
    [JsonPropertyName("masterVersion")]
    public string MasterVersion { get; set; } = "1.0.0";

    [JsonPropertyName("sessionId")]
    public int? SessionId { get; set; }
}

public class ConnectAckMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "CONNECT_ACK";

    [JsonPropertyName("data")]
    public ConnectAckData Data { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this);
    public static ConnectAckMessage FromJson(string json) => JsonSerializer.Deserialize<ConnectAckMessage>(json)!;
}

public class ConnectAckData
{
    [JsonPropertyName("clientVersion")]
    public string ClientVersion { get; set; } = "1.0.0";

    /// <summary>All folders the Client has configured — Master presents these for selection.</summary>
    [JsonPropertyName("availableFolders")]
    public List<ClientFolder> AvailableFolders { get; set; } = [];

    [JsonPropertyName("status")]
    public string Status { get; set; } = "Ready";
}
