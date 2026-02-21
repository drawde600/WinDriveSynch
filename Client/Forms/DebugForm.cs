using Client.Data;
using Client.Data.Repositories;
using Client.Services;

namespace Client.Forms;

public partial class DebugForm : Form
{
    private NetworkServer? _server;
    private ClientConfigRepository? _configRepo;

    public DebugForm()
    {
        InitializeComponent();
    }

    // Called from Program.cs after construction — property injection (Designer-safe)
    public void Initialize(ClientDatabase db, NetworkServer server)
    {
        _server = server;
        _configRepo = new ClientConfigRepository(db);
    }

    private void DebugForm_Load(object sender, EventArgs e)
    {
        if (DesignMode) return;
        if (_server is null) return;

        // Load saved folder
        string saved = _configRepo!.Get().ExposedFolder;
        _server.ExposedFolder = saved;
        lblFolder.Text = string.IsNullOrEmpty(saved) ? "(not configured)" : saved;
        lblStatus.Text = "Waiting for Master...";

        // Wire server events — must marshal to UI thread
        _server.Connected += ip => this.Invoke(() =>
        {
            lblStatus.Text = $"Connected — {ip}";
            AppendLog($"Master connected: {ip}");
        });

        _server.Disconnected += () => this.Invoke(() =>
        {
            lblStatus.Text = "Waiting for Master...";
            AppendLog("Master disconnected.");
        });

        _server.MessageLogged += msg => this.Invoke(() => AppendLog(msg));
    }

    private void btnConfigureFolder_Click(object sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select folder to expose for synchronisation",
            UseDescriptionForTitle = true,
            SelectedPath = _server?.ExposedFolder ?? string.Empty
        };

        if (dialog.ShowDialog() == DialogResult.OK && _server is not null)
        {
            _server.ExposedFolder = dialog.SelectedPath;
            _configRepo!.SetExposedFolder(dialog.SelectedPath);
            lblFolder.Text = dialog.SelectedPath;
            AppendLog($"Folder configured: {dialog.SelectedPath}");
        }
    }

    private void AppendLog(string message)
    {
        lstLog.Items.Add(message);
        lstLog.TopIndex = lstLog.Items.Count - 1;
    }
}
