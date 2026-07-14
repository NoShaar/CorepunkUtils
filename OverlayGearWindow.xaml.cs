using System;
using System.Windows;

namespace CorepunkNavigator;

public partial class OverlayGearWindow : Window
{
    private const double Gap = -2;
    private readonly Action _openSettings;
    private readonly Action _toggleEditMode;

    public OverlayGearWindow(Action openSettings, Action toggleEditMode)
    {
        _openSettings = openSettings;
        _toggleEditMode = toggleEditMode;
        InitializeComponent();
    }

    public void UpdateLockState(bool locked)
    {
        EditIcon.Text = locked ? "✎" : "✓";
        EditButton.ToolTip = locked
            ? "Ativar modo de edição"
            : "Concluir e bloquear minimapa";
    }

    public void ShowFor(OverlayWindow overlay)
    {
        if (Owner is null)
        {
            Owner = overlay;
        }

        UpdatePosition(overlay);

        if (!IsVisible)
        {
            Show();
        }
    }

    public void HideButton()
    {
        if (IsVisible)
        {
            Hide();
        }
    }

    public void UpdatePosition(OverlayWindow overlay)
    {
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;

        var maximumOverlayLeft = Math.Max(
            virtualLeft,
            virtualRight - overlay.Width - Width - Gap);

        if (overlay.Left > maximumOverlayLeft)
        {
            overlay.Left = maximumOverlayLeft;
        }

        Left = overlay.Left + overlay.Width + Gap;
        Top = Math.Clamp(
            overlay.Top + 4,
            virtualTop,
            Math.Max(virtualTop, virtualBottom - Height));
    }

    private void GearButton_Click(object sender, RoutedEventArgs e)
    {
        _openSettings();
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        _toggleEditMode();
    }
}
