using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DanchiManager.Services;

namespace DanchiManager.ViewModels;

public partial class DatabaseLocationViewModel : ObservableObject
{
    readonly IDialogService _dialogs;
    readonly string? _currentPath;

    [ObservableProperty] private string _location;
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private bool _canCopy;
    [ObservableProperty] private bool _copyCurrent = true;

    public string Heading { get; }
    public string Notice { get; }
    public string CurrentPath { get; }
    public bool HasNotice => Notice.Length > 0;
    public bool HasCurrentPath => CurrentPath.Length > 0;
    public string? ResolvedPath { get; private set; }
    public bool ShouldCopy => CopyCurrent && CanCopy;

    public event EventHandler<bool>? RequestClose;

    /// <param name="currentPath">いま開いている DB。起動時（開けていない）は null。</param>
    /// <param name="problem">起動時に開けなかった理由。なければ null。</param>
    public DatabaseLocationViewModel(IDialogService dialogs, string initialPath, string? currentPath, string? problem)
    {
        _dialogs = dialogs;
        _currentPath = currentPath;
        _location = initialPath;
        Notice = problem ?? "";
        CurrentPath = currentPath ?? "";
        Heading = problem is null ? "データ保存先の変更" : "データ保存先の確認";
        Refresh();
    }

    partial void OnLocationChanged(string value) => Refresh();

    void Refresh()
    {
        ResolvedPath = PathService.TryNormalizeDbPath(Location);
        if (ResolvedPath is null)
        {
            Status = "保存先は C:\\... または \\\\サーバー\\共有\\... の形式で入力してください。";
            CanCopy = false;
            return;
        }

        var isCurrent = _currentPath is not null && PathService.SamePath(ResolvedPath, _currentPath);
        var exists = File.Exists(ResolvedPath);
        var folderExists = Directory.Exists(Path.GetDirectoryName(ResolvedPath));
        Status = isCurrent ? "現在使用中の保存先です。"
            : exists ? "この場所の既存のデータベースを使用します。"
            : folderExists ? "この場所に新しいデータベースを作成します。"
            : "フォルダを作成して、新しいデータベースを作成します。";
        if (PathService.IsNetworkPath(ResolvedPath))
            Status += "\nネットワーク上の保存先です。複数台で共有できますが、同時に書き込めるのは1台ずつです。";
        CanCopy = _currentPath is not null && !isCurrent && !exists;
    }

    partial void OnCanCopyChanged(bool value) => OnPropertyChanged(nameof(ShouldCopy));

    partial void OnCopyCurrentChanged(bool value) => OnPropertyChanged(nameof(ShouldCopy));

    [RelayCommand]
    private void Browse()
    {
        var picked = _dialogs.PickDbLocation(ResolvedPath);
        if (picked is not null) Location = picked;
    }

    [RelayCommand]
    private void UseDefault() => Location = PathService.DefaultDbPath;

    [RelayCommand]
    private void Ok()
    {
        Refresh();
        if (ResolvedPath is null) return;
        RequestClose?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke(this, false);
}