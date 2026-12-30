#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Threading.Tasks;
using Unity.Notifications.Android;

// Android implementation of INotificationService, with the Mobile Notifications package.
public class AndroidNotifications : INotificationService
{
    private const string ChannelId = "reminders";
    private const string SmallIconId = "icon_0";     // Project Settings → Mobile Notifications → Android
    private readonly int testSeconds;

    // testSeconds above 0 fires the first reminder that many seconds after leaving and the second after twice as many, to test on a phone
    public AndroidNotifications(int testSeconds)
    {
        this.testSeconds = testSeconds;
        // Without a registered channel Android shows nothing. Registering it again on every start is harmless.
        AndroidNotificationCenter.RegisterNotificationChannel(
            new AndroidNotificationChannel(ChannelId, "Reminders", "When your daily gift is ready or the stickman misses a hit", Importance.Default));
    }

    public bool Allowed => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;

    public bool CanAsk
    {
        get
        {
            PermissionStatus status = AndroidNotificationCenter.UserPermissionToPost;
            if (status == PermissionStatus.Allowed || status == PermissionStatus.NotRequested) return true;
            // After the second "Don't allow" Android stops showing the dialog, and this turns false
            return status == PermissionStatus.Denied && AndroidNotificationCenter.ShouldShowPermissionToPostRationale;
        }
    }

    public async Task<bool> AskPermissionAsync()
    {
        var request = new PermissionRequest();
        while (request.Status == PermissionStatus.RequestPending)
        {
            await Task.Yield();              // checks again on the next frame
        }
        return request.Status == PermissionStatus.Allowed;
    }

    public void OpenPhoneSettings()
    {
        AndroidNotificationCenter.OpenNotificationSettings();
    }

    public void ScheduleReminders()
    {
        CancelAll();                         // never stack reminders from earlier exits
        if (!Services.Settings.RemindersOn || !Allowed) return;

        EconomyConfig economy = Services.Config.Economy;
        DateTime now = DateTime.Now;
        Send("Your daily gift is ready",
            economy.dailyGiftGems + " gems and " + economy.dailyGift + " coins are waiting in the Shop",
            testSeconds > 0 ? now.AddSeconds(testSeconds) : ReminderTime.After(now, ReminderTime.FirstReminderHours));
        Send("The stickman is getting too comfortable",
            "Come hit him!",
            testSeconds > 0 ? now.AddSeconds(testSeconds * 2) : ReminderTime.After(now, ReminderTime.LastReminderHours));
    }

    private void Send(string title, string text, DateTime fireTime)
    {
        var reminder = new AndroidNotification
        {
            Title = title,
            Text = text,
            FireTime = fireTime,
            SmallIcon = SmallIconId,
        };
        AndroidNotificationCenter.SendNotification(reminder, ChannelId);
        GameLog.LogDev($"[Reminder] Scheduled for {fireTime}: {title}");
    }

    public void CancelAll()
    {
        AndroidNotificationCenter.CancelAllNotifications();
    }
}
#endif
