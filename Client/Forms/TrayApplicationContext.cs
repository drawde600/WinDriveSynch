using Client.Data;
using Client.Data.Repositories;
using Client.Services;

namespace Client.Forms;

/// <summary>
/// Manages application lifetime in Release (tray-only) mode.
/// No Designer file needed — this is not a Form.
/// </summary>
public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly NetworkServer _server;
    private readonly ClientConfigRepository _configRepo;

    public TrayApplicationContext(ClientDatabase db, NetworkServer server)
    {
        _server = server;
        _configRepo = new ClientConfigRepository(db);

        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "WinDriveSynch Client"
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("View Status", null, OnViewStatus);
        menu.Items.Add("Configure Folder", null, OnConfigureFolder);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, OnExit);
        _trayIcon.ContextMenuStrip = menu;

        // Wire server events
        _server.Connected += OnMasterConnected;
        _server.Disconnected += OnMasterDisconnected;

        // Load saved folder into server
        _server.ExposedFolder = _configRepo.Get().ExposedFolder;
    }

    private void OnMasterConnected(string masterIp)
    {
        _trayIcon.Text = $"WinDriveSynch — Connected to {masterIp}";
        _trayIcon.ShowBalloonTip(3000, "WinDriveSynch", $"Master connected: {masterIp}", ToolTipIcon.Info);
    }

    private void OnMasterDisconnected()
    {
        _trayIcon.Text = "WinDriveSynch Client";
    }

    private void OnViewStatus(object? sender, EventArgs e)
    {
        string folder = string.IsNullOrEmpty(_server.ExposedFolder)
            ? "(not configured)"
            : _server.ExposedFolder;
        string status = _server.IsConnected ? "Connected" : "Waiting for Master";
        _trayIcon.ShowBalloonTip(4000, "WinDriveSynch Status",
            $"Status: {status}\nFolder: {folder}", ToolTipIcon.Info);
    }

    private void OnConfigureFolder(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select folder to expose for synchronisation",
            UseDescriptionForTitle = true,
            SelectedPath = _server.ExposedFolder
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            _server.ExposedFolder = dialog.SelectedPath;
            _configRepo.SetExposedFolder(dialog.SelectedPath);
            _trayIcon.ShowBalloonTip(2000, "WinDriveSynch",
                $"Folder set: {dialog.SelectedPath}", ToolTipIcon.Info);
        }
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
