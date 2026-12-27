namespace SubMe;

internal sealed partial class SettingsForm : Form
{
    private readonly AppSettings _initialSettings;
    private readonly OpenSubtitlesClient _client = new();

    public SettingsForm(AppSettings settings)
    {
        _initialSettings = settings;
        InitializeComponent();

        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var defaultLangs = string.Join(",", AppSettings.GetDefaultLanguages());
        _languagesDropdown.SetPlaceholder($"{defaultLangs} (loading languages...)");
        LoadValues();
    }

    private void Credentials_TextChanged(object? sender, EventArgs e)
    {
        UpdateConnectButtonState();
    }

    private void LoadValues()
    {
        _usernameBox.Text = _initialSettings.Username;
        _passwordBox.Text = _initialSettings.Password;
        _languagesDropdown.SetSelectedCodesRaw(_initialSettings.Languages);
        UpdateConnectButtonState();
    }

    private void UpdateConnectButtonState()
    {
        _checkButton.Enabled =
            !string.IsNullOrWhiteSpace(_usernameBox.Text) &&
            !string.IsNullOrWhiteSpace(_passwordBox.Text);
    }

    private async void SettingsForm_Load(object? sender, EventArgs e)
    {
        if (!_initialSettings.HasApiKey)
        {
            return;
        }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var languages = await _client.FetchLanguagesAsync(_initialSettings.ApiKey, _initialSettings.ApiUrl, cts.Token);
            PopulateLanguagesDropdown(languages);
        }
        catch
        {
            // Keep manual/saved selection if offline on dialog open.
        }
    }

    private void PopulateLanguagesDropdown(IReadOnlyList<LanguageOption> languages)
    {
        var osPreferred = AppSettings.GetPreferredOsLanguageCodes();
        var currentCsv = _languagesDropdown.GetSelectedCodesCsv();
        var selected = string.IsNullOrWhiteSpace(currentCsv)
            ? AppSettings.GetDefaultLanguages()
            : currentCsv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        _languagesDropdown.Populate(languages, osPreferred, selected);
    }

    private AppSettings BuildSettingsFromInputs()
    {
        return new AppSettings
        {
            ApiKey = AppSettings.GetBuiltInApiKey(),
            Username = _usernameBox.Text.Trim(),
            Password = _passwordBox.Text,
            Languages = _languagesDropdown.GetSelectedCodesCsv(),
            RenameAsFile = _initialSettings.RenameAsFile,
            ApiUrl = AppSettings.DefaultApiUrl
        };
    }

    private async void CheckButton_Click(object? sender, EventArgs e)
    {
        var candidate = BuildSettingsFromInputs();
        _checkButton.Enabled = false;
        _saveButton.Enabled = false;
        Cursor = Cursors.WaitCursor;

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var languages = await _client.FetchLanguagesAsync(candidate.ApiKey, candidate.ApiUrl, cts.Token);
            PopulateLanguagesDropdown(languages);

            var statusMessage = $"Connection OK ({languages.Count} supported languages loaded).";
            if (!string.IsNullOrWhiteSpace(candidate.Username) && !string.IsNullOrWhiteSpace(candidate.Password))
            {
                var (_, allowed) = await _client.LoginAsync(candidate, cts.Token, forceRefresh: true);
                statusMessage += allowed is int quota
                    ? $"\nLogin succeeded (daily download quota: {quota})."
                    : "\nLogin succeeded.";
            }

            MessageBox.Show(
                this,
                statusMessage,
                "Connect",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Connect Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UpdateConnectButtonState();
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
