using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CorepunkNavigator.Interop;
using CorepunkNavigator.Models;
using CorepunkNavigator.Services;

namespace CorepunkNavigator;

public partial class MainWindow : Window
{
    private const int EditHotkeyId = 0xC041;
    private const int ToggleOverlayHotkeyId = 0xC042;
    private const uint VirtualKeyTab = 0x09;
    private const uint VirtualKeyCapsLock = 0x14;
    private const int FocusLossSamplesRequired = 3;

    private readonly SettingsService _settingsService;
    private readonly AppSettings _settings;
    private readonly OverlayWindow _overlayWindow;
    private readonly OverlayGearWindow _gearWindow;
    private readonly TrayIconService _trayIcon;
    private readonly DispatcherTimer _gameMonitorTimer;
    private HwndSource? _windowSource;
    private bool _uiReady;
    private bool _isExiting;
    private bool _corepunkDetected;
    private bool _corepunkFocused;
    private int _focusLossSamples;

    public MainWindow()
    {
        InitializeComponent();

        _settingsService = new SettingsService();
        _settings = _settingsService.Load();
        _overlayWindow = new OverlayWindow(_settings, _settingsService);
        _gearWindow = new OverlayGearWindow(ShowSettings, ToggleEditMode);
        _gearWindow.UpdateLockState(_overlayWindow.IsLocked);
        _overlayWindow.LockStateChanged += OverlayWindow_LockStateChanged;
        _overlayWindow.VisibilityStateChanged += OverlayWindow_VisibilityStateChanged;
        _overlayWindow.LocationChanged += OverlayWindow_GeometryChanged;
        _overlayWindow.SizeChanged += OverlayWindow_GeometryChanged;

        _trayIcon = new TrayIconService(
            ShowSettings,
            ToggleOverlay,
            ExitApplication);

        LoadSettingsIntoUi();
        _uiReady = true;

        SourceInitialized += MainWindow_SourceInitialized;
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;

        _gameMonitorTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _gameMonitorTimer.Tick += GameMonitorTimer_Tick;
        _gameMonitorTimer.Start();

        UpdateGameState();
        ApplyOverlayVisibility();
        UpdateButtons();

        if (!_settings.HasCompletedFirstRun)
        {
            _settings.HasCompletedFirstRun = true;
            _settingsService.Save(_settings);
            Dispatcher.BeginInvoke(
                DispatcherPriority.ApplicationIdle,
                new Action(ShowSettings));
        }
    }

    private void LoadSettingsIntoUi()
    {
        AutoShowCheckBox.IsChecked = _settings.AutoShowWithCorepunk;
        BossesCheckBox.IsChecked = _settings.ShowBosses;
        ShopsCheckBox.IsChecked = _settings.ShowShops;
        ExtractionCheckBox.IsChecked = _settings.ShowExtractionPoints;
        ChestsCheckBox.IsChecked = _settings.ShowChests;
        SizeSlider.Value = _settings.OverlaySize;
        OpacitySlider.Value = _settings.OverlayOpacity;
        UpdateSliderLabels();
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(handle);
        _windowSource?.AddHook(WindowMessageHook);

        NativeMethods.RegisterHotKey(
            handle,
            EditHotkeyId,
            NativeMethods.ControlModifier | NativeMethods.ShiftModifier | NativeMethods.NoRepeatModifier,
            VirtualKeyTab);

        NativeMethods.RegisterHotKey(
            handle,
            ToggleOverlayHotkeyId,
            NativeMethods.ControlModifier | NativeMethods.ShiftModifier | NativeMethods.NoRepeatModifier,
            VirtualKeyCapsLock);
    }

    private nint WindowMessageHook(nint windowHandle, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != NativeMethods.HotkeyMessage)
        {
            return nint.Zero;
        }

        if (wParam.ToInt32() == EditHotkeyId)
        {
            ToggleEditMode();
            handled = true;
        }
        else if (wParam.ToInt32() == ToggleOverlayHotkeyId)
        {
            ToggleOverlay();
            handled = true;
        }

        return nint.Zero;
    }

    private void GameMonitorTimer_Tick(object? sender, EventArgs e)
    {
        var wasDetected = _corepunkDetected;
        var wasFocused = _corepunkFocused;
        UpdateGameState();

        if (_settings.AutoShowWithCorepunk &&
            (wasDetected != _corepunkDetected || wasFocused != _corepunkFocused))
        {
            ApplyOverlayVisibility();
        }
    }

    private void UpdateGameState()
    {
        var corepunkWindow = CorepunkWindowMonitor.FindCorepunkWindow();
        var detectedNow = corepunkWindow != nint.Zero;
        var focusedNow = detectedNow && CorepunkWindowMonitor.IsWindowForeground(corepunkWindow);

        if (focusedNow)
        {
            _focusLossSamples = 0;
            _corepunkDetected = true;
            _corepunkFocused = true;
        }
        else if (_corepunkFocused && ++_focusLossSamples < FocusLossSamplesRequired)
        {
            // Ignora perdas transitórias de foco causadas pela troca de janelas internas do jogo.
        }
        else
        {
            _focusLossSamples = Math.Min(_focusLossSamples, FocusLossSamplesRequired);
            _corepunkDetected = detectedNow;
            _corepunkFocused = false;
        }

        GameStatusText.Text = _corepunkFocused
            ? "Corepunk em foco"
            : _corepunkDetected
                ? "Corepunk em segundo plano"
                : "Corepunk não detectado";

        GameStatusDot.Fill = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(
                _corepunkFocused ? "#69E392" : _corepunkDetected ? "#F2C35B" : "#596579"));
    }

    private void ToggleOverlayButton_Click(object sender, RoutedEventArgs e) => ToggleOverlay();

    private void ToggleLockButton_Click(object sender, RoutedEventArgs e) => ToggleEditMode();

    private void ToggleOverlay()
    {
        _settings.OverlayEnabled = !_settings.OverlayEnabled;
        _settingsService.Save(_settings);
        ApplyOverlayVisibility();
        UpdateButtons();
    }

    private void ToggleEditMode()
    {
        if (!_settings.OverlayEnabled)
        {
            _settings.OverlayEnabled = true;
            _settingsService.Save(_settings);
        }

        if (!_overlayWindow.IsVisible)
        {
            _overlayWindow.ShowOverlay();
        }

        var shouldLock = !_overlayWindow.IsLocked;
        _overlayWindow.SetLocked(shouldLock);

        if (shouldLock)
        {
            CorepunkWindowMonitor.TryFocusCorepunkWindow();
        }

        UpdateButtons();
    }

    private void ApplyOverlayVisibility()
    {
        var editingOverlayIsFocused = !_overlayWindow.IsLocked && _overlayWindow.IsForegroundWindow;
        var focusAllowsOverlay = !_settings.AutoShowWithCorepunk ||
                                 _corepunkFocused ||
                                 editingOverlayIsFocused;
        var shouldShow = _settings.OverlayEnabled && focusAllowsOverlay;

        if (shouldShow)
        {
            _overlayWindow.ShowOverlay();
            _gearWindow.ShowFor(_overlayWindow);
        }
        else
        {
            if (_settings.AutoShowWithCorepunk && !_overlayWindow.IsLocked)
            {
                _overlayWindow.SetLocked(true);
            }

            _overlayWindow.HideOverlay();
            _gearWindow.HideButton();
        }
    }

    private void SettingChanged(object sender, RoutedEventArgs e)
    {
        if (!_uiReady)
        {
            return;
        }

        _settings.AutoShowWithCorepunk = AutoShowCheckBox.IsChecked == true;
        _settings.ShowBosses = BossesCheckBox.IsChecked == true;
        _settings.ShowShops = ShopsCheckBox.IsChecked == true;
        _settings.ShowExtractionPoints = ExtractionCheckBox.IsChecked == true;
        _settings.ShowChests = ChestsCheckBox.IsChecked == true;

        _settingsService.Save(_settings);
        _overlayWindow.ApplyMapSettings();
        ApplyOverlayVisibility();
        UpdateButtons();
    }

    private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_uiReady)
        {
            return;
        }

        _settings.OverlaySize = Math.Round(e.NewValue);
        _overlayWindow.ApplyAppearance();
        _settingsService.Save(_settings);
        UpdateSliderLabels();
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_uiReady)
        {
            return;
        }

        _settings.OverlayOpacity = e.NewValue;
        _overlayWindow.ApplyAppearance();
        _settingsService.Save(_settings);
        UpdateSliderLabels();
    }

    private void UpdateSliderLabels()
    {
        SizeValueText.Text = $"{Math.Round(SizeSlider.Value)} px";
        OpacityValueText.Text = $"{Math.Round(OpacitySlider.Value * 100)}%";
    }

    private void UpdateButtons()
    {
        ToggleOverlayButton.Content = _settings.OverlayEnabled
            ? "DESATIVAR MINIMAPA"
            : "ATIVAR MINIMAPA";

        ToggleLockButton.Content = _overlayWindow.IsLocked
            ? "ENTRAR NO MODO DE EDIÇÃO"
            : "BLOQUEAR E VOLTAR AO JOGO";
    }

    private void OverlayWindow_LockStateChanged(object? sender, EventArgs e)
    {
        _gearWindow.UpdateLockState(_overlayWindow.IsLocked);
        UpdateButtons();
    }

    private void OverlayWindow_VisibilityStateChanged(object? sender, EventArgs e)
    {
        if (_overlayWindow.IsVisible)
        {
            _gearWindow.ShowFor(_overlayWindow);
        }
        else
        {
            _gearWindow.HideButton();
        }

        UpdateButtons();
    }

    private void OverlayWindow_GeometryChanged(object? sender, EventArgs e)
    {
        if (_gearWindow.IsVisible)
        {
            _gearWindow.UpdatePosition(_overlayWindow);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void ExitApplicationButton_Click(object sender, RoutedEventArgs e)
    {
        ExitApplication();
    }

    private void ShowSettings()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _isExiting = true;
        _gearWindow.Close();
        _overlayWindow.AllowClose();
        _overlayWindow.Close();
        Close();
        System.Windows.Application.Current.Shutdown();
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        e.Cancel = true;
        Hide();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _gameMonitorTimer.Stop();
        _trayIcon.Dispose();

        if (_windowSource is not null)
        {
            var handle = new WindowInteropHelper(this).Handle;
            NativeMethods.UnregisterHotKey(handle, EditHotkeyId);
            NativeMethods.UnregisterHotKey(handle, ToggleOverlayHotkeyId);
            _windowSource.RemoveHook(WindowMessageHook);
        }
    }
}
