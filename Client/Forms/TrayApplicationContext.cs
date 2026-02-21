using Client.Data;
using Client.Data.Repositories;
using Client.Services;
using Core.Models;

namespace Client.Forms;

/// <summary>
/// Manages application lifetime in Release (tray-only) mode.
/// </summary>
public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly NetworkServer _server;
    private readonly ClientFolderRepository _folderRepo;

    public TrayApplicationContext(ClientDatabase db, NetworkServer server)
    {
        _server = server;
        _folderRepo = new ClientFolderRepository(db);

        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "WinDriveSynch Client"
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("View Status", null, OnViewStatus);
        menu.Items.Add("Manage Folders", null, OnManageFolders);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, OnExit);
        _trayIcon.ContextMenuStrip = menu;

        _server.Connected += OnMasterConnected;
        _server.Disconnected += OnMasterDisconnected;

        // Load saved folders into server
        RefreshServerFolders();
    }

    private void RefreshServerFolders()
    {
        var folders = _folderRepo.GetAll();
        _server.SetAvailableFolders(folders);
    }

    private void OnMasterConnected(string masterIp)
    {
        var folders = _folderRepo.GetAll();
        string folderList = folders.Count == 0
            ? "(no folders configured)"
            : string.Join(", ", folders.Select(f => f.Name));
        _trayIcon.Text = $"WinDriveSynch — Connected to {masterIp}";
        _trayIcon.ShowBalloonTip(3000, "WinDriveSynch",
            $"Master connected: {masterIp}\nFolders: {folderList}", ToolTipIcon.Info);
    }

    private void OnMasterDisconnected()
    {
        _trayIcon.Text = "WinDriveSynch Client";
    }

    private void OnViewStatus(object? sender, EventArgs e)
    {
        var folders = _folderRepo.GetAll();
        string folderList = folders.Count == 0
            ? "(none configured)"
            : string.Join("\n  ", folders.Select(f => $"{f.Name}: {f.FolderPath}"));
        string status = _server.IsConnected ? "Connected" : "Waiting for Master";
        _trayIcon.ShowBalloonTip(5000, "WinDriveSynch Status",
            $"Status: {status}\nFolders:\n  {folderList}", ToolTipIcon.Info);
    }

    private void OnManageFolders(object? sender, EventArgs e)
    {
        // Simple add-folder dialog for tray mode
        using var dialog = new FolderBrowserDialog
        {
            Description = "Add a folder to expose for synchronisation",
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog() != DialogResult.OK) return;

        string path = dialog.SelectedPath;
        string name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar));
        if (string.IsNullOrEmpty(name)) name = path;

        _folderRepo.Add(name, path);
        RefreshServerFolders();
        _trayIcon.ShowBalloonTip(2000, "WinDriveSynch",
            $"Folder added: {name}", ToolTipIcon.Info);
    }

    private void OnExit(object? sender, EventArgs e)
    {
        _trayIcon.Visible = false;
        _server.Stop();
        Application.Exit();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
