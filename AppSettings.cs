using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace SubMe;

internal sealed class AppSettings
{
    public const string RegistryPath = @"Software\NextHex\SubMe";
    public const string DefaultApiUrl = "https://api.opensubtitles.com/api/v1";

    public string ApiUrl { get; set; } = DefaultApiUrl;
    public string ApiKey { get; set; } = GetBuiltInApiKey();
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Languages { get; set; } = string.Empty;
    public bool RenameAsFile { get; set; } = true;
    public string BearerToken { get; set; } = string.Empty;
    public long BearerExp { get; set; }
    public int? WindowWidth { get; set; }
    public int? WindowHeight { get; set; }

    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    public bool HasValidBearerToken()
    {
        return !string.IsNullOrWhiteSpace(BearerToken)
            && BearerExp > DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 60;
    }

    public static string GetBuiltInApiKey()
    {
        return BuildConfig.GetApiKey();
    }

    public IReadOnlyList<string> GetEffectiveLanguages()
    {
        if (!string.IsNullOrWhiteSpace(Languages))
        {
            var custom = Languages
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(static s => s.ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (custom.Count > 0)
            {
                return custom;
            }
        }

        return GetDefaultLanguages();
    }

    public static IReadOnlyList<string> GetDefaultLanguages()
    {
        var list = new List<string>(2);
        var sysLang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(sysLang) && sysLang != "iv")
        {
            list.Add(sysLang);
        }

        if (!list.Contains("en", StringComparer.OrdinalIgnoreCase))
        {
            list.Add("en");
        }

        return list;
    }

    public static IReadOnlyList<string> GetPreferredOsLanguageCodes()
    {
        var list = new List<string>();

        void AddCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return;
            }

            var normalized = code.Trim().ToLowerInvariant();
            if (normalized != "iv" && !list.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(normalized);
            }
        }

        // 1. OS Display / UI language first
        AddCode(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

        // 2. Installed keyboard / input languages next
        try
        {
            foreach (InputLanguage inputLang in InputLanguage.InstalledInputLanguages)
            {
                AddCode(inputLang.Culture.TwoLetterISOLanguageName);
            }
        }
        catch
        {
            // Ignore if input language enumeration is unavailable.
        }

        // 3. Always ensure English is prioritized
        AddCode("en");

        return list;
    }

    public static AppSettings Load()
    {
        var settings = new AppSettings();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryPath, writable: false);
            if (key is null)
            {
                return settings;
            }

            settings.ApiUrl = DefaultApiUrl;
            settings.ApiKey = GetBuiltInApiKey();
            settings.Username = UnprotectString(key.GetValue(nameof(Username)) as string);
            settings.Password = UnprotectString(key.GetValue(nameof(Password)) as string);
            settings.Languages = (key.GetValue(nameof(Languages)) as string ?? string.Empty).Trim();
            settings.BearerToken = UnprotectString(key.GetValue(nameof(BearerToken)) as string);
            if (key.GetValue(nameof(BearerExp)) is long exp)
            {
                settings.BearerExp = exp;
            }
            if (key.GetValue(nameof(RenameAsFile)) is int renameFlag)
            {
                settings.RenameAsFile = renameFlag != 0;
            }

            if (key.GetValue("ResultsWidth") is int w && w >= 480)
            {
                settings.WindowWidth = w;
            }

            if (key.GetValue("ResultsHeight") is int h && h >= 320)
            {
                settings.WindowHeight = h;
            }
        }
        catch
        {
            // Keep defaults if registry is inaccessible.
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            settings.ApiKey = GetBuiltInApiKey();
        }

        return settings;
    }

    public void Save()
    {
        using var key = Registry.CurrentUser.CreateSubKey(RegistryPath)
            ?? throw new InvalidOperationException("Could not open registry key for writing.");

        key.SetValue(nameof(Username), ProtectString(Username.Trim()), RegistryValueKind.String);
        key.SetValue(nameof(Password), ProtectString(Password), RegistryValueKind.String);
        key.SetValue(nameof(Languages), Languages.Trim(), RegistryValueKind.String);
        key.SetValue(nameof(RenameAsFile), RenameAsFile ? 1 : 0, RegistryValueKind.DWord);
    }

    public static void SaveWindowSize(int width, int height)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
            if (key is null)
            {
                return;
            }

            key.SetValue("ResultsWidth", width, RegistryValueKind.DWord);
            key.SetValue("ResultsHeight", height, RegistryValueKind.DWord);
        }
        catch
        {
            // Non-critical UI persistence failure.
        }
    }

    public static void SaveRenameAsFile(bool renameAsFile)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
            key?.SetValue(nameof(RenameAsFile), renameAsFile ? 1 : 0, RegistryValueKind.DWord);
        }
        catch
        {
            // Non-critical UI persistence failure.
        }
    }

    public static void SaveBearerToken(string token, long expUnixSeconds)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
            if (key is null)
            {
                return;
            }

            key.SetValue(nameof(BearerToken), ProtectString(token), RegistryValueKind.String);
            key.SetValue(nameof(BearerExp), expUnixSeconds, RegistryValueKind.QWord);
        }
        catch
        {
            // Non-critical persistence failure.
        }
    }

    private const string DpapiPrefix = "dpapi:";

    private static string ProtectString(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return string.Empty;
        }

        var inputBytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = Dpapi.Protect(inputBytes);
        return DpapiPrefix + Convert.ToBase64String(protectedBytes);
    }

    private static string UnprotectString(string? stored)
    {
        if (string.IsNullOrEmpty(stored))
        {
            return string.Empty;
        }

        if (!stored.StartsWith(DpapiPrefix, StringComparison.Ordinal))
        {
            // Legacy unencrypted value; return empty for secrets so user re-saves cleanly with DPAPI.
            return string.Empty;
        }

        try
        {
            var cipherBytes = Convert.FromBase64String(stored[DpapiPrefix.Length..]);
            var plainBytes = Dpapi.Unprotect(cipherBytes);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static class Dpapi
    {
        private const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;

        [StructLayout(LayoutKind.Sequential)]
        private struct DATA_BLOB
        {
            public int cbData;
            public nint pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DATA_BLOB pDataIn,
            string? szDataDescr,
            nint pOptionalEntropy,
            nint pvReserved,
            nint pPromptStruct,
            int dwFlags,
            out DATA_BLOB pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DATA_BLOB pDataIn,
            nint ppszDataDescr,
            nint pOptionalEntropy,
            nint pvReserved,
            nint pPromptStruct,
            int dwFlags,
            out DATA_BLOB pDataOut);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern nint LocalFree(nint hMem);

        public static byte[] Protect(byte[] data)
        {
            var inHandle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                var dataIn = new DATA_BLOB
                {
                    cbData = data.Length,
                    pbData = inHandle.AddrOfPinnedObject()
                };

                if (!CryptProtectData(ref dataIn, null, nint.Zero, nint.Zero, nint.Zero, CRYPTPROTECT_UI_FORBIDDEN, out var dataOut))
                {
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                }

                try
                {
                    var result = new byte[dataOut.cbData];
                    Marshal.Copy(dataOut.pbData, result, 0, dataOut.cbData);
                    return result;
                }
                finally
                {
                    LocalFree(dataOut.pbData);
                }
            }
            finally
            {
                inHandle.Free();
            }
        }

        public static byte[] Unprotect(byte[] protectedData)
        {
            var inHandle = GCHandle.Alloc(protectedData, GCHandleType.Pinned);
            try
            {
                var dataIn = new DATA_BLOB
                {
                    cbData = protectedData.Length,
                    pbData = inHandle.AddrOfPinnedObject()
                };

                if (!CryptUnprotectData(ref dataIn, nint.Zero, nint.Zero, nint.Zero, nint.Zero, CRYPTPROTECT_UI_FORBIDDEN, out var dataOut))
                {
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                }

                try
                {
                    var result = new byte[dataOut.cbData];
                    Marshal.Copy(dataOut.pbData, result, 0, dataOut.cbData);
                    return result;
                }
                finally
                {
                    LocalFree(dataOut.pbData);
                }
            }
            finally
            {
                inHandle.Free();
            }
        }
    }
}
