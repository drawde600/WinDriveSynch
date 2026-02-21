namespace Client.Forms;

partial class DebugForm
{
    private System.ComponentModel.IContainer components = null;

    private System.Windows.Forms.StatusStrip statusStrip;
    private System.Windows.Forms.ToolStripStatusLabel toolStripStatus;
    private System.Windows.Forms.SplitContainer splitMain;
    private System.Windows.Forms.SplitContainer splitRight;
    private System.Windows.Forms.ListBox lstLog;
    private System.Windows.Forms.GroupBox grpFolders;
    private System.Windows.Forms.ListBox lstFolders;
    private System.Windows.Forms.Button btnAddFolder;
    private System.Windows.Forms.Button btnRemoveFolder;
    private System.Windows.Forms.GroupBox grpConnection;
    private System.Windows.Forms.Label lblStatusCaption;
    private System.Windows.Forms.Label lblStatus;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();

        this.statusStrip = new System.Windows.Forms.StatusStrip();
        this.toolStripStatus = new System.Windows.Forms.ToolStripStatusLabel();
        this.splitMain = new System.Windows.Forms.SplitContainer();
        this.splitRight = new System.Windows.Forms.SplitContainer();
        this.lstLog = new System.Windows.Forms.ListBox();
        this.grpFolders = new System.Windows.Forms.GroupBox();
        this.lstFolders = new System.Windows.Forms.ListBox();
        this.btnAddFolder = new System.Windows.Forms.Button();
        this.btnRemoveFolder = new System.Windows.Forms.Button();
        this.grpConnection = new System.Windows.Forms.GroupBox();
        this.lblStatusCaption = new System.Windows.Forms.Label();
        this.lblStatus = new System.Windows.Forms.Label();

        // statusStrip
        this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { this.toolStripStatus });
        this.toolStripStatus.Text = "Ready";

        // splitMain — left=log, right=panels
        ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
        this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.splitMain.SplitterDistance = 480;

        // lstLog (left panel — message log)
        this.lstLog.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lstLog.Font = new System.Drawing.Font("Consolas", 9F);
        this.lstLog.FormattingEnabled = true;
        this.splitMain.Panel1.Controls.Add(this.lstLog);

        // splitRight — top=folders, bottom=connection
        ((System.ComponentModel.ISupportInitialize)(this.splitRight)).BeginInit();
        this.splitRight.Dock = System.Windows.Forms.DockStyle.Fill;
        this.splitRight.Orientation = System.Windows.Forms.Orientation.Horizontal;
        this.splitRight.SplitterDistance = 280;

        // grpFolders
        this.grpFolders.Dock = System.Windows.Forms.DockStyle.Fill;
        this.grpFolders.Text = "Exposed Folders";
        this.grpFolders.Padding = new System.Windows.Forms.Padding(8);

        this.lstFolders.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lstFolders.FormattingEnabled = true;
        this.lstFolders.SelectedIndexChanged += new System.EventHandler(this.lstFolders_SelectedIndexChanged);

        this.btnAddFolder.Text = "Add Folder...";
        this.btnAddFolder.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.btnAddFolder.Height = 30;
        this.btnAddFolder.Click += new System.EventHandler(this.btnAddFolder_Click);

        this.btnRemoveFolder.Text = "Remove Selected";
        this.btnRemoveFolder.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.btnRemoveFolder.Height = 30;
        this.btnRemoveFolder.Enabled = false;
        this.btnRemoveFolder.Click += new System.EventHandler(this.btnRemoveFolder_Click);

        this.grpFolders.Controls.Add(this.lstFolders);
        this.grpFolders.Controls.Add(this.btnAddFolder);
        this.grpFolders.Controls.Add(this.btnRemoveFolder);
        this.splitRight.Panel1.Controls.Add(this.grpFolders);

        // grpConnection
        this.grpConnection.Dock = System.Windows.Forms.DockStyle.Fill;
        this.grpConnection.Text = "Connection";
        this.grpConnection.Padding = new System.Windows.Forms.Padding(8);

        this.lblStatusCaption.AutoSize = true;
        this.lblStatusCaption.Location = new System.Drawing.Point(11, 28);
        this.lblStatusCaption.Text = "Status:";

        this.lblStatus.AutoSize = true;
        this.lblStatus.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this.lblStatus.ForeColor = System.Drawing.Color.DarkOrange;
        this.lblStatus.Location = new System.Drawing.Point(70, 28);
        this.lblStatus.Text = "Waiting for Master...";

        this.grpConnection.Controls.Add(this.lblStatusCaption);
        this.grpConnection.Controls.Add(this.lblStatus);
        this.splitRight.Panel2.Controls.Add(this.grpConnection);

        ((System.ComponentModel.ISupportInitialize)(this.splitRight)).EndInit();
        this.splitMain.Panel2.Controls.Add(this.splitRight);
        ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();

        // DebugForm
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(900, 600);
        this.Controls.Add(this.splitMain);
        this.Controls.Add(this.statusStrip);
        this.Text = "WinDriveSynch Client — Debug";
        this.Load += new System.EventHandler(this.DebugForm_Load);
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
