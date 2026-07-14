namespace CorepunkNavigator.Models;

public sealed class AppSettings
{
    public bool HasCompletedFirstRun { get; set; }
    public bool OverlayEnabled { get; set; }
    public bool AutoShowWithCorepunk { get; set; }
    public bool OverlayLocked { get; set; } = true;
    public double OverlayOpacity { get; set; } = 0.94;
    public double OverlaySize { get; set; } = 430;
    public double? OverlayLeft { get; set; }
    public double? OverlayTop { get; set; }
    public bool ShowBosses { get; set; } = true;
    public bool ShowShops { get; set; } = true;
    public bool ShowExtractionPoints { get; set; } = true;
    public bool ShowChests { get; set; }
}
