using Client.Data;
using Client.Data.Repositories;
using Client.Services;
using Core.Models;

namespace Client.Forms;

public partial class DebugForm : Form
{
    private NetworkServer? _server;
    private ClientFolderRepository? _folderRepo;

    public DebugForm()
    {
        InitializeComponent();
    }

    public void Initialize(ClientDatabase db, NetworkServer server)
    {
        _server = server;
        _folderRepo = new ClientFolderRepository(db);
    }

    private void DebugForm_Load(object sender, EventArgs e)
    {
        if (DesignMode) return;
        if (_server is null) return;

        RefreshFolderList();
        UpdateConnectionStatus(false, string.Empty);

        _server.Connected += ip => this.Invoke(() =>
        {
            UpdateConnectionStatus(true, ip);
            AppendLog($"Master connected: {ip}");
        });

        _server.Disconnected += () => this.Invoke(() =>
        {
            UpdateConnectionStatus(false, string.Empty);
            AppendLog("Master disconnected.");
        });

        _server.MessageLogged += msg => this.Invoke(() => AppendLog(msg));
    }

    private void RefreshFolderList()
    {
        var folders = _folderRepo!.GetAll();
        lstFolders.Items.Clear();
        foreach (var f in folders)
            lstFolders.Items.Add(new FolderItem(f));

        _server!.SetAvailableFolders(folders);
        btnRemoveFolder.Enabled = false;
    }

    private void UpdateConnectionStatus(bool connected, string ip)
    {
        lblStatus.Text = connected ? $"Connected — {ip}" : "Waiting for Master...";
        lblStatus.ForeColor = connected ? System.Drawing.Color.DarkGreen : System.Drawing.Color.DarkOrange;
    }

    private void btnAddFolder_Click(object sender, EventArgs e)
    {
        using var pathDialog = new FolderBrowserDialog
        {
            Description = "Select a folder to expose for synchronisation",
            UseDescriptionForTitle = true
        };
        if (pathDialog.ShowDialog() != DialogResult.OK) return;

        string path = pathDialog.SelectedPath;
        string defaultName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar));
        if (string.IsNullOrEmpty(defaultName)) defaultName = path;

        string name = Microsoft.VisualBasic.Interaction.InputBox(
            "Enter a display name for this folder:", "Folder Name", defaultName);
        if (string.IsNullOrWhiteSpace(name)) name = defaultName;

        _folderRepo!.Add(name, path);
        RefreshFolderList();
        AppendLog($"Folder added: {name} → {path}");
    }

    private void btnRemoveFolder_Click(object sender, EventArgs e)
    {
        if (lstFolders.SelectedItem is not FolderItem item) return;
        if (MessageBox.Show($"Remove folder '{item.Folder.Name}'?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        _folderRepo!.Remove(item.Folder.Id);
        RefreshFolderList();
        AppendLog($"Folder removed: {item.Folder.Name}");
    }

    private void lstFolders_SelectedIndexChanged(object sender, EventArgs e)
    {
        btnRemoveFolder.Enabled = lstFolders.SelectedItem is FolderItem;
    }

    private void AppendLog(string message)
    {
        lstLog.Items.Add(message);
        lstLog.TopIndex = lstLog.Items.Count - 1;
    }

    // Display wrapper so ListBox shows "Name → Path"
    private class FolderItem(ClientFolder folder)
    {
        public ClientFolder Folder { get; } = folder;
        public override string ToString() => $"{Folder.Name}  →  {Folder.FolderPath}";
    }
}
