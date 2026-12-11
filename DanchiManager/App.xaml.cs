using System.Windows;
using DanchiManager.Services;
using DanchiManager.ViewModels;

namespace DanchiManager;

public partial class App
{
    MainViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 保存先の選択ダイアログを閉じた時点でアプリが終了しないよう、メイン画面を出すまで明示終了にする
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var dialogs = new DialogService();
        var db = DatabaseLocationService.OpenAtStartup(PathService.LoadSettings(), dialogs);
        if (db is null)
        {
            Shutdown();
            return;
        }
        var vm = _viewModel = new MainViewModel(db, dialogs);
        var win = new MainWindow { DataContext = vm };
        dialogs.Owner = win;
        MainWindow = win;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        win.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _viewModel?.Dispose();
        base.OnExit(e);
    }
}
