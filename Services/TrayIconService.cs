using System;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace CorepunkNavigator.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Icon _trayIcon;

    public TrayIconService(Action openSettings, Action toggleOverlay, Action exitApplication)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Abrir menu", null, (_, _) => Dispatch(openSettings));
        menu.Items.Add("Mostrar/ocultar minimapa", null, (_, _) => Dispatch(toggleOverlay));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => Dispatch(exitApplication));

        _trayIcon = LoadTrayIcon();

        _notifyIcon = new Forms.NotifyIcon
        {
            Text = "Corepunk Navigator",
            Icon = _trayIcon,
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => Dispatch(openSettings);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _trayIcon.Dispose();
    }

    private static Icon LoadTrayIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/AppIcon.ico"));

        if (resource?.Stream is null)
        {
            return (Icon)SystemIcons.Application.Clone();
        }

        using var icon = new Icon(resource.Stream);
        return (Icon)icon.Clone();
    }

    private static void Dispatch(Action action)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(action);
    }
}
