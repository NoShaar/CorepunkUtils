using System;
using System.Windows;
using System.Windows.Interop;

namespace CorepunkNavigator;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Environment.SetEnvironmentVariable(
            "WEBVIEW2_DEFAULT_BACKGROUND_COLOR",
            "00000000",
            EnvironmentVariableTarget.Process);

        base.OnStartup(e);

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        new WindowInteropHelper(mainWindow).EnsureHandle();
    }
}
