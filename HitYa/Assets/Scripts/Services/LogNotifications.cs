using System;
using System.Threading.Tasks;

// Editor / non-Android implementation of INotificationService: every reminder step is visible in the Console.
public class LogNotifications : INotificationService
{
    private readonly int testSeconds;

    public LogNotifications(int testSeconds)
    {
        this.testSeconds = testSeconds;
    }

    public bool Allowed { get; private set; }
    public bool CanAsk => true;

    public Task<bool> AskPermissionAsync()
    {
        GameLog.LogDev("[Reminder] Permission asked: allowed");
        Allowed = true;
        return Task.FromResult(true);
    }

    public void OpenPhoneSettings()
    {
        GameLog.LogDev("[Reminder] Open the phone's notification settings");
    }

    public void ScheduleReminders()
    {
        CancelAll();
        if (!Services.Settings.RemindersOn || !Allowed) return;
        DateTime now = DateTime.Now;
        DateTime first = testSeconds > 0 ? now.AddSeconds(testSeconds) : ReminderTime.After(now, ReminderTime.FirstReminderHours);
        DateTime last = testSeconds > 0 ? now.AddSeconds(testSeconds * 2) : ReminderTime.After(now, ReminderTime.LastReminderHours);
        GameLog.LogDev($"[Reminder] Scheduled for {first} and {last}");
    }

    public void CancelAll()
    {
        GameLog.LogDev("[Reminder] Cancelled");
    }
}
