using System.Windows;
using NoteManager.Services;

namespace NoteManager;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settings = SettingsService.Load();

        // 先创建并注册主窗口：ShutdownMode=OnMainWindowClose 时，
        // 若 MainWindow 为 null，登录窗口一旦关闭就会被判定为“所有窗口已关闭”
        // 而触发整个应用退出（表现为登录后界面消失）。
        var main = new MainWindow(settings);
        MainWindow = main;

        // 已设置密码则先通过登录窗口
        if (settings.HasPassword)
        {
            var login = new LoginWindow(settings);
            if (login.ShowDialog() != true)
            {
                Shutdown();
                return;
            }
        }

        main.Show();
    }
}
