using System.IO;
using DanchiManager.Models;
using DanchiManager.ViewModels;
using Microsoft.Data.Sqlite;

namespace DanchiManager.Services;

/// <summary>DB の保存先を決める。起動時の確認と、画面からの変更の両方を担当する。</summary>
public static class DatabaseLocationService
{
    /// <summary>設定された保存先を開く。開けなければ保存先の選択ダイアログを出す。キャンセル時は null。</summary>
    public static DatabaseService? OpenAtStartup(AppSettings settings, IDialogService dialogs)
    {
        var path = PathService.ResolveDbPath(settings);
        string? problem;
        if (settings.UseCustomPath && !File.Exists(path))
        {
            problem = "設定された保存先にデータベースが見つかりません。";
        }
        else
        {
            try
            {
                return DatabaseService.Open(path);
            }
            catch (Exception ex) when (IsOpenError(ex))
            {
                problem = $"データベースを開けませんでした。\n{ex.Message}";
            }
        }
        return Choose(null, settings, dialogs, problem, path);
    }

    /// <summary>保存先を選び直して開く。変更しない場合は null。</summary>
    public static DatabaseService? Relocate(DatabaseService current, AppSettings settings, IDialogService dialogs) =>
        Choose(current, settings, dialogs, null, current.FilePath);

    static DatabaseService? Choose(
        DatabaseService? current, AppSettings settings, IDialogService dialogs, string? problem, string initialPath)
    {
        while (true)
        {
            var vm = new DatabaseLocationViewModel(dialogs, initialPath, current?.FilePath, problem);
            if (dialogs.ShowDatabaseLocation(vm) != true || vm.ResolvedPath is not { } path) return null;
            if (current is not null && PathService.SamePath(path, current.FilePath)) return null;

            DatabaseService? opened = null;
            try
            {
                if (vm.ShouldCopy && current is not null) CopyCurrent(current, path);
                opened = DatabaseService.Open(path);
                Remember(settings, path);
                return opened;
            }
            catch (Exception ex) when (IsOpenError(ex))
            {
                opened?.Dispose();
                problem = $"この保存先は使用できませんでした。\n{ex.Message}";
                initialPath = path;
            }
        }
    }

    // コピー途中で失敗したファイルを残さない（コピー先は存在しないことを確認済み）
    static void CopyCurrent(DatabaseService current, string destination)
    {
        try
        {
            current.BackupTo(destination);
        }
        catch
        {
            TryDelete(destination);
            throw;
        }
    }

    static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // 削除できなければそのまま残す
        }
        catch (UnauthorizedAccessException)
        {
            // 同上
        }
    }

    static void Remember(AppSettings settings, string path)
    {
        settings.DatabasePath = path;
        settings.UseCustomPath = !PathService.SamePath(path, PathService.DefaultDbPath);
        PathService.SaveSettings(settings);
    }

    static bool IsOpenError(Exception ex) => ex is IOException or UnauthorizedAccessException or SqliteException;
}