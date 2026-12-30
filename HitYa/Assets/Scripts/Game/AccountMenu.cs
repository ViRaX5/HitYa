// AccountMenu.cs (Assets/Scripts/Game): the account panel of the Home screen, register or sign in with a username and password
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AccountMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;       // the AccountPanel, hidden at the start
    [SerializeField] SettingsMenu settingsMenu;      // hidden while this panel is open, shows the new Player ID after
    [SerializeField] TextMeshProUGUI titleText;      // REGISTER or SIGN IN
    [SerializeField] TextMeshProUGUI confirmText;    // the label of the green button
    [SerializeField] TextMeshProUGUI switchText;     // the small label under the green button
    [SerializeField] TMP_InputField usernameInput;
    [SerializeField] TMP_InputField passwordInput;   // Content Type: Password
    [SerializeField] TextMeshProUGUI statusText;     // shows the result or what is wrong with the input

    private bool registering = true;         // Register mode, or Sign In mode
    private bool busy;                       // ignores taps while a request is on its way

    // Link Your Account button in Settings: On Click → AccountMenu.Open
    public void Open()
    {
        settingsMenu.Close();
        SetMode(true);
        panel.SetActive(true);
    }

    public void Close()                      // X button and the dimmed area: On Click → AccountMenu.Close
    {
        panel.SetActive(false);
        settingsMenu.Open();
    }

    public void SwitchMode()                 // the small label: On Click → AccountMenu.SwitchMode
    {
        Services.Haptics?.Play(Haptic.Tick);
        SetMode(!registering);
    }

    public void Confirm()                    // the green button: On Click → AccountMenu.Confirm
    {
        Services.Haptics?.Play(Haptic.Tick);
        if (registering) Register();
        else SignIn();
    }

    private void SetMode(bool register)
    {
        registering = register;
        titleText.SetText(register ? "REGISTER" : "SIGN IN");
        confirmText.SetText(register ? "REGISTER" : "SIGN IN");
        switchText.SetText(register ? "Already have an account?" : "Don't have an account?");
        passwordInput.text = "";
        statusText.SetText(register ? "" : "Signing in loads your account and replaces the progress on this phone.");
    }

    // Adds a username and password to the player who is signed in now, so the Player ID and its save stay the same.
    private async void Register()
    {
        if (busy || !CheckInput(out string username, out string password)) return;

        busy = true;
        statusText.SetText("Linking...");
        if (!await Connect())
        {
            statusText.SetText("You're offline. Try again when you're connected.");
            busy = false;
            return;
        }
        try
        {
            await AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);
            statusText.SetText("Account linked. Sign in as " + username + " to get your progress back.");
        }
        catch (RequestFailedException e)
        {
            GameLog.LogWarning("[Account] Register failed: " + e.Message);
            statusText.SetText("Couldn't link. The username may be taken, or this player already has one.");
        }
        busy = false;
    }

    // Switches from the anonymous player of this install to the player of the account.
    private async void SignIn()
    {
        if (busy || !CheckInput(out string username, out string password)) return;

        busy = true;
        statusText.SetText("Signing in...");
        if (!await Connect())
        {
            statusText.SetText("You're offline. Try again when you're connected.");
            busy = false;
            return;
        }
        try
        {
            // Bootstrap already signed in an anonymous player. Sign it out first, or the sign-in is refused.
            if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut();
            await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);
            await Services.Save.LoadForSwitchedAccountAsync();   // the account's cloud save replaces the save on this phone
            AudioListener.pause = !Services.Settings.SoundOn;    // the account's own sound setting, as Bootstrap does
            busy = false;
            ScreenFlow.PromptTutorialOnHome = true;              // prompt if this account hasn't completed the tutorial yet
            SceneManager.LoadScene("Home");                      // reopen Home so coins and bats show the account's progress
            return;
        }
        catch (RequestFailedException e)
        {
            GameLog.LogWarning("[Account] Sign-in failed: " + e.Message);
            statusText.SetText("Wrong username or password, or you're offline.");
            await SignInAnonymouslyAgain();
        }
        busy = false;
    }

    // A failed sign-in leaves no player signed in. The anonymous session is still on the phone, so this brings it back.
    private async Task SignInAnonymouslyAgain()
    {
        try
        {
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (RequestFailedException e)
        {
            GameLog.LogWarning("[Account] Anonymous sign-in failed: " + e.Message);
        }
    }

    // If the game started offline, tries to connect again with the environment Bootstrap chose.
    private static async Task<bool> Connect()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn)
            return true;
        return await BackendInit.InitializeAsync(BackendInit.Environment);
    }

    // Unity's rules: username 3-20 letters, digits or . - @ _, password 8-30 with an uppercase letter, a lowercase letter, a digit and a symbol
    private bool CheckInput(out string username, out string password)
    {
        username = usernameInput.text.Trim();
        password = passwordInput.text;

        if (!Regex.IsMatch(username, @"^[A-Za-z0-9.\-@_]{3,20}$"))
        {
            statusText.SetText("Username: 3-20 letters, digits or . - @ _");
            return false;
        }

        bool upper = false, lower = false, digit = false, symbol = false;
        foreach (char c in password)
        {
            if (char.IsUpper(c)) upper = true;
            else if (char.IsLower(c)) lower = true;
            else if (char.IsDigit(c)) digit = true;
            else symbol = true;
        }
        if (password.Length < 8 || password.Length > 30 || !(upper && lower && digit && symbol))
        {
            statusText.SetText("Password: 8-30 characters with an uppercase letter, a lowercase letter, a digit and a symbol");
            return false;
        }
        return true;
    }
}
