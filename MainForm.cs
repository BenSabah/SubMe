namespace SubMe;

internal sealed class MainForm : Form
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".avi", ".mkv", ".mp4", ".mov", ".wmv", ".flv", ".webm",
        ".m4v", ".mpg", ".mpeg", ".ts", ".vob", ".ogv", ".divx", ".3gp"
    };

    private readonly OpenSubtitlesClient _client = new();
    private AppSettings _settings;
    private string? _currentVideoPath;
    private CancellationTokenSource? _activeCts;

    private Label _dropHintLabel = null!;
    private ListView _resultsList = null!;
    private Button _downloadButton = null!;
    private Button _openFileButton = null!;
    private Button _settingsButton = null!;
    private Label _statusLabel = null!;
    private Label _fileLabel = null!;

    public MainForm()
    {
        _settings = AppSettings.Load();
        InitializeComponent();

        if (_settings.WindowWidth is int w && _settings.WindowHeight is int h)
        {
            Size = new Size(w, h);
        }

        FormClosing += MainForm_FormClosing;
        DragEnter += MainForm_DragEnter;
        DragDrop += MainForm_DragDrop;
    }

    private void InitializeComponent()
    {
        Text = "SubMe";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 380);
        Size = new Size(760, 440);
        AllowDrop = true;

        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(10, 8, 10, 4)
        };

        _fileLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "No video file loaded",
            ForeColor = SystemColors.GrayText
        };

        _openFileButton = new Button
        {
            Dock = DockStyle.Right,
            Width = 90,
            Text = "Open File...",
            Margin = new Padding(4, 0, 0, 0)
        };
        _openFileButton.Click += OpenFileButton_Click;

        _settingsButton = new Button
        {
            Dock = DockStyle.Right,
            Width = 80,
            Text = "Settings",
            Margin = new Padding(4, 0, 0, 0)
        };
        _settingsButton.Click += SettingsButton_Click;

        topPanel.Controls.Add(_fileLabel);
        topPanel.Controls.Add(_openFileButton);
        topPanel.Controls.Add(_settingsButton);

        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Padding = new Padding(10, 6, 10, 10)
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = _settings.HasApiKey
                ? $"Languages: {string.Join(", ", _settings.GetEffectiveLanguages())}"
                : "API key not set — click Settings to configure."
        };

        _downloadButton = new Button
        {
            Dock = DockStyle.Right,
            Width = 110,
            Text = "Download",
            Enabled = false
        };
        _downloadButton.Click += DownloadButton_Click;

        bottomPanel.Controls.Add(_statusLabel);
        bottomPanel.Controls.Add(_downloadButton);

        var centerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 4, 10, 4),
            AllowDrop = true
        };
        centerPanel.DragEnter += MainForm_DragEnter;
        centerPanel.DragDrop += MainForm_DragDrop;

        _dropHintLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 12f, FontStyle.Regular),
            ForeColor = SystemColors.GrayText,
            BorderStyle = BorderStyle.FixedSingle,
            Text = "Drop a supported video file here\r\n(.mkv, .mp4, .avi, .mov, .wmv, .webm, ...)",
            AllowDrop = true
        };
        _dropHintLabel.DragEnter += MainForm_DragEnter;
        _dropHintLabel.DragDrop += MainForm_DragDrop;

        _resultsList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            GridLines = true,
            Visible = false,
            AllowDrop = true
        };
        _resultsList.Columns.Add("Lang", 60);
        _resultsList.Columns.Add("Match", 65);
        _resultsList.Columns.Add("Subtitle / Release", 480);
        _resultsList.Columns.Add("Downloads", 85, HorizontalAlignment.Right);
        _resultsList.SelectedIndexChanged += ResultsList_SelectedIndexChanged;
        _resultsList.DragEnter += MainForm_DragEnter;
        _resultsList.DragDrop += MainForm_DragDrop;

        centerPanel.Controls.Add(_resultsList);
        centerPanel.Controls.Add(_dropHintLabel);

        Controls.Add(centerPanel);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _activeCts?.Cancel();
        _activeCts?.Dispose();
        AppSettings.SaveWindowSize(Size.Width, Size.Height);
    }

    private void MainForm_DragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true &&
            e.Data.GetData(DataFormats.FileDrop) is string[] files &&
            files.Any(IsSupportedVideoFile))
        {
            e.Effect = DragDropEffects.Copy;
            return;
        }

        e.Effect = DragDropEffects.None;
    }

    private async void MainForm_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files)
        {
            return;
        }

        var videoFile = files.FirstOrDefault(IsSupportedVideoFile);
        if (videoFile is null)
        {
            SetStatus("Unsupported file type. Drop a video file.");
            return;
        }

        await ProcessVideoFileAsync(videoFile);
    }

    private async void OpenFileButton_Click(object? sender, EventArgs e)
    {
        var filterPattern = string.Join(";", SupportedExtensions.OrderBy(static x => x).Select(static ext => "*" + ext));
        using var dialog = new OpenFileDialog
        {
            Title = "Select a video file",
            Filter = $"Video files|{filterPattern}|All files|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (!IsSupportedVideoFile(dialog.FileName))
        {
            SetStatus("Unsupported file type. Select a video file.");
            return;
        }

        await ProcessVideoFileAsync(dialog.FileName);
    }

    private void SettingsButton_Click(object? sender, EventArgs e)
    {
        using var settingsForm = new SettingsForm(_settings);
        if (settingsForm.ShowDialog(this) == DialogResult.OK)
        {
            _settings = AppSettings.Load();
            SetStatus(_settings.HasApiKey
                ? $"Settings saved. Languages: {string.Join(", ", _settings.GetEffectiveLanguages())}"
                : "API key not set — click Settings to configure.");
        }
    }

    private void ResultsList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        _downloadButton.Enabled = _resultsList.SelectedItems.Count > 0 && _currentVideoPath is not null;
    }

    private async void DownloadButton_Click(object? sender, EventArgs e)
    {
        if (_currentVideoPath is null || _resultsList.SelectedItems.Count == 0)
        {
            return;
        }

        if (_resultsList.SelectedItems[0].Tag is not SubtitleResult subtitle)
        {
            return;
        }

        var cts = ResetActiveCancellation();
        SetBusy(true);
        SetStatus($"Downloading {subtitle.Language} subtitle...");

        try
        {
            var result = await _client.DownloadSubtitleAsync(_settings, subtitle, _currentVideoPath, cts.Token);
            var quotaNote = result.RemainingQuota is int rem ? $" (remaining quota: {rem})" : string.Empty;
            SetStatus($"Saved: {Path.GetFileName(result.SavedPath)}{quotaNote}");
        }
        catch (OperationCanceledException)
        {
            SetStatus("Download canceled.");
        }
        catch (Exception ex)
        {
            SetStatus("Download failed.");
            MessageBox.Show(this, ex.Message, "Download Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ProcessVideoFileAsync(string videoPath)
    {
        if (!_settings.HasApiKey)
        {
            SetStatus("Please configure your OpenSubtitles API key in Settings.");
            using var settingsForm = new SettingsForm(_settings);
            if (settingsForm.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _settings = AppSettings.Load();
            if (!_settings.HasApiKey)
            {
                return;
            }
        }

        _currentVideoPath = videoPath;
        _fileLabel.Text = Path.GetFileName(videoPath);
        _fileLabel.ForeColor = SystemColors.ControlText;

        _resultsList.Items.Clear();
        _resultsList.Visible = false;
        _dropHintLabel.Visible = true;
        _downloadButton.Enabled = false;

        var cts = ResetActiveCancellation();
        SetBusy(true);

        try
        {
            SetStatus("Calculating video hash...");
            var hash = await Task.Run(() => OpenSubtitlesClient.ComputeMovieHash(videoPath), cts.Token);

            var languages = _settings.GetEffectiveLanguages();
            SetStatus($"Searching OpenSubtitles ({string.Join(", ", languages)}) for hash {hash}...");

            var fallbackName = Path.GetFileNameWithoutExtension(videoPath);
            var results = await _client.SearchByHashOrNameAsync(_settings, hash, fallbackName, languages, cts.Token);

            _resultsList.BeginUpdate();
            try
            {
                _resultsList.Items.Clear();
                foreach (var sub in results)
                {
                    var displayName = !string.IsNullOrWhiteSpace(sub.FileName)
                        ? sub.FileName
                        : sub.Release;
                    var item = new ListViewItem(sub.Language);
                    item.SubItems.Add(sub.MovieHashMatch ? "Hash" : "Name");
                    item.SubItems.Add(displayName);
                    item.SubItems.Add(sub.DownloadCount.ToString("N0"));
                    item.Tag = sub;
                    _resultsList.Items.Add(item);
                }
            }
            finally
            {
                _resultsList.EndUpdate();
            }

            if (results.Count == 0)
            {
                _resultsList.Visible = false;
                _dropHintLabel.Visible = true;
                SetStatus($"No subtitles found for {string.Join(", ", languages)} (hash: {hash}).");
            }
            else
            {
                _dropHintLabel.Visible = false;
                _resultsList.Visible = true;
                var hashMatches = results.Count(static r => r.MovieHashMatch);
                SetStatus($"Found {results.Count} subtitle(s) ({hashMatches} exact hash match). Select one to download.");
            }
        }
        catch (OperationCanceledException)
        {
            SetStatus("Search canceled.");
        }
        catch (Exception ex)
        {
            SetStatus("Search failed.");
            MessageBox.Show(this, ex.Message, "Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private CancellationTokenSource ResetActiveCancellation()
    {
        _activeCts?.Cancel();
        _activeCts?.Dispose();
        _activeCts = new CancellationTokenSource();
        return _activeCts;
    }

    private void SetBusy(bool busy)
    {
        _openFileButton.Enabled = !busy;
        _settingsButton.Enabled = !busy;
        _downloadButton.Enabled = !busy && _resultsList.SelectedItems.Count > 0 && _currentVideoPath is not null;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }

    private void SetStatus(string text)
    {
        _statusLabel.Text = text;
    }

    private static bool IsSupportedVideoFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }

        return SupportedExtensions.Contains(Path.GetExtension(path));
    }
}
