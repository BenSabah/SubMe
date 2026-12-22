namespace SubMe;

internal sealed class SettingsForm : Form
{
    private readonly AppSettings _initialSettings;
    private readonly OpenSubtitlesClient _client = new();

    private TextBox _apiKeyBox = null!;
    private TextBox _usernameBox = null!;
    private TextBox _passwordBox = null!;
    private TextBox _apiUrlBox = null!;
    private TextBox _languagesBox = null!;
    private Button _testButton = null!;
    private Button _saveButton = null!;
    private Button _cancelButton = null!;

    public SettingsForm(AppSettings settings)
    {
        _initialSettings = settings;
        InitializeComponent();
        LoadValues();
    }

    private void InitializeComponent()
    {
        Text = "SubMe Settings";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(500, 235);

        int labelX = 14;
        int inputX = 130;
        int inputWidth = 352;
        int y = 16;
        int rowStep = 34;

        Controls.Add(new Label { Left = labelX, Top = y + 3, Width = 110, Text = "API Key (required):" });
        _apiKeyBox = new TextBox { Left = inputX, Top = y, Width = inputWidth, UseSystemPasswordChar = true };
        Controls.Add(_apiKeyBox);
        y += rowStep;

        Controls.Add(new Label { Left = labelX, Top = y + 3, Width = 110, Text = "Username (optional):" });
        _usernameBox = new TextBox { Left = inputX, Top = y, Width = inputWidth };
        Controls.Add(_usernameBox);
        y += rowStep;

        Controls.Add(new Label { Left = labelX, Top = y + 3, Width = 110, Text = "Password (optional):" });
        _passwordBox = new TextBox { Left = inputX, Top = y, Width = inputWidth, UseSystemPasswordChar = true };
        Controls.Add(_passwordBox);
        y += rowStep;

        var defaultLangs = string.Join(",", AppSettings.GetDefaultLanguages());
        Controls.Add(new Label { Left = labelX, Top = y + 3, Width = 110, Text = "Languages:" });
        _languagesBox = new TextBox { Left = inputX, Top = y, Width = inputWidth, PlaceholderText = defaultLangs };
        Controls.Add(_languagesBox);
        y += rowStep;

        Controls.Add(new Label { Left = labelX, Top = y + 3, Width = 110, Text = "API Base URL:" });
        _apiUrlBox = new TextBox { Left = inputX, Top = y, Width = inputWidth };
        Controls.Add(_apiUrlBox);
        y += rowStep + 10;

        _testButton = new Button { Left = labelX, Top = y, Width = 120, Height = 28, Text = "Test Connection" };
        _testButton.Click += TestButton_Click;
        Controls.Add(_testButton);

        _saveButton = new Button { Left = 312, Top = y, Width = 80, Height = 28, Text = "Save" };
        _saveButton.Click += SaveButton_Click;
        Controls.Add(_saveButton);

        _cancelButton = new Button { Left = 402, Top = y, Width = 80, Height = 28, Text = "Cancel", DialogResult = DialogResult.Cancel };
        Controls.Add(_cancelButton);

        AcceptButton = _saveButton;
        CancelButton = _cancelButton;
    }

    private void LoadValues()
    {
        _apiKeyBox.Text = _initialSettings.ApiKey;
        _usernameBox.Text = _initialSettings.Username;
        _passwordBox.Text = _initialSettings.Password;
        _languagesBox.Text = _initialSettings.Languages;
        _apiUrlBox.Text = string.IsNullOrWhiteSpace(_initialSettings.ApiUrl)
            ? AppSettings.DefaultApiUrl
            : _initialSettings.ApiUrl;
    }

    private AppSettings BuildSettingsFromInputs()
    {
        return new AppSettings
        {
            ApiKey = _apiKeyBox.Text.Trim(),
            Username = _usernameBox.Text.Trim(),
            Password = _passwordBox.Text,
            Languages = _languagesBox.Text.Trim(),
            ApiUrl = string.IsNullOrWhiteSpace(_apiUrlBox.Text)
                ? AppSettings.DefaultApiUrl
                : _apiUrlBox.Text.Trim().TrimEnd('/')
        };
    }

    private async void TestButton_Click(object? sender, EventArgs e)
    {
        var candidate = BuildSettingsFromInputs();
        _testButton.Enabled = false;
        _saveButton.Enabled = false;
        Cursor = Cursors.WaitCursor;

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await _client.TestConnectionAsync(candidate, cts.Token);
            MessageBox.Show(this, "Connection succeeded.", "Test Connection", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Test Connection Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _testButton.Enabled = true;
            _saveButton.Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        try
        {
            BuildSettingsFromInputs().Save();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Failed to save settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
