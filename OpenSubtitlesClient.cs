using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SubMe;

internal sealed record SubtitleResult(
    int FileId,
    string FileName,
    string Release,
    string Language,
    bool MovieHashMatch,
    int DownloadCount);

internal sealed record DownloadResult(string SavedPath, int? RemainingQuota, string? Message);

internal sealed class OpenSubtitlesClient
{
    private const string UserAgentValue = "SubMe v1.0";
    private const int HashChunkSize = 65536;

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private string? _cachedToken;
    private string? _cachedTokenKey;

    public static string ComputeMovieHash(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        long length = fs.Length;
        if (length == 0)
        {
            throw new InvalidOperationException("Cannot hash an empty file.");
        }

        ulong hash = unchecked((ulong)length);
        var buffer = new byte[HashChunkSize];

        int read = ReadUpTo(fs, buffer, HashChunkSize);
        for (int i = 0; i + sizeof(ulong) <= read; i += sizeof(ulong))
        {
            hash = unchecked(hash + BitConverter.ToUInt64(buffer, i));
        }

        fs.Position = Math.Max(0, length - HashChunkSize);
        read = ReadUpTo(fs, buffer, HashChunkSize);
        for (int i = 0; i + sizeof(ulong) <= read; i += sizeof(ulong))
        {
            hash = unchecked(hash + BitConverter.ToUInt64(buffer, i));
        }

        return hash.ToString("x16");
    }

    private static int ReadUpTo(Stream stream, byte[] buffer, int count)
    {
        int totalRead = 0;
        while (totalRead < count)
        {
            int n = stream.Read(buffer, totalRead, count - totalRead);
            if (n == 0)
            {
                break;
            }

            totalRead += n;
        }

        return totalRead;
    }

    public async Task<string?> LoginAsync(AppSettings settings, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException("OpenSubtitles API key is required.");
        }

        if (string.IsNullOrWhiteSpace(settings.Username) || string.IsNullOrWhiteSpace(settings.Password))
        {
            return null;
        }

        var tokenKey = $"{settings.ApiUrl}|{settings.ApiKey}|{settings.Username}";
        if (!string.IsNullOrEmpty(_cachedToken) && string.Equals(_cachedTokenKey, tokenKey, StringComparison.Ordinal))
        {
            return _cachedToken;
        }

        var url = $"{NormalizeBaseUrl(settings.ApiUrl)}/login";
        var payload = JsonSerializer.Serialize(new
        {
            username = settings.Username,
            password = settings.Password
        });

        using var request = CreateRequest(HttpMethod.Post, url, settings.ApiKey, bearerToken: null);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Login failed ({(int)response.StatusCode}): {ExtractErrorMessage(body)}");
        }

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("token", out var tokenEl) && tokenEl.ValueKind == JsonValueKind.String)
        {
            _cachedToken = tokenEl.GetString();
            _cachedTokenKey = tokenKey;
            return _cachedToken;
        }

        throw new InvalidOperationException("Login response did not contain a session token.");
    }

    public async Task<List<SubtitleResult>> SearchByHashOrNameAsync(
        AppSettings settings,
        string movieHash,
        string fallbackQuery,
        IReadOnlyList<string> languages,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException("OpenSubtitles API key is not configured. Open Settings first.");
        }

        var langsParam = Uri.EscapeDataString(string.Join(",", languages));
        var baseUrl = NormalizeBaseUrl(settings.ApiUrl);

        var hashUrl = $"{baseUrl}/subtitles?moviehash={Uri.EscapeDataString(movieHash)}&languages={langsParam}";
        var hashResults = await QuerySubtitlesAsync(hashUrl, settings.ApiKey, ct);
        if (hashResults.Count > 0)
        {
            return SortResults(hashResults);
        }

        if (string.IsNullOrWhiteSpace(fallbackQuery))
        {
            return hashResults;
        }

        var queryUrl = $"{baseUrl}/subtitles?query={Uri.EscapeDataString(fallbackQuery)}&languages={langsParam}";
        var queryResults = await QuerySubtitlesAsync(queryUrl, settings.ApiKey, ct);
        return SortResults(queryResults);
    }

    public async Task TestConnectionAsync(AppSettings settings, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException("API key is required.");
        }

        _cachedToken = null;
        _cachedTokenKey = null;

        if (!string.IsNullOrWhiteSpace(settings.Username) && !string.IsNullOrWhiteSpace(settings.Password))
        {
            await LoginAsync(settings, ct);
            return;
        }

        var langsParam = Uri.EscapeDataString(string.Join(",", settings.GetEffectiveLanguages()));
        var url = $"{NormalizeBaseUrl(settings.ApiUrl)}/subtitles?languages={langsParam}";
        using var request = CreateRequest(HttpMethod.Get, url, settings.ApiKey, bearerToken: null);
        using var response = await Http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Connection failed ({(int)response.StatusCode}): {ExtractErrorMessage(body)}");
        }
    }

    public async Task<DownloadResult> DownloadSubtitleAsync(
        AppSettings settings,
        SubtitleResult subtitle,
        string videoFilePath,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException("OpenSubtitles API key is not configured.");
        }

        var token = await LoginAsync(settings, ct);
        var url = $"{NormalizeBaseUrl(settings.ApiUrl)}/download";
        var payload = JsonSerializer.Serialize(new { file_id = subtitle.FileId });

        using var request = CreateRequest(HttpMethod.Post, url, settings.ApiKey, token);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Download request failed ({(int)response.StatusCode}): {ExtractErrorMessage(body)}");
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var downloadLink = root.TryGetProperty("link", out var linkEl) ? linkEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(downloadLink))
        {
            throw new InvalidOperationException("Download response did not include a file link.");
        }

        var remoteFileName = root.TryGetProperty("file_name", out var fnEl) ? fnEl.GetString() : null;
        int? remaining = root.TryGetProperty("remaining", out var remEl) && remEl.TryGetInt32(out var remVal)
            ? remVal
            : null;
        var message = root.TryGetProperty("message", out var msgEl) ? msgEl.GetString() : null;

        var ext = Path.GetExtension(remoteFileName);
        if (string.IsNullOrWhiteSpace(ext))
        {
            ext = Path.GetExtension(subtitle.FileName);
        }

        if (string.IsNullOrWhiteSpace(ext))
        {
            ext = ".srt";
        }

        var targetDir = Path.GetDirectoryName(videoFilePath)
            ?? throw new InvalidOperationException("Could not determine folder for the dropped video file.");
        var videoStem = Path.GetFileNameWithoutExtension(videoFilePath);
        var safeLang = SanitizeFileSegment(subtitle.Language);
        var outputPath = Path.Combine(targetDir, $"{videoStem}.{safeLang}{ext}");

        using var fileResponse = await Http.GetAsync(downloadLink, ct);
        fileResponse.EnsureSuccessStatusCode();

        await using var sourceStream = await fileResponse.Content.ReadAsStreamAsync(ct);
        await using var targetStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await sourceStream.CopyToAsync(targetStream, ct);

        return new DownloadResult(outputPath, remaining, message);
    }

    private static async Task<List<SubtitleResult>> QuerySubtitlesAsync(string url, string apiKey, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, url, apiKey, bearerToken: null);
        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Search failed ({(int)response.StatusCode}): {ExtractErrorMessage(body)}");
        }

        var results = new List<SubtitleResult>();
        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("data", out var dataEl) || dataEl.ValueKind != JsonValueKind.Array)
        {
            return results;
        }

        foreach (var item in dataEl.EnumerateArray())
        {
            if (!item.TryGetProperty("attributes", out var attrs) || attrs.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var lang = attrs.TryGetProperty("language", out var lEl) && lEl.ValueKind == JsonValueKind.String
                ? lEl.GetString() ?? "unknown"
                : "unknown";
            var release = attrs.TryGetProperty("release", out var rEl) && rEl.ValueKind == JsonValueKind.String
                ? rEl.GetString() ?? string.Empty
                : string.Empty;
            var hashMatch = attrs.TryGetProperty("moviehash_match", out var hEl) && hEl.ValueKind == JsonValueKind.True;
            var downloads = attrs.TryGetProperty("download_count", out var dEl) && dEl.TryGetInt32(out var dVal)
                ? dVal
                : 0;

            if (!attrs.TryGetProperty("files", out var filesEl) || filesEl.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var fileEl in filesEl.EnumerateArray())
            {
                if (!fileEl.TryGetProperty("file_id", out var idEl) || !idEl.TryGetInt32(out var fileId))
                {
                    continue;
                }

                var fileName = fileEl.TryGetProperty("file_name", out var fnEl) && fnEl.ValueKind == JsonValueKind.String
                    ? fnEl.GetString() ?? string.Empty
                    : string.Empty;

                results.Add(new SubtitleResult(fileId, fileName, release, lang, hashMatch, downloads));
            }
        }

        return results;
    }

    private static List<SubtitleResult> SortResults(List<SubtitleResult> results)
    {
        return results
            .OrderByDescending(static r => r.MovieHashMatch)
            .ThenBy(static r => r.Language, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(static r => r.DownloadCount)
            .ToList();
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string apiKey, string? bearerToken)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Headers.TryAddWithoutValidation("Api-Key", apiKey);
        req.Headers.TryAddWithoutValidation("User-Agent", UserAgentValue);
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        return req;
    }

    private static string NormalizeBaseUrl(string? apiUrl)
    {
        return string.IsNullOrWhiteSpace(apiUrl)
            ? AppSettings.DefaultApiUrl
            : apiUrl.Trim().TrimEnd('/');
    }

    private static string ExtractErrorMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return "empty response";
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var msgEl) && msgEl.ValueKind == JsonValueKind.String)
            {
                return msgEl.GetString() ?? body;
            }
        }
        catch
        {
            // Return truncated raw text if not JSON.
        }

        return body.Length > 200 ? body[..200] + "..." : body;
    }

    private static string SanitizeFileSegment(string input)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(input.Where(c => !invalid.Contains(c)).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "sub" : cleaned;
    }
}
