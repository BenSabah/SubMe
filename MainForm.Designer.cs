#nullable enable
namespace SubMe;

internal sealed partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    private System.Windows.Forms.Panel topPanel = null!;
    private System.Windows.Forms.Label _fileLabel = null!;
    private System.Windows.Forms.Button _openFileButton = null!;
    private System.Windows.Forms.Button _settingsButton = null!;
    private System.Windows.Forms.Panel bottomPanel = null!;
    private System.Windows.Forms.Label _statusLabel = null!;
    private System.Windows.Forms.Panel bottomActionPanel = null!;
    private System.Windows.Forms.CheckBox _renameAsVideoFileCheckBox = null!;
    private System.Windows.Forms.Button _downloadButton = null!;
    private System.Windows.Forms.Panel centerPanel = null!;
    private System.Windows.Forms.ListView _resultsList = null!;
    private System.Windows.Forms.Label _dropHintLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this.topPanel = new System.Windows.Forms.Panel();
        this._fileLabel = new System.Windows.Forms.Label();
        this._openFileButton = new System.Windows.Forms.Button();
        this._settingsButton = new System.Windows.Forms.Button();
        this.bottomPanel = new System.Windows.Forms.Panel();
        this.bottomActionPanel = new System.Windows.Forms.Panel();
        this._renameAsVideoFileCheckBox = new System.Windows.Forms.CheckBox();
        this._downloadButton = new System.Windows.Forms.Button();
        this._statusLabel = new System.Windows.Forms.Label();
        this.centerPanel = new System.Windows.Forms.Panel();
        this._resultsList = new System.Windows.Forms.ListView();
        this._dropHintLabel = new System.Windows.Forms.Label();
        this.topPanel.SuspendLayout();
        this.bottomPanel.SuspendLayout();
        this.bottomActionPanel.SuspendLayout();
        this.centerPanel.SuspendLayout();
        this.SuspendLayout();
        //
        // topPanel
        //
        this.topPanel.Controls.Add(this._fileLabel);
        this.topPanel.Controls.Add(this._openFileButton);
        this.topPanel.Controls.Add(this._settingsButton);
        this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this.topPanel.Location = new System.Drawing.Point(0, 0);
        this.topPanel.Name = "topPanel";
        this.topPanel.Padding = new System.Windows.Forms.Padding(10, 8, 10, 4);
        this.topPanel.Size = new System.Drawing.Size(744, 40);
        this.topPanel.TabIndex = 0;
        //
        // _fileLabel
        //
        this._fileLabel.AutoEllipsis = true;
        this._fileLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        this._fileLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this._fileLabel.Location = new System.Drawing.Point(10, 8);
        this._fileLabel.Name = "_fileLabel";
        this._fileLabel.Size = new System.Drawing.Size(554, 28);
        this._fileLabel.TabIndex = 0;
        this._fileLabel.Text = "No video file loaded";
        this._fileLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // _openFileButton
        //
        this._openFileButton.Dock = System.Windows.Forms.DockStyle.Right;
        this._openFileButton.Location = new System.Drawing.Point(564, 8);
        this._openFileButton.Margin = new System.Windows.Forms.Padding(4, 0, 0, 0);
        this._openFileButton.Name = "_openFileButton";
        this._openFileButton.Size = new System.Drawing.Size(90, 28);
        this._openFileButton.TabIndex = 1;
        this._openFileButton.Text = "Open File...";
        this._openFileButton.UseVisualStyleBackColor = true;
        this._openFileButton.Click += new System.EventHandler(this.OpenFileButton_Click);
        //
        // _settingsButton
        //
        this._settingsButton.Dock = System.Windows.Forms.DockStyle.Right;
        this._settingsButton.Location = new System.Drawing.Point(654, 8);
        this._settingsButton.Margin = new System.Windows.Forms.Padding(4, 0, 0, 0);
        this._settingsButton.Name = "_settingsButton";
        this._settingsButton.Size = new System.Drawing.Size(80, 28);
        this._settingsButton.TabIndex = 2;
        this._settingsButton.Text = "Settings";
        this._settingsButton.UseVisualStyleBackColor = true;
        this._settingsButton.Click += new System.EventHandler(this.SettingsButton_Click);
        //
        // bottomPanel
        //
        this.bottomPanel.Controls.Add(this.bottomActionPanel);
        this.bottomPanel.Controls.Add(this._statusLabel);
        this.bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.bottomPanel.Location = new System.Drawing.Point(0, 325);
        this.bottomPanel.Name = "bottomPanel";
        this.bottomPanel.Padding = new System.Windows.Forms.Padding(10, 6, 10, 10);
        this.bottomPanel.Size = new System.Drawing.Size(744, 76);
        this.bottomPanel.TabIndex = 1;
        //
        // bottomActionPanel
        //
        this.bottomActionPanel.Controls.Add(this._renameAsVideoFileCheckBox);
        this.bottomActionPanel.Controls.Add(this._downloadButton);
        this.bottomActionPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.bottomActionPanel.Location = new System.Drawing.Point(10, 28);
        this.bottomActionPanel.Name = "bottomActionPanel";
        this.bottomActionPanel.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
        this.bottomActionPanel.Size = new System.Drawing.Size(724, 38);
        this.bottomActionPanel.TabIndex = 0;
        //
        // _renameAsVideoFileCheckBox
        //
        this._renameAsVideoFileCheckBox.AutoSize = true;
        this._renameAsVideoFileCheckBox.Dock = System.Windows.Forms.DockStyle.Left;
        this._renameAsVideoFileCheckBox.Location = new System.Drawing.Point(0, 6);
        this._renameAsVideoFileCheckBox.Name = "_renameAsVideoFileCheckBox";
        this._renameAsVideoFileCheckBox.Size = new System.Drawing.Size(136, 32);
        this._renameAsVideoFileCheckBox.TabIndex = 0;
        this._renameAsVideoFileCheckBox.Text = "Rename as Video File";
        this._renameAsVideoFileCheckBox.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        this._renameAsVideoFileCheckBox.UseVisualStyleBackColor = true;
        this._renameAsVideoFileCheckBox.CheckedChanged += new System.EventHandler(this.RenameAsVideoFileCheckBox_CheckedChanged);
        //
        // _downloadButton
        //
        this._downloadButton.Dock = System.Windows.Forms.DockStyle.Right;
        this._downloadButton.Enabled = false;
        this._downloadButton.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
        this._downloadButton.Location = new System.Drawing.Point(514, 6);
        this._downloadButton.Name = "_downloadButton";
        this._downloadButton.Size = new System.Drawing.Size(210, 32);
        this._downloadButton.TabIndex = 1;
        this._downloadButton.Text = "Download";
        this._downloadButton.UseVisualStyleBackColor = true;
        this._downloadButton.Click += new System.EventHandler(this.DownloadButton_Click);
        //
        // _statusLabel
        //
        this._statusLabel.AutoEllipsis = true;
        this._statusLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this._statusLabel.Location = new System.Drawing.Point(10, 6);
        this._statusLabel.Name = "_statusLabel";
        this._statusLabel.Size = new System.Drawing.Size(724, 22);
        this._statusLabel.TabIndex = 1;
        this._statusLabel.Text = "Ready";
        this._statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        //
        // centerPanel
        //
        this.centerPanel.AllowDrop = true;
        this.centerPanel.Controls.Add(this._resultsList);
        this.centerPanel.Controls.Add(this._dropHintLabel);
        this.centerPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this.centerPanel.Location = new System.Drawing.Point(0, 40);
        this.centerPanel.Name = "centerPanel";
        this.centerPanel.Padding = new System.Windows.Forms.Padding(10, 4, 10, 4);
        this.centerPanel.Size = new System.Drawing.Size(744, 285);
        this.centerPanel.TabIndex = 2;
        this.centerPanel.DragDrop += new System.Windows.Forms.DragEventHandler(this.MainForm_DragDrop);
        this.centerPanel.DragEnter += new System.Windows.Forms.DragEventHandler(this.MainForm_DragEnter);
        //
        // _resultsList
        //
        this._resultsList.AllowDrop = true;
        this._resultsList.Dock = System.Windows.Forms.DockStyle.Fill;
        this._resultsList.FullRowSelect = true;
        this._resultsList.GridLines = true;
        this._resultsList.Location = new System.Drawing.Point(10, 4);
        this._resultsList.MultiSelect = false;
        this._resultsList.Name = "_resultsList";
        this._resultsList.Size = new System.Drawing.Size(724, 277);
        this._resultsList.TabIndex = 0;
        this._resultsList.UseCompatibleStateImageBehavior = false;
        this._resultsList.View = System.Windows.Forms.View.Details;
        this._resultsList.Visible = false;
        this._resultsList.ColumnClick += new System.Windows.Forms.ColumnClickEventHandler(this.ResultsList_ColumnClick);
        this._resultsList.SelectedIndexChanged += new System.EventHandler(this.ResultsList_SelectedIndexChanged);
        this._resultsList.DragDrop += new System.Windows.Forms.DragEventHandler(this.MainForm_DragDrop);
        this._resultsList.DragEnter += new System.Windows.Forms.DragEventHandler(this.MainForm_DragEnter);
        //
        // _dropHintLabel
        //
        this._dropHintLabel.AllowDrop = true;
        this._dropHintLabel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this._dropHintLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        this._dropHintLabel.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular);
        this._dropHintLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this._dropHintLabel.Location = new System.Drawing.Point(10, 4);
        this._dropHintLabel.Name = "_dropHintLabel";
        this._dropHintLabel.Size = new System.Drawing.Size(724, 277);
        this._dropHintLabel.TabIndex = 1;
        this._dropHintLabel.Text = "Drop a supported video file here\r\n(.mkv, .mp4, .avi, .mov, .wmv, .webm, ...)";
        this._dropHintLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
        this._dropHintLabel.DragDrop += new System.Windows.Forms.DragEventHandler(this.MainForm_DragDrop);
        this._dropHintLabel.DragEnter += new System.Windows.Forms.DragEventHandler(this.MainForm_DragEnter);
        //
        // MainForm
        //
        this.AllowDrop = true;
        this.ClientSize = new System.Drawing.Size(744, 401);
        this.Controls.Add(this.centerPanel);
        this.Controls.Add(this.bottomPanel);
        this.Controls.Add(this.topPanel);
        this.MinimumSize = new System.Drawing.Size(640, 380);
        this.Name = "MainForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "SubMe";
        this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
        this.DragDrop += new System.Windows.Forms.DragEventHandler(this.MainForm_DragDrop);
        this.DragEnter += new System.Windows.Forms.DragEventHandler(this.MainForm_DragEnter);
        this.topPanel.ResumeLayout(false);
        this.bottomPanel.ResumeLayout(false);
        this.bottomActionPanel.ResumeLayout(false);
        this.bottomActionPanel.PerformLayout();
        this.centerPanel.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    #endregion
}
