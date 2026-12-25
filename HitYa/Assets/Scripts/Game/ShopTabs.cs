using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The BATS and COINS tabs of the Shop. Runs after ShopMenu, which turns the Daily Deal on in its Start.
[DefaultExecutionOrder(100)]
public class ShopTabs : MonoBehaviour
{
    [SerializeField] ShopMenu shopMenu;
    [SerializeField] CoinShopMenu coinShopMenu;
    [SerializeField] GameObject[] batsPage;      // Daily Deal, Bat Scroll View, Selected Bat
    [SerializeField] GameObject coinsPage;
    [SerializeField] Image batsTab;              // On Click () → ShopTabs.ShowBats
    [SerializeField] TMP_Text batsLabel;
    [SerializeField] Image coinsTab;             // On Click () → ShopTabs.ShowCoins
    [SerializeField] TMP_Text coinsLabel;

    // The selected look is the one the BATS tab has in the scene, the other look the COINS tab's
    private Color selectedColor, tabColor, selectedLabelColor, labelColor;
    private Material selectedLabelMaterial, labelMaterial;

    void Start()
    {
        selectedColor = batsTab.color;
        selectedLabelColor = batsLabel.color;
        selectedLabelMaterial = batsLabel.fontSharedMaterial;
        tabColor = coinsTab.color;
        labelColor = coinsLabel.color;
        labelMaterial = coinsLabel.fontSharedMaterial;

        if (ScreenFlow.OpenShopOnCoins) ShowCoinsTab();
        else ShowBatsTab();
    }

    public void ShowBats()                       // BATS tab
    {
        Services.Haptics?.Play(Haptic.Tick);
        ShowBatsTab();
    }

    public void ShowCoins()                      // COINS tab, and the coin and gem "+" buttons on Home
    {
        Services.Haptics?.Play(Haptic.Tick);
        ShowCoinsTab();
    }

    private void ShowBatsTab()
    {
        foreach (GameObject part in batsPage) part.SetActive(true);
        coinsPage.SetActive(false);
        ShowTab(batsTab, batsLabel, true);
        ShowTab(coinsTab, coinsLabel, false);
        shopMenu.Refresh();
    }

    private void ShowCoinsTab()
    {
        foreach (GameObject part in batsPage) part.SetActive(false);
        coinsPage.SetActive(true);
        ShowTab(batsTab, batsLabel, false);
        ShowTab(coinsTab, coinsLabel, true);
        coinShopMenu.Show();
    }

    void ShowTab(Image tab, TMP_Text label, bool selected)
    {
        tab.color = selected ? selectedColor : tabColor;
        label.color = selected ? selectedLabelColor : labelColor;
        label.fontSharedMaterial = selected ? selectedLabelMaterial : labelMaterial;
    }
}
