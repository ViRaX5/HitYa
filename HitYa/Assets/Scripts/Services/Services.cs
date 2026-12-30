// Services.cs: where every script finds the services
public static class Services
{
    public static ISaveService Save { get; set; }
    public static ISettingsService Settings { get; set; }
    public static IConfigService Config { get; set; }
    public static ICoinService Coins { get; set; }
    public static IGemService Gems { get; set; }

    public static IAnalyticsService Analytics { get; set; }
    public static IAdsService Ads { get; set; }
    public static IHapticService Haptics { get; set; }
    public static INotificationService Notifications { get; set; }
}

