namespace SubMe;

internal sealed partial class MainForm : Form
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
    private int _sortColumn = -1;
    private bool _sortAscending = true;
    private static readonly string[] ColumnTitles = ["Lang", "Match", "Subtitle / Release", "HI", "Uploaded", "Downloads"];

    public MainForm()
    {
        _settings = AppSettings.Load();
        InitializeComponent();

        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        _renameAsVideoFileCheckBox.Checked = _settings.RenameAsFile;
        _statusLabel.Text = _settings.HasApiKey
            ? $"Languages: {string.Join(", ", _settings.GetEffectiveLanguages())}"
            : "API key not configured in this build.";

        _resultsList.Columns.Add(ColumnTitles[0], 55);
        _resultsList.Columns.Add(ColumnTitles[1], 60);
        _resultsList.Columns.Add(ColumnTitles[2], 328);
        _resultsList.Columns.Add(ColumnTitles[3], 40, HorizontalAlignment.Center);
        _resultsList.Columns.Add(ColumnTitles[4], 92, HorizontalAlignment.Center);
        _resultsList.Columns.Add(ColumnTitles[5], 96, HorizontalAlignment.Right);

        if (_settings.WindowWidth is int w && _settings.WindowHeight is int h)
        {
            Size = new Size(w, h);
        }
    }

    private void RenameAsVideoFileCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        _settings.RenameAsFile = _renameAsVideoFileCheckBox.Checked;
        AppSettings.SaveRenameAsFile(_settings.RenameAsFile);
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
                : "API key not configured in this build.");
        }
    }

    private void ResultsList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        _downloadButton.Enabled = _resultsList.SelectedItems.Count > 0 && _currentVideoPath is not null;
    }

    private void ResultsList_ColumnClick(object? sender, ColumnClickEventArgs e)
    {
        if (e.Column == _sortColumn)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _sortColumn = e.Column;
            // Start numeric/date columns descending (newest / most downloads first)
            _sortAscending = e.Column is not (4 or 5);
        }

        UpdateColumnSortIndicators();
        _resultsList.ListViewItemSorter = new SubtitleItemComparer(_sortColumn, _sortAscending);
        _resultsList.Sort();
    }

    private void UpdateColumnSortIndicators()
    {
        for (int i = 0; i < _resultsList.Columns.Count && i < ColumnTitles.Length; i++)
        {
            _resultsList.Columns[i].Text = i == _sortColumn
                ? $"{ColumnTitles[i]} {(_sortAscending ? "▲" : "▼")}"
                : ColumnTitles[i];
        }
    }

    private sealed class SubtitleItemComparer(int column, bool ascending) : System.Collections.IComparer
    {
        public int Compare(object? x, object? y)
        {
            if (x is not ListViewItem lx || y is not ListViewItem ly ||
                lx.Tag is not SubtitleResult a || ly.Tag is not SubtitleResult b)
            {
                return 0;
            }

            int result = column switch
            {
                0 => string.Compare(a.Language, b.Language, StringComparison.OrdinalIgnoreCase),
                1 => a.MovieHashMatch.CompareTo(b.MovieHashMatch),
                2 => string.Compare(GetDisplayName(a), GetDisplayName(b), StringComparison.OrdinalIgnoreCase),
                3 => a.HearingImpaired.CompareTo(b.HearingImpaired),
                4 => Nullable.Compare(a.UploadDate, b.UploadDate),
                5 => a.DownloadCount.CompareTo(b.DownloadCount),
                _ => 0
            };

            return ascending ? result : -result;
        }

        private static string GetDisplayName(SubtitleResult s)
        {
            return !string.IsNullOrWhiteSpace(s.FileName) ? s.FileName : s.Release;
        }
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
            var quotaPrefix = result.RemainingQuota is int rem ? $" ({rem} left)" : string.Empty;
            SetStatus($"Saved{quotaPrefix}: {Path.GetFileName(result.SavedPath)}");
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
            SetStatus("API key not configured in this build.");
            return;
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

            _resultsList.ListViewItemSorter = null;
            _sortColumn = -1;
            _sortAscending = true;
            UpdateColumnSortIndicators();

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
                    item.SubItems.Add(sub.HearingImpaired ? "✓" : string.Empty);
                    item.SubItems.Add(sub.UploadDate?.ToString("yyyy-MM-dd") ?? string.Empty);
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
