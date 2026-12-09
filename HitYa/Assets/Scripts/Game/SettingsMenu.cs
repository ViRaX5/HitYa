// SettingsMenu.cs (Assets/Scripts/Game): opens and closes the settings panel in the Home screen and shows the account state
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;       // the SettingsPanel, hidden at the start
    [SerializeField] TextMeshProUGUI playerIdText;   // the PlayerId text at the bottom left of the window
    [SerializeField] Button linkButton;      // Link Your Account, not clickable once the account is linked
    [SerializeField] TextMeshProUGUI linkText;       // the label of the Link Your Account button
    [SerializeField] TextMeshProUGUI usernameText;   // "Signed in as ..." under the button, empty until linked

    public void Open()                       // Gear button: On Click → SettingsMenu.Open
    {
        RefreshAccount();
        panel.SetActive(true);
    }

    public void Close() => panel.SetActive(false);   // Close button and the dimmed area: On Click → SettingsMenu.Close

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
    }
}
