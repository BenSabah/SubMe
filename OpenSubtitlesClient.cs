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
    int DownloadCount,
    bool HearingImpaired,
    DateTimeOffset? UploadDate);

internal sealed record LanguageOption(string Code, string Name);

internal sealed record DownloadResult(string SavedPath, int? RemainingQuota, string? Message);

internal sealed class OpenSubtitlesClient
{
    private const string UserAgentValue = "SubMe v1.0";
    private const int HashChunkSize = 65536;

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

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
        var baseUrl = AppSettings.ApiUrl;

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

    public async Task<List<LanguageOption>> FetchLanguagesAsync(string apiKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("API key is required.");
        }

        var url = $"{AppSettings.ApiUrl}/infos/languages";
        using var request = CreateRequest(HttpMethod.Get, url, apiKey.Trim(), bearerToken: null);
        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"API key check failed ({(int)response.StatusCode}): {ExtractErrorMessage(body)}");
        }

        var list = new List<LanguageOption>();
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in dataEl.EnumerateArray())
            {
                var code = item.TryGetProperty("language_code", out var cEl) && cEl.ValueKind == JsonValueKind.String
                    ? cEl.GetString()?.Trim().ToLowerInvariant()
                    : null;
                var name = item.TryGetProperty("language_name", out var nEl) && nEl.ValueKind == JsonValueKind.String
                    ? nEl.GetString()?.Trim()
                    : null;

                if (!string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(name))
                {
                    list.Add(new LanguageOption(code, name));
                }
            }
        }

        return list;
    }

    public async Task<(string? Token, int? AllowedDownloads)> LoginAsync(AppSettings settings, CancellationToken ct, bool forceRefresh = false)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException("OpenSubtitles API key is required.");
        }

        if (string.IsNullOrWhiteSpace(settings.Username) || string.IsNullOrWhiteSpace(settings.Password))
        {
            return (null, null);
        }

        if (!forceRefresh && settings.HasValidBearerToken())
        {
            return (settings.BearerToken, null);
        }

        var url = $"{AppSettings.ApiUrl}/login";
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
        var root = doc.RootElement;
        if (!root.TryGetProperty("token", out var tokenEl) || tokenEl.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException("Login response did not contain a session token.");
        }

        int? allowed = null;
        if (root.TryGetProperty("user", out var userEl) &&
            userEl.ValueKind == JsonValueKind.Object &&
            userEl.TryGetProperty("allowed_downloads", out var allowEl) &&
            allowEl.TryGetInt32(out var allowVal))
        {
            allowed = allowVal;
        }

        var token = tokenEl.GetString() ?? string.Empty;
        var exp = TryParseJwtExp(token) ?? DateTimeOffset.UtcNow.AddHours(23).ToUnixTimeSeconds();
        settings.BearerToken = token;
        settings.BearerExp = exp;
        AppSettings.SaveBearerToken(token, exp);
        return (token, allowed);
    }

    private static long? TryParseJwtExp(string jwt)
    {
        try
        {
            var parts = jwt.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            var payloadB64 = parts[1].Replace('-', '+').Replace('_', '/');
            switch (payloadB64.Length % 4)
            {
                case 2: payloadB64 += "=="; break;
                case 3: payloadB64 += "="; break;
            }

            var jsonBytes = Convert.FromBase64String(payloadB64);
            using var doc = JsonDocument.Parse(jsonBytes);
            if (doc.RootElement.TryGetProperty("exp", out var expEl) && expEl.TryGetInt64(out var exp))
            {
                return exp;
            }
        }
        catch
        {
            // Fall back if token format is unexpected.
        }

        return null;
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

        var (token, _) = await LoginAsync(settings, ct);
        var url = $"{AppSettings.ApiUrl}/download";
        var payload = JsonSerializer.Serialize(new { file_id = subtitle.FileId });

        var (statusCode, body) = await SendDownloadRequestAsync(url, payload, settings.ApiKey, token, ct);
        if (statusCode == System.Net.HttpStatusCode.Unauthorized &&
            !string.IsNullOrWhiteSpace(settings.Username) &&
            !string.IsNullOrWhiteSpace(settings.Password))
        {
            (token, _) = await LoginAsync(settings, ct, forceRefresh: true);
            (statusCode, body) = await SendDownloadRequestAsync(url, payload, settings.ApiKey, token, ct);
        }

        if ((int)statusCode is < 200 or >= 300)
        {
            throw new HttpRequestException($"Download request failed ({(int)statusCode}): {ExtractErrorMessage(body)}");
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

        string outputFileName;
        if (settings.RenameAsFile)
        {
            outputFileName = $"{videoStem}.{safeLang}{ext}";
        }
        else
        {
            var rawName = Path.GetFileName(string.IsNullOrWhiteSpace(remoteFileName) ? subtitle.FileName : remoteFileName);
            var safeRemote = SanitizeFileSegment(rawName);
            outputFileName = string.IsNullOrWhiteSpace(safeRemote) || safeRemote == "sub"
                ? $"{videoStem}.{safeLang}{ext}"
                : safeRemote;
        }

        var outputPath = Path.Combine(targetDir, outputFileName);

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
            var hearingImpaired = attrs.TryGetProperty("hearing_impaired", out var hiEl) && hiEl.ValueKind == JsonValueKind.True;
            DateTimeOffset? uploadDate = null;
            if (attrs.TryGetProperty("upload_date", out var uEl) &&
                uEl.ValueKind == JsonValueKind.String &&
                DateTimeOffset.TryParse(uEl.GetString(), out var parsedDate))
            {
                uploadDate = parsedDate;
            }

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

                results.Add(new SubtitleResult(fileId, fileName, release, lang, hashMatch, downloads, hearingImpaired, uploadDate));
            }
        }

        return results;
    }

    private static List<SubtitleResult> SortResults(List<SubtitleResult> results)
    {
        return results
            .OrderBy(static r => IsEnglish(r.Language))
            .ThenByDescending(static r => r.MovieHashMatch)
            .ThenBy(static r => r.Language, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(static r => r.DownloadCount)
            .ToList();
    }

    private static bool IsEnglish(string language)
    {
        return language.Equals("en", StringComparison.OrdinalIgnoreCase)
            || language.StartsWith("en-", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(System.Net.HttpStatusCode StatusCode, string Body)> SendDownloadRequestAsync(
        string url,
        string payload,
        string apiKey,
        string? token,
        CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Post, url, apiKey, bearerToken: token);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        return (response.StatusCode, body);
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
