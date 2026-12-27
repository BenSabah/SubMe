#nullable enable
namespace SubMe;

internal sealed partial class SettingsForm
{
    private System.ComponentModel.IContainer? components = null;

    private System.Windows.Forms.Label _languagesLabel = null!;
    private MultiSelectLanguageDropdown _languagesDropdown = null!;
    private System.Windows.Forms.Label _usernameLabel = null!;
    private System.Windows.Forms.TextBox _usernameBox = null!;
    private System.Windows.Forms.Label _passwordLabel = null!;
    private System.Windows.Forms.TextBox _passwordBox = null!;
    private System.Windows.Forms.Button _checkButton = null!;
    private System.Windows.Forms.Button _saveButton = null!;
    private System.Windows.Forms.Button _cancelButton = null!;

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
        this._languagesLabel = new System.Windows.Forms.Label();
        this._languagesDropdown = new SubMe.MultiSelectLanguageDropdown();
        this._usernameLabel = new System.Windows.Forms.Label();
        this._usernameBox = new System.Windows.Forms.TextBox();
        this._passwordLabel = new System.Windows.Forms.Label();
        this._passwordBox = new System.Windows.Forms.TextBox();
        this._checkButton = new System.Windows.Forms.Button();
        this._saveButton = new System.Windows.Forms.Button();
        this._cancelButton = new System.Windows.Forms.Button();
        this.SuspendLayout();
        //
        // _languagesLabel
        //
        this._languagesLabel.Location = new System.Drawing.Point(14, 19);
        this._languagesLabel.Name = "_languagesLabel";
        this._languagesLabel.Size = new System.Drawing.Size(110, 20);
        this._languagesLabel.TabIndex = 0;
        this._languagesLabel.Text = "Languages:";
        //
        // _languagesDropdown
        //
        this._languagesDropdown.Location = new System.Drawing.Point(130, 16);
        this._languagesDropdown.Name = "_languagesDropdown";
        this._languagesDropdown.Size = new System.Drawing.Size(352, 23);
        this._languagesDropdown.TabIndex = 1;
        //
        // _usernameLabel
        //
        this._usernameLabel.Location = new System.Drawing.Point(14, 53);
        this._usernameLabel.Name = "_usernameLabel";
        this._usernameLabel.Size = new System.Drawing.Size(110, 20);
        this._usernameLabel.TabIndex = 2;
        this._usernameLabel.Text = "Username (opt.):";
        //
        // _usernameBox
        //
        this._usernameBox.Location = new System.Drawing.Point(130, 50);
        this._usernameBox.Name = "_usernameBox";
        this._usernameBox.Size = new System.Drawing.Size(352, 23);
        this._usernameBox.TabIndex = 3;
        this._usernameBox.TextChanged += new System.EventHandler(this.Credentials_TextChanged);
        //
        // _passwordLabel
        //
        this._passwordLabel.Location = new System.Drawing.Point(14, 87);
        this._passwordLabel.Name = "_passwordLabel";
        this._passwordLabel.Size = new System.Drawing.Size(110, 20);
        this._passwordLabel.TabIndex = 4;
        this._passwordLabel.Text = "Password (opt.):";
        //
        // _passwordBox
        //
        this._passwordBox.Location = new System.Drawing.Point(130, 84);
        this._passwordBox.Name = "_passwordBox";
        this._passwordBox.Size = new System.Drawing.Size(352, 23);
        this._passwordBox.TabIndex = 5;
        this._passwordBox.UseSystemPasswordChar = true;
        this._passwordBox.TextChanged += new System.EventHandler(this.Credentials_TextChanged);
        //
        // _checkButton
        //
        this._checkButton.Enabled = false;
        this._checkButton.Location = new System.Drawing.Point(14, 128);
        this._checkButton.Name = "_checkButton";
        this._checkButton.Size = new System.Drawing.Size(90, 28);
        this._checkButton.TabIndex = 6;
        this._checkButton.Text = "Connect";
        this._checkButton.UseVisualStyleBackColor = true;
        this._checkButton.Click += new System.EventHandler(this.CheckButton_Click);
        //
        // _saveButton
        //
        this._saveButton.Location = new System.Drawing.Point(312, 128);
        this._saveButton.Name = "_saveButton";
        this._saveButton.Size = new System.Drawing.Size(80, 28);
        this._saveButton.TabIndex = 7;
        this._saveButton.Text = "Save";
        this._saveButton.UseVisualStyleBackColor = true;
        this._saveButton.Click += new System.EventHandler(this.SaveButton_Click);
        //
        // _cancelButton
        //
        this._cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this._cancelButton.Location = new System.Drawing.Point(402, 128);
        this._cancelButton.Name = "_cancelButton";
        this._cancelButton.Size = new System.Drawing.Size(80, 28);
        this._cancelButton.TabIndex = 8;
        this._cancelButton.Text = "Cancel";
        this._cancelButton.UseVisualStyleBackColor = true;
        //
        // SettingsForm
        //
        this.AcceptButton = this._saveButton;
        this.CancelButton = this._cancelButton;
        this.ClientSize = new System.Drawing.Size(500, 168);
        this.Controls.Add(this._languagesLabel);
        this.Controls.Add(this._languagesDropdown);
        this.Controls.Add(this._usernameLabel);
        this.Controls.Add(this._usernameBox);
        this.Controls.Add(this._passwordLabel);
        this.Controls.Add(this._passwordBox);
        this.Controls.Add(this._checkButton);
        this.Controls.Add(this._saveButton);
        this.Controls.Add(this._cancelButton);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "SettingsForm";
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "SubMe Settings";
        this.Load += new System.EventHandler(this.SettingsForm_Load);
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion
}
