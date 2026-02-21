using System.Net;
using System.Net.Sockets;
using Core.Models;
using Core.Protocol;
using Core.Protocol.Messages;

namespace Client.Services;

public class NetworkServer
{
    private TcpListener? _listener;
    private Thread? _listenThread;
    private volatile bool _running;

    // Folders available to scan — loaded from DB by Program.cs, updated via UI
    private List<ClientFolder> _availableFolders = [];

    // Current session ignore patterns (set by Master before each scan)
    private string[] _ignorePatterns = [];
    public string[] IgnorePatterns => _ignorePatterns;

    // Events — raised on background thread; UI must Invoke
    public event Action<string>? Connected;      // arg = master IP
    public event Action? Disconnected;
    public event Action<string>? MessageLogged;  // for DebugForm log

    /// <summary>
    /// Called by the scan service when SCAN_REQUEST arrives.
    /// Args: (folderId, ignorePatterns) → returns (scanId, scanResultJson)
    /// </summary>
    public event Func<int, string[], Task<(int scanId, string scanResultJson)>>? ScanRequested;

    public bool IsConnected { get; private set; }

    /// <summary>Replaces the in-memory folder list (called after DB changes).</summary>
    public void SetAvailableFolders(List<ClientFolder> folders) =>
        _availableFolders = folders;

    public void Start()
    {
        _running = true;
        _listener = new TcpListener(IPAddress.Any, Core.Constants.TcpPort);
        _listener.Start();
        _listenThread = new Thread(ListenLoop) { IsBackground = true, Name = "NetworkServer.Listen" };
        _listenThread.Start();
        Log($"Listening on port {Core.Constants.TcpPort}");
    }

    public void Stop()
    {
        _running = false;
        _listener?.Stop();
    }

    private void ListenLoop()
    {
        while (_running)
        {
            try
            {
                TcpClient client = _listener!.AcceptTcpClient();
                string masterIp = ((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString();
                Log($"Connection from {masterIp}");
                HandleClient(client, masterIp);
            }
            catch (SocketException) when (!_running)
            {
                // Normal shutdown
            }
            catch (Exception ex)
            {
                Log($"Listen error: {ex.Message}");
            }
        }
    }

    private void HandleClient(TcpClient tcpClient, string masterIp)
    {
        using (tcpClient)
        {
            tcpClient.ReceiveTimeout = 30_000;
            NetworkStream stream = tcpClient.GetStream();

            try
            {
                // Expect CONNECT
                string json = MessageFrame.ReadMessage(stream);
                if (MessageEnvelope.GetType(json) != "CONNECT")
                {
                    SendError(stream, "UNEXPECTED", "Expected CONNECT");
                    return;
                }

                // Respond CONNECT_ACK with all available folders
                var ack = new ConnectAckMessage
                {
                    Data = new ConnectAckData
                    {
                        AvailableFolders = new List<ClientFolder>(_availableFolders),
                        Status = "Ready"
                    }
                };
                MessageFrame.WriteMessage(stream, ack.ToJson());

                IsConnected = true;
                Connected?.Invoke(masterIp);
                Log($"Master connected: {masterIp} — sent {_availableFolders.Count} folder(s)");

                // Remove timeout for the session loop
                tcpClient.ReceiveTimeout = 0;

                // Message loop
                while (true)
                {
                    json = MessageFrame.ReadMessage(stream);
                    string type = MessageEnvelope.GetType(json);
                    Log($"← {type}");

                    switch (type)
                    {
                        case "DISCONNECT":
                            Log("Master disconnected gracefully.");
                            return;

                        case "IGNORE_LIST":
                            HandleIgnoreList(stream, json);
                            break;

                        case "SCAN_REQUEST":
                            HandleScanRequest(stream, json);
                            break;

                        case "FILE_SEND_REQUEST":
                            HandleFileSendRequest(stream, json);
                            break;

                        case "FILE_FETCH_REQUEST":
                            HandleFileFetchRequest(stream, json);
                            break;

                        default:
                            Log($"Unknown message: {type}");
                            SendError(stream, "UNEXPECTED", $"Unknown type: {type}");
                            break;
                    }
                }
            }
            catch (EndOfStreamException)
            {
                Log("Master connection closed unexpectedly.");
            }
            catch (IOException ex)
            {
                Log($"Connection error: {ex.Message}");
            }
            finally
            {
                IsConnected = false;
                Disconnected?.Invoke();
                Log("Ready for next connection.");
            }
        }
    }

    private void HandleIgnoreList(NetworkStream stream, string json)
    {
        var msg = IgnoreListMessage.FromJson(json);
        _ignorePatterns = msg.Data.Patterns;
        var ack = new IgnoreListAckMessage { Data = new IgnoreListAckData { PatternCount = _ignorePatterns.Length } };
        MessageFrame.WriteMessage(stream, ack.ToJson());
        Log($"Ignore list: {_ignorePatterns.Length} patterns");
    }

    private void HandleScanRequest(NetworkStream stream, string json)
    {
        var req = ScanRequestMessage.FromJson(json);
        int folderId = req.Data.FolderId;

        var folder = _availableFolders.Find(f => f.Id == folderId);
        if (folder is null)
        {
            SendError(stream, "FOLDER_NOT_FOUND", $"No folder with Id={folderId} configured on Client.");
            return;
        }
        if (!Directory.Exists(folder.FolderPath))
        {
            SendError(stream, "FOLDER_NOT_FOUND", $"Folder no longer exists: {folder.FolderPath}");
            return;
        }

        if (ScanRequested is null)
        {
            SendError(stream, "SCAN_FAILED", "No scan handler registered.");
            return;
        }

        var task = ScanRequested.Invoke(folderId, _ignorePatterns);
        task.Wait();
        var (_, scanResultJson) = task.Result;
        MessageFrame.WriteMessage(stream, scanResultJson);
        Log("SCAN_RESULT sent.");
    }

    private void HandleFileSendRequest(NetworkStream stream, string json)
    {
        // Wired in Phase 6 (FileServer)
        SendError(stream, "UNEXPECTED", "FILE_SEND_REQUEST not yet implemented.");
    }

    private void HandleFileFetchRequest(NetworkStream stream, string json)
    {
        // Wired in Phase 6 (FileServer)
        SendError(stream, "UNEXPECTED", "FILE_FETCH_REQUEST not yet implemented.");
    }

    private static void SendError(NetworkStream stream, string code, string message)
    {
        var err = new ErrorMessage { Data = new ErrorData { Code = code, Message = message } };
        MessageFrame.WriteMessage(stream, err.ToJson());
    }

    private void Log(string message) =>
        MessageLogged?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");
}
