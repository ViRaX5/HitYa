using UnityEngine;

// Our own "Want a reminder?" question on the Round Over screen. Android's permission dialog opens only after YES.
public class ReminderPrompt : MonoBehaviour
{
    private const int DaysUntilNextAsk = 3;

    [SerializeField] GameObject panel;       // the ReminderPanel, hidden at the start

    // RoundOver calls it after the run's coins are added
    public void ShowIfNeeded()
    {
        if (Services.Notifications == null || Services.Settings == null) return;
        if (Services.Settings.RemindersOn && Services.Notifications.Allowed) return;
        if (CoinService.Today < Services.Settings.ReminderAskDay) return;
        if (!Services.Notifications.CanAsk) return;

        panel.SetActive(true);
    }

    public async void Yes()                  // YES button: On Click → ReminderPrompt.Yes
    {
        Services.Haptics?.Play(Haptic.Tick);
        AskAgainLater();                     // used only if the player says no to Android's dialog
        panel.SetActive(false);
        Services.Settings.RemindersOn = await Services.Notifications.AskPermissionAsync();
    }

    public void NotNow()                     // NOT NOW button: On Click → ReminderPrompt.NotNow
    {
        Services.Haptics?.Play(Haptic.Tick);
        AskAgainLater();
        panel.SetActive(false);
    }

    private void AskAgainLater()
    {
        Services.Settings.ReminderAskDay = CoinService.Today + DaysUntilNextAsk;
    }
}
