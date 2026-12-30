// SettingsMenu.cs (Assets/Scripts/Game): opens and closes the settings panel in the Home screen, shows the account state and logs out
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UnityConsent;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;       // the SettingsPanel, hidden at the start
    [SerializeField] TextMeshProUGUI playerIdText;   // the PlayerId text at the bottom left of the window
    [SerializeField] Button linkButton;      // Link Your Account, not clickable once the account is linked
    [SerializeField] TextMeshProUGUI linkText;       // the label of the Link Your Account button
    [SerializeField] TextMeshProUGUI usernameText;   // "Signed in as ..." under the button, empty until linked
    [SerializeField] GameObject logoutButton;        // Log Out, shown only when the account is linked
    [SerializeField] TextMeshProUGUI logoutText;     // the label of the Log Out button
    [SerializeField] Toggle hapticsToggle;           // the Haptics toggle
    [SerializeField] TextMeshProUGUI hapticsText;    // ON / OFF on the Haptics toggle
    [SerializeField] Toggle consentToggle;           // the Share Data toggle
    [SerializeField] TextMeshProUGUI consentText;    // ON / OFF on the Share Data toggle
    [SerializeField] Toggle remindersToggle;         // the Reminders toggle
    [SerializeField] TextMeshProUGUI remindersText;  // ON / OFF on the Reminders toggle

    private bool confirming;                 // the first tap on Log Out asks "SURE?", the second logs out
    private bool busy;                       // ignores taps while logging out

    public void Open()                       // Gear button: On Click → SettingsMenu.Open
    {
        Services.Haptics?.Play(Haptic.Tick);
        RefreshAccount();
        RefreshToggles();
        panel.SetActive(true);
    }

    public void Close()                      // Close button and the dimmed area: On Click → SettingsMenu.Close
    {
        Services.Haptics?.Play(Haptic.Tick);
        panel.SetActive(false);
    }

    // Replay Tutorial button: On Click → SettingsMenu.ReplayTutorial
    // Runs the guided tutorial as a practice run (no coins, no Round Over) and logs an analytics event.
    public void ReplayTutorial()
    {
        if (busy) return;
        Services.Haptics?.Play(Haptic.Tick);
        int coinsBalance = GameSystems.Coins != null ? GameSystems.Coins.Balance : 0;
        Services.Analytics?.TutorialReplayed("settings", coinsBalance);
        ScreenFlow.CurrentLevelIndex = 1;
        ScreenFlow.IsTutorialRun = true;
        ScreenFlow.IsTutorialReplay = true;
        SceneManager.LoadScene("Level");
    }

    // The player signed in now (anonymous or account), and whether it already has a username.
    private void RefreshAccount()
    {
        bool signedIn = UnityServices.State == ServicesInitializationState.Initialized
                        && AuthenticationService.Instance.IsSignedIn;
        string username = signedIn ? AuthenticationService.Instance.PlayerInfo?.Username : null;
        bool linked = !string.IsNullOrEmpty(username);

        playerIdText.SetText(signedIn ? "Player ID: " + AuthenticationService.Instance.PlayerId : "Player ID: offline");
        linkButton.interactable = !linked;
        linkText.SetText(linked ? "ACCOUNT LINKED" : "LINK YOUR ACCOUNT");
        usernameText.SetText(linked ? "Signed in as " + username : "");
        logoutButton.SetActive(linked);
        confirming = false;
        logoutText.SetText("LOG OUT");
    }

    // Log Out button: On Click → SettingsMenu.LogOut
    // Uploads the progress, forgets the account on this phone and starts a new guest. The account's save stays in the cloud.
    public async void LogOut()
    {
        if (busy) return;
        Services.Haptics?.Play(Haptic.Tick);
        if (!confirming)
        {
            confirming = true;
            logoutText.SetText("SURE?");
            return;
        }

        busy = true;
        usernameText.SetText("Saving your progress...");
        await Services.Save.PushAsync();
        if (Services.Save.HasUnsavedChanges)
        {
            usernameText.SetText("Connect to the internet to save your progress before logging out.");
            busy = false;
            confirming = false;
            logoutText.SetText("LOG OUT");
            return;
        }

        // clearCredentials: true forgets the account, so the next sign-in creates a new guest player
        AuthenticationService.Instance.SignOut(true);
        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (RequestFailedException e)
        {
            GameLog.LogWarning("[Account] Guest sign-in after log out failed: " + e.Message);
        }
        await Services.Save.LoadForSwitchedAccountAsync();   // the new guest has no cloud save: start clean
        AudioListener.pause = !Services.Settings.SoundOn;
        busy = false;
        ScreenFlow.PromptTutorialOnHome = true;              // ask the new guest on Home if they want the tutorial
        SceneManager.LoadScene("Home");                      // reopen Home with the guest's coins and bats
    }

    // Show the saved Haptics, Share Data and Reminders settings without triggering the change events
    private void RefreshToggles()
    {
        hapticsToggle.SetIsOnWithoutNotify(Services.Settings.HapticsOn);
        hapticsText.SetText(Services.Settings.HapticsOn ? "ON" : "OFF");
        consentToggle.SetIsOnWithoutNotify(Services.Settings.AnalyticsConsent);
        consentText.SetText(Services.Settings.AnalyticsConsent ? "ON" : "OFF");
        bool reminders = Services.Settings.RemindersOn && Services.Notifications.Allowed;
        remindersToggle.SetIsOnWithoutNotify(reminders);
        remindersText.SetText(reminders ? "ON" : "OFF");
    }

    // Back from the phone's settings: the player may have allowed or blocked notifications there
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && panel.activeSelf) RefreshToggles();
    }

    // Reminders toggle: On Value Changed (Boolean) → SettingsMenu.SetReminders (Dynamic bool)
    public async void SetReminders(bool isOn)
    {
        Services.Haptics?.Play(Haptic.Tick);
        if (!isOn)
        {
            Services.Settings.RemindersOn = false;
            Services.Settings.ReminderAskDay = int.MaxValue;   // turned off by hand: Round Over never asks again
        }
        else if (Services.Notifications.CanAsk)
        {
            Services.Settings.RemindersOn = await Services.Notifications.AskPermissionAsync();
        }
        else
        {
            Services.Settings.RemindersOn = true;              // starts working once the player allows it on the phone
            Services.Notifications.OpenPhoneSettings();
        }
        RefreshToggles();
    }

    public void SetHaptics(bool isOn)        // Haptics toggle: On Value Changed (Boolean) → SettingsMenu.SetHaptics (Dynamic bool)
    {
        Services.Settings.HapticsOn = isOn;
        RefreshToggles();
        if (isOn) Services.Haptics?.Play(Haptic.Tick);
        else Services.Haptics?.Stop();
    }

    public void ConsentButton(bool granting) // Share Data toggle: On Value Changed (Boolean) → SettingsMenu.ConsentButton (Dynamic bool)
    {
        Services.Haptics?.Play(Haptic.Tick);
        ConsentState s = EndUserConsent.GetConsentState();
        s.AnalyticsIntent = granting ? ConsentStatus.Granted : ConsentStatus.Denied;

        // Apply the new consent state first (deny before requesting deletion, per GDPR / Slide 20).
        EndUserConsent.SetConsentState(s);
        Services.Settings.AnalyticsConsent = granting;   // saved, so Bootstrap uses it on the next launch
        RefreshToggles();

        if (!granting)
        {
            Services.Analytics?.RequestDataDeletion();
        }
    }
}
