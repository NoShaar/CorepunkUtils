using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using CorepunkNavigator.Interop;
using CorepunkNavigator.Models;
using CorepunkNavigator.Services;

namespace CorepunkNavigator;

public partial class OverlayWindow : Window
{
    private readonly AppSettings _settings;
    private readonly SettingsService _settingsService;
    private bool _allowClose;
    private bool _mapReady;
    private bool _initialPositionApplied;

    public OverlayWindow(AppSettings settings, SettingsService settingsService)
    {
        _settings = settings;
        _settingsService = settingsService;

        InitializeComponent();

        MapWebView.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        SourceInitialized += OverlayWindow_SourceInitialized;
        Loaded += OverlayWindow_Loaded;
        LocationChanged += OverlayWindow_GeometryChanged;
        SizeChanged += OverlayWindow_SizeChanged;
        Closing += OverlayWindow_Closing;

        ApplyAppearance();
        UpdateEditChrome();
    }

    public event EventHandler? LockStateChanged;
    public event EventHandler? VisibilityStateChanged;

    public bool IsLocked => _settings.OverlayLocked;

    public bool IsForegroundWindow
    {
        get
        {
            var handle = new WindowInteropHelper(this).Handle;
            return CorepunkWindowMonitor.IsWindowForeground(handle);
        }
    }

    public async void ShowOverlay()
    {
        if (!IsVisible)
        {
            Show();
            VisibilityStateChanged?.Invoke(this, EventArgs.Empty);
        }

        if (!_initialPositionApplied)
        {
            ApplyInitialPosition();
        }

        ApplyAppearance();
        SetLocked(_settings.OverlayLocked, save: false);
        await InvalidateMapAsync();
    }

    public void HideOverlay()
    {
        if (IsVisible)
        {
            Hide();
            VisibilityStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetLocked(bool locked) => SetLocked(locked, save: true);

    public void ApplyAppearance()
    {
        Width = Math.Clamp(_settings.OverlaySize, MinWidth, MaxWidth);
        Height = Width;
        Opacity = Math.Clamp(_settings.OverlayOpacity, 0.45, 1);
    }

    public async void ApplyMapSettings()
    {
        await ApplyMapSettingsAsync();
    }

    public void AllowClose()
    {
        _allowClose = true;
    }

    private async void OverlayWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyInitialPosition();
        await InitializeMapAsync();
    }

    private void OverlayWindow_SourceInitialized(object? sender, EventArgs e)
    {
        NativeMethods.SetOverlayInteraction(this, _settings.OverlayLocked);
    }

    private async Task InitializeMapAsync()
    {
        try
        {
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CorepunkNavigator",
                "WebView2");

            var environment = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: userDataFolder);

            await MapWebView.EnsureCoreWebView2Async(environment);

            var core = MapWebView.CoreWebView2;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsBuiltInErrorPageEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;

            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;

            var assetFolder = Path.Combine(AppContext.BaseDirectory, "Assets", "Map");
            core.SetVirtualHostNameToFolderMapping(
                "corepunk-navigator.invalid",
                assetFolder,
                CoreWebView2HostResourceAccessKind.DenyCors);

            MapWebView.Source = new Uri("https://corepunk-navigator.invalid/index.html");
        }
        catch (Exception exception)
        {
            MapWebView.Visibility = Visibility.Collapsed;
            EditChrome.ToolTip = $"Não foi possível iniciar o mapa: {exception.Message}";
        }
    }

    private void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
    }

    private async void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var document = JsonDocument.Parse(e.WebMessageAsJson);
            if (document.RootElement.TryGetProperty("type", out var type) &&
                type.GetString() == "map-ready")
            {
                _mapReady = true;
                await ApplyMapSettingsAsync();
                await ApplyLockStateToMapAsync();
            }
        }
        catch (JsonException)
        {
            // Mensagens inválidas do conteúdo local são ignoradas.
        }
    }

    private void SetLocked(bool locked, bool save)
    {
        _settings.OverlayLocked = locked;
        UpdateEditChrome();

        if (new WindowInteropHelper(this).Handle != nint.Zero)
        {
            NativeMethods.SetOverlayInteraction(this, locked);
        }

        if (!locked && IsVisible)
        {
            Activate();
        }

        if (save)
        {
            _settingsService.Save(_settings);
        }

        _ = ApplyLockStateToMapAsync();
        LockStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateEditChrome()
    {
        var visibility = _settings.OverlayLocked ? Visibility.Collapsed : Visibility.Visible;
        EditChrome.Visibility = visibility;
        ResizeThumb.Visibility = visibility;
    }

    private async Task ApplyLockStateToMapAsync()
    {
        if (!_mapReady || MapWebView.CoreWebView2 is null)
        {
            return;
        }

        var value = _settings.OverlayLocked ? "true" : "false";
        await MapWebView.ExecuteScriptAsync($"window.corepunkMap?.setLocked({value});");
    }

    private async Task ApplyMapSettingsAsync()
    {
        if (!_mapReady || MapWebView.CoreWebView2 is null)
        {
            return;
        }

        var script = $"window.corepunkMap?.setCategories({{" +
                     $"boss:{ToJavaScriptBoolean(_settings.ShowBosses)}," +
                     $"shop:{ToJavaScriptBoolean(_settings.ShowShops)}," +
                     $"extraction_point:{ToJavaScriptBoolean(_settings.ShowExtractionPoints)}," +
                     $"chest:{ToJavaScriptBoolean(_settings.ShowChests)}" +
                     "});";

        await MapWebView.ExecuteScriptAsync(script);
    }

    private async Task InvalidateMapAsync()
    {
        if (_mapReady && MapWebView.CoreWebView2 is not null)
        {
            await MapWebView.ExecuteScriptAsync("window.corepunkMap?.invalidate();");
        }
    }

    private async void MapWebView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_settings.OverlayLocked ||
            !_mapReady ||
            e.ClickCount < 2 ||
            MapWebView.CoreWebView2 is null ||
            MapWebView.ActualWidth <= 0 ||
            MapWebView.ActualHeight <= 0)
        {
            return;
        }

        var position = e.GetPosition(MapWebView);
        var xRatio = Math.Clamp(position.X / MapWebView.ActualWidth, 0, 1);
        var yRatio = Math.Clamp(position.Y / MapWebView.ActualHeight, 0, 1);
        var xValue = xRatio.ToString("R", CultureInfo.InvariantCulture);
        var yValue = yRatio.ToString("R", CultureInfo.InvariantCulture);

        e.Handled = true;
        await MapWebView.ExecuteScriptAsync(
            $"window.corepunkMap?.setPlayerPositionFromRatio({xValue}, {yValue});");
    }

    private void ApplyInitialPosition()
    {
        if (_initialPositionApplied)
        {
            return;
        }

        var workArea = SystemParameters.WorkArea;
        Left = _settings.OverlayLeft ?? Math.Max(workArea.Left + 16, workArea.Right - Width - 28);
        Top = _settings.OverlayTop ?? workArea.Top + 28;
        EnsureOnScreen();
        _initialPositionApplied = true;
    }

    private void EnsureOnScreen()
    {
        var area = SystemParameters.WorkArea;
        Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }

    private void OverlayWindow_GeometryChanged(object? sender, EventArgs e)
    {
        if (!_initialPositionApplied)
        {
            return;
        }

        _settings.OverlayLeft = Left;
        _settings.OverlayTop = Top;
        _settingsService.Save(_settings);
    }

    private async void OverlayWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_initialPositionApplied)
        {
            _settings.OverlaySize = Width;
            _settingsService.Save(_settings);
        }

        await InvalidateMapAsync();
    }

    private void EditChrome_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_settings.OverlayLocked && e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void ResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_settings.OverlayLocked)
        {
            return;
        }

        var delta = Math.Max(e.HorizontalChange, e.VerticalChange);
        var newSize = Math.Clamp(Width + delta, MinWidth, MaxWidth);
        Width = newSize;
        Height = newSize;
        _settings.OverlaySize = newSize;
        _settingsService.Save(_settings);
    }

    private void LockButton_Click(object sender, RoutedEventArgs e)
    {
        SetLocked(true);
        CorepunkWindowMonitor.TryFocusCorepunkWindow();
    }

    private void OverlayWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideOverlay();
        }
    }

    private static string ToJavaScriptBoolean(bool value) => value ? "true" : "false";
}
