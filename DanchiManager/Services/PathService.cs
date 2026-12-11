using System.IO;
using System.Text.Json;
using DanchiManager.Models;

namespace DanchiManager.Services;

public static class PathService
{
    public const string DefaultDbFileName = "danchi.db";

    public static string AppDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KINRIN");

    public static string DefaultDbPath => Path.Combine(AppDir, "data", DefaultDbFileName);

    public static string SettingsPath => Path.Combine(AppDir, "danchi.settings.json");

    public static AppSettings LoadSettings()
    {
        Directory.CreateDirectory(AppDir);
        if (!File.Exists(SettingsPath))
            return new AppSettings { DatabasePath = DefaultDbPath };

        try
        {
            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings { DatabasePath = DefaultDbPath };
        }
        catch
        {
            return new AppSettings { DatabasePath = DefaultDbPath };
        }
    }

    public static void SaveSettings(AppSettings settings)
    {
        Directory.CreateDirectory(AppDir);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static string ResolveDbPath(AppSettings settings)
    {
        if (settings.UseCustomPath && !string.IsNullOrWhiteSpace(settings.DatabasePath))
            return settings.DatabasePath;
        return DefaultDbPath;
    }

    /// <summary>
    /// 入力された保存先を DB ファイルのフルパスにする。フォルダ（拡張子なしを含む）なら danchi.db を補う。
    /// 絶対パス（UNC を含む）以外は null。
    /// </summary>
    public static string? TryNormalizeDbPath(string? input)
    {
        var text = (input ?? "").Trim().Trim('"');
        if (text.Length == 0 || !Path.IsPathRooted(text)) return null;
        try
        {
            var full = Path.GetFullPath(text);
            var isFolder = text.EndsWith('\\') || text.EndsWith('/') || Directory.Exists(full) || !Path.HasExtension(full);
            return isFolder ? Path.Combine(full, DefaultDbFileName) : full;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            return null;
        }
    }

    public static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>UNC パス、またはネットワークドライブ上のパスか。</summary>
    public static bool IsNetworkPath(string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(root)) return false;
            if (root.StartsWith(@"\\", StringComparison.Ordinal)) return true;
            return new DriveInfo(root).DriveType == DriveType.Network;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            return false;
        }
    }
}