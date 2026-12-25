using System.Threading.Tasks;

// The return reminders. Screens and Bootstrap use this, never AndroidNotificationCenter directly.
public interface INotificationService
{
    bool Allowed { get; }                    // the phone lets the game show notifications
    bool CanAsk { get; }                     // false once the player blocked them: only the phone's settings can turn them on
    Task<bool> AskPermissionAsync();         // Android 13+ shows the system dialog, older phones are allowed at once
    void OpenPhoneSettings();                // the game's page in the phone's notification settings
    void ScheduleReminders();                // when the player leaves: replaces the old reminders with new ones
    void CancelAll();                        // when the player is back
}
