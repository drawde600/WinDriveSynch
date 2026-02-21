namespace Core.Protocol;

public enum MessageType
{
    Connect,
    ConnectAck,
    Disconnect,
    IgnoreList,
    IgnoreListAck,
    ScanRequest,
    ScanProgress,
    ScanResult,
    FileSendRequest,
    FileSendReady,
    FileData,
    FileReceiveResult,
    FileFetchRequest,
    Error
}
