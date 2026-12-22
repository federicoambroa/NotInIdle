using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace IdlePulse;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string? portableFile;
    private readonly string? fallbackFile;

    internal SettingsStore(string? executableDirectory = null, string? appDataDirectory = null)
    {
        string directory = Path.TrimEndingDirectorySeparator(executableDirectory ?? AppContext.BaseDirectory);
        if (!IsSystemDirectory(directory))
        {
            portableFile = Path.Combine(directory, "IdlePulse.json");
        }

        string appData = appDataDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (appData.Length != 0 && !IsSystemDirectory(appData))
        {
            // A fallback belongs to this portable location, so separate copies stay independent.
            byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(directory.ToUpperInvariant()));
            fallbackFile = Path.Combine(appData, "IdlePulse", Convert.ToHexString(key.AsSpan(0, 12)), "IdlePulse.json");
        }
    }

    internal AppSettings Load()
    {
        var portable = TryLoad(portableFile);
        var fallback = TryLoad(fallbackFile);
        if (portable is { } local && (fallback is null || local.Written >= fallback.Value.Written))
        {
            return local.Settings;
        }

        return fallback?.Settings ?? new AppSettings();
    }

    internal bool TrySave(AppSettings settings)
    {
        string json = JsonSerializer.Serialize(settings.Normalize(), JsonOptions);
        return TryWrite(portableFile, json) || TryWrite(fallbackFile, json);
    }

    private static (AppSettings Settings, DateTime Written)? TryLoad(string? file)
    {
        if (file is null)
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(file);
            var settings = JsonSerializer.Deserialize<AppSettings>(stream, JsonOptions);
            return settings is null ? null : (settings.Normalize(), File.GetLastWriteTimeUtc(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static bool TryWrite(string? file, string json)
    {
        if (file is null)
        {
            return false;
        }

        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(temporary, json);
            File.Move(temporary, file, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
            {
                // Preserve the original settings if the replacement or cleanup failed.
            }

            return false;
        }
    }

    private static bool IsSystemDirectory(string directory)
    {
        string[] systemRoots =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetEnvironmentVariable("ProgramW6432") ?? ""
        ];

        foreach (string systemRoot in systemRoots)
        {
            if (systemRoot.Length == 0)
            {
                continue;
            }

            string relative = Path.GetRelativePath(systemRoot, directory);
            if (!Path.IsPathRooted(relative) &&
                relative != ".." &&
                !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
