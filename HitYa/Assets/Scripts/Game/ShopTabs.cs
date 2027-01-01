using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The BATS, SKINS, BOUNCE and COINS tabs of the Shop. Runs after ShopMenu, which turns the Daily Deal on in its Start.
[DefaultExecutionOrder(100)]
public class ShopTabs : MonoBehaviour
{
    [SerializeField] ShopMenu shopMenu;
    [SerializeField] SkinShopMenu skinShopMenu;
    [SerializeField] BounceShopMenu bounceShopMenu;
    [SerializeField] CoinShopMenu coinShopMenu;
    [SerializeField] GameObject[] batsPage;      // Daily Deal, Bat Scroll View, Selected Bat
    [SerializeField] GameObject[] skinsPage;     // Skin Preview, Skin Scroll View, Selected Skin
    [SerializeField] GameObject[] bouncePage;    // First Bounce, Bounce Scroll View, Selected Bounce
    [SerializeField] GameObject coinsPage;
    [SerializeField] Image batsTab;              // On Click () → ShopTabs.ShowBats
    [SerializeField] TMP_Text batsLabel;
    [SerializeField] Image skinsTab;             // On Click () → ShopTabs.ShowSkins
    [SerializeField] TMP_Text skinsLabel;
    [SerializeField] Image bounceTab;            // On Click () → ShopTabs.ShowBounce
    [SerializeField] TMP_Text bounceLabel;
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

    public void ShowSkins()                      // SKINS tab
    {
        Services.Haptics?.Play(Haptic.Tick);
        ShowSkinsTab();
    }

    public void ShowBounce()                     // BOUNCE tab
    {
        Services.Haptics?.Play(Haptic.Tick);
        ShowBounceTab();
    }

    public void ShowCoins()                      // COINS tab, and the coin and gem "+" buttons on Home
    {
        Services.Haptics?.Play(Haptic.Tick);
        ShowCoinsTab();
    }

    private void ShowBatsTab()
    {
        ShowPage(batsPage, true);
        ShowPage(skinsPage, false);
        ShowPage(bouncePage, false);
        coinsPage.SetActive(false);
        ShowTab(batsTab, batsLabel, true);
        ShowTab(skinsTab, skinsLabel, false);
        ShowTab(bounceTab, bounceLabel, false);
        ShowTab(coinsTab, coinsLabel, false);
        shopMenu.Refresh();
    }

    private void ShowSkinsTab()
    {
        ShowPage(batsPage, false);
        ShowPage(skinsPage, true);
        ShowPage(bouncePage, false);
        coinsPage.SetActive(false);
        ShowTab(batsTab, batsLabel, false);
        ShowTab(skinsTab, skinsLabel, true);
        ShowTab(bounceTab, bounceLabel, false);
        ShowTab(coinsTab, coinsLabel, false);
        skinShopMenu.Show();
    }

    private void ShowBounceTab()
    {
        ShowPage(batsPage, false);
        ShowPage(skinsPage, false);
        ShowPage(bouncePage, true);
        coinsPage.SetActive(false);
        ShowTab(batsTab, batsLabel, false);
        ShowTab(skinsTab, skinsLabel, false);
        ShowTab(bounceTab, bounceLabel, true);
        ShowTab(coinsTab, coinsLabel, false);
        bounceShopMenu.Show();
    }

    private void ShowCoinsTab()
    {
        ShowPage(batsPage, false);
        ShowPage(skinsPage, false);
        ShowPage(bouncePage, false);
        coinsPage.SetActive(true);
        ShowTab(batsTab, batsLabel, false);
        ShowTab(skinsTab, skinsLabel, false);
        ShowTab(bounceTab, bounceLabel, false);
        ShowTab(coinsTab, coinsLabel, true);
        coinShopMenu.Show();
    }

    void ShowPage(GameObject[] page, bool visible)
    {
        foreach (GameObject part in page) part.SetActive(visible);
    }

    void ShowTab(Image tab, TMP_Text label, bool selected)
    {
        tab.color = selected ? selectedColor : tabColor;
        label.color = selected ? selectedLabelColor : labelColor;
        label.fontSharedMaterial = selected ? selectedLabelMaterial : labelMaterial;
    }
}
