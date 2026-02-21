namespace Client.Forms;

partial class DebugForm
{
    private System.ComponentModel.IContainer components = null;

    // Controls
    private System.Windows.Forms.StatusStrip statusStrip;
    private System.Windows.Forms.ToolStripStatusLabel toolStripStatus;
    private System.Windows.Forms.SplitContainer splitContainer;
    private System.Windows.Forms.ListBox lstLog;
    private System.Windows.Forms.GroupBox grpStatus;
    private System.Windows.Forms.Label lblFolderCaption;
    private System.Windows.Forms.Label lblFolder;
    private System.Windows.Forms.Label lblStatusCaption;
    private System.Windows.Forms.Label lblStatus;
    private System.Windows.Forms.Button btnConfigureFolder;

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
        this.splitContainer = new System.Windows.Forms.SplitContainer();
        this.lstLog = new System.Windows.Forms.ListBox();
        this.grpStatus = new System.Windows.Forms.GroupBox();
        this.lblFolderCaption = new System.Windows.Forms.Label();
        this.lblFolder = new System.Windows.Forms.Label();
        this.lblStatusCaption = new System.Windows.Forms.Label();
        this.lblStatus = new System.Windows.Forms.Label();
        this.btnConfigureFolder = new System.Windows.Forms.Button();

        // statusStrip
        this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { this.toolStripStatus });
        this.statusStrip.Location = new System.Drawing.Point(0, 569);
        this.statusStrip.Name = "statusStrip";
        this.statusStrip.Size = new System.Drawing.Size(800, 22);
        this.toolStripStatus.Name = "toolStripStatus";
        this.toolStripStatus.Text = "Ready";

        // splitContainer
        ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).BeginInit();
        this.splitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
        this.splitContainer.Location = new System.Drawing.Point(0, 0);
        this.splitContainer.Name = "splitContainer";
        this.splitContainer.Orientation = System.Windows.Forms.Orientation.Horizontal;
        this.splitContainer.SplitterDistance = 380;
        this.splitContainer.Size = new System.Drawing.Size(800, 569);

        // lstLog (top panel)
        this.lstLog.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lstLog.Font = new System.Drawing.Font("Consolas", 9F);
        this.lstLog.FormattingEnabled = true;
        this.lstLog.ItemHeight = 15;
        this.lstLog.Name = "lstLog";
        this.splitContainer.Panel1.Controls.Add(this.lstLog);

        // grpStatus (bottom panel)
        this.grpStatus.Dock = System.Windows.Forms.DockStyle.Fill;
        this.grpStatus.Name = "grpStatus";
        this.grpStatus.Text = "Status";
        this.grpStatus.Padding = new System.Windows.Forms.Padding(10);

        // lblFolderCaption
        this.lblFolderCaption.AutoSize = true;
        this.lblFolderCaption.Location = new System.Drawing.Point(13, 30);
        this.lblFolderCaption.Text = "Exposed Folder:";

        // lblFolder
        this.lblFolder.AutoSize = false;
        this.lblFolder.Location = new System.Drawing.Point(130, 30);
        this.lblFolder.Size = new System.Drawing.Size(500, 20);
        this.lblFolder.Text = "(not configured)";

        // lblStatusCaption
        this.lblStatusCaption.AutoSize = true;
        this.lblStatusCaption.Location = new System.Drawing.Point(13, 60);
        this.lblStatusCaption.Text = "Connection:";

        // lblStatus
        this.lblStatus.AutoSize = true;
        this.lblStatus.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this.lblStatus.Location = new System.Drawing.Point(130, 60);
        this.lblStatus.Text = "Waiting for Master...";

        // btnConfigureFolder
        this.btnConfigureFolder.Location = new System.Drawing.Point(13, 95);
        this.btnConfigureFolder.Name = "btnConfigureFolder";
        this.btnConfigureFolder.Size = new System.Drawing.Size(140, 30);
        this.btnConfigureFolder.Text = "Configure Folder...";
        this.btnConfigureFolder.UseVisualStyleBackColor = true;
        this.btnConfigureFolder.Click += new System.EventHandler(this.btnConfigureFolder_Click);

        this.grpStatus.Controls.Add(this.lblFolderCaption);
        this.grpStatus.Controls.Add(this.lblFolder);
        this.grpStatus.Controls.Add(this.lblStatusCaption);
        this.grpStatus.Controls.Add(this.lblStatus);
        this.grpStatus.Controls.Add(this.btnConfigureFolder);
        this.splitContainer.Panel2.Controls.Add(this.grpStatus);
        ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).EndInit();

        // DebugForm
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(800, 591);
        this.Controls.Add(this.splitContainer);
        this.Controls.Add(this.statusStrip);
        this.Name = "DebugForm";
        this.Text = "WinDriveSynch Client — Debug";
        this.Load += new System.EventHandler(this.DebugForm_Load);
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
