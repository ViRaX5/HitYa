using System;

// When the return reminders fire: 24 hours and 3 days after the player left, moved out of the night.
public static class ReminderTime
{
    public const int FirstReminderHours = 24;
    public const int LastReminderHours = 72;     // day 3, then no more reminders
    private const int FirstHour = 9;         // 09:00
    private const int LastHour = 22;         // from 22:00 it waits for the next morning

    public static DateTime After(DateTime leftAt, int hoursAway)
    {
        DateTime time = leftAt.AddHours(hoursAway);
        if (time.Hour < FirstHour) return time.Date.AddHours(FirstHour);
        if (time.Hour >= LastHour) return time.Date.AddDays(1).AddHours(FirstHour);
        return time;
    }
}
