using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The COINS tab of the Shop: gem packs for real money (shown only), the optional ad and the coin packs bought with gems.
public class CoinShopMenu : MonoBehaviour
{
    [SerializeField] TMP_Text coinBalanceLabel;
    [SerializeField] TMP_Text gemBalanceLabel;

    [Header("Daily Gift banner")]
    [SerializeField] Button dailyGiftButton;            // On Click () → CoinShopMenu.ClaimDailyGift
    [SerializeField] Image dailyGiftFace;
    [SerializeField] TMP_Text dailyGiftLabel;
    [SerializeField] TMP_Text dailyGiftButtonLabel;

    [Header("Gem Packs, real money (not connected yet)")]
    [SerializeField] Button[] gemPackButtons;           // size 4, never pressable until a store is connected
    [SerializeField] TMP_Text[] gemPackAmountLabels;
    [SerializeField] GameObject[] gemPackBonusBadges;
    [SerializeField] TMP_Text[] gemPackBonusLabels;
    [SerializeField] TMP_Text[] gemPackPriceLabels;

    [Header("Ad")]
    [SerializeField] Button adButton;                   // On Click () → CoinShopMenu.WatchAd
    [SerializeField] Image adFace;
    [SerializeField] TMP_Text adRewardLabel;
    [SerializeField] TMP_Text adButtonLabel;

    [Header("Coin Packs, bought with gems")]
    [SerializeField] Button[] coinPackButtons;          // size 4, On Click () → CoinShopMenu.BuyCoinPack, pack number
    [SerializeField] Image[] coinPackPriceFaces;
    [SerializeField] TMP_Text[] coinPackAmountLabels;
    [SerializeField] TMP_Text[] coinPackPriceLabels;

    private static readonly Color32 readyColor = new Color32(101, 203, 18, 255);
    private static readonly Color32 lockedColor = new Color32(164, 169, 188, 255);

    void Start() => Show();

    void OnEnable()
    {
        if (Services.Ads != null)
        {
            Services.Ads.ReadyChanged += Show;
        }
    }

    void OnDisable()
    {
        if (Services.Ads != null)
        {
            Services.Ads.ReadyChanged -= Show;
        }
    }

    public void ClaimDailyGift()             // daily gift banner, once a day
    {
        if (Services.Gems != null && Services.Gems.TryClaimDailyGift())
        {
            _ = Services.Save.PushAsync();
            EconomyConfig economy = Services.Config?.Economy;
            Services.Analytics?.DailyGiftClaimed(
                economy?.dailyGiftGems ?? 0,
                economy?.dailyGift ?? 0,
                Services.Gems.Balance,
                Services.Coins?.Balance ?? 0);
            Services.Haptics?.Play(Haptic.DoubleClick);
        }
        Show();
    }

    public void WatchAd()                    // ad button
    {
        if (Services.Ads == null || !Services.Ads.IsRewardedReady) return;
        if (Services.Coins == null || Services.Coins.AdRewardsLeftToday <= 0) return;

        // Disable immediately on tap; reward is paid only inside GiveAdReward when the SDK confirms completion.
        adButton.interactable = false;
        adFace.color = lockedColor;
        adButtonLabel.text = "NO AD READY";
        Services.Ads.ShowRewarded(GiveAdReward);
    }

    private void GiveAdReward()
    {
        if (Services.Coins != null && Services.Coins.TryClaimAdReward())
        {
            _ = Services.Save?.PushAsync();
            Services.Haptics?.Play(Haptic.DoubleClick);
        }

        if (this != null && isActiveAndEnabled)
        {
            Show();
        }
    }

    public void BuyCoinPack(int pack)        // coin pack buttons, 0 to 3
    {
        EconomyConfig economy = Services.Config?.Economy;
        if (economy != null && Services.Gems != null &&
            pack >= 0 && pack < economy.coinPackGemCost.Length && pack < economy.coinPackCoins.Length &&
            Services.Gems.TryBuyCoins(economy.coinPackGemCost[pack], economy.coinPackCoins[pack]))
        {
            _ = Services.Save.PushAsync();
            Services.Haptics?.Play(Haptic.DoubleClick);
        }
        Show();
    }

    public void Show()
    {
        EconomyConfig economy = Services.Config?.Economy;
        int coins = Services.Coins?.Balance ?? 0;
        int gems = Services.Gems?.Balance ?? 0;
        coinBalanceLabel.text = coins.ToString("N0");
        gemBalanceLabel.text = gems.ToString("N0");
        if (economy == null)
        {
            ShowUnavailable();
            return;
        }

        bool canClaim = Services.Gems != null && Services.Gems.CanClaimDailyGift;
        dailyGiftLabel.text = "+" + economy.dailyGiftGems + " Gems  +" + economy.dailyGift + " Coins";
        dailyGiftButtonLabel.text = canClaim ? "CLAIM" : "TOMORROW";
        dailyGiftButton.interactable = Services.Save != null && canClaim;
        dailyGiftFace.color = dailyGiftButton.interactable ? readyColor : lockedColor;

        for (int pack = 0; pack < gemPackButtons.Length; pack++)
        {
            bool exists = pack < economy.gemPackGems.Length && pack < economy.gemPackPrices.Length;
            gemPackButtons[pack].gameObject.SetActive(exists);
            if (!exists) continue;

            int bonus = pack < economy.gemPackBonusPercent.Length ? economy.gemPackBonusPercent[pack] : 0;
            gemPackButtons[pack].interactable = false;
            gemPackAmountLabels[pack].text = economy.gemPackGems[pack].ToString("N0");
            gemPackBonusBadges[pack].SetActive(bonus > 0);
            gemPackBonusLabels[pack].text = "+" + bonus + "%";
            gemPackPriceLabels[pack].text = economy.gemPackPrices[pack];
        }

        int adsLeft = Services.Coins?.AdRewardsLeftToday ?? 0;
        bool adReady = Services.Ads != null && Services.Ads.IsRewardedReady;
        bool canWatchAd = Services.Save != null && adsLeft > 0 && adReady;
        adRewardLabel.text = "Watch an ad\n<size=75%>+" + economy.adReward.ToString("N0") + " coins</size>";
        adButtonLabel.text = adsLeft <= 0 ? "TOMORROW" : adReady ? "FREE (" + adsLeft + " LEFT)" : "NO AD READY";
        adButton.interactable = canWatchAd;
        adFace.color = canWatchAd ? readyColor : lockedColor;

        for (int pack = 0; pack < coinPackButtons.Length; pack++)
        {
            bool exists = pack < economy.coinPackGemCost.Length && pack < economy.coinPackCoins.Length;
            coinPackButtons[pack].gameObject.SetActive(exists);
            if (!exists) continue;

            int cost = economy.coinPackGemCost[pack];
            coinPackAmountLabels[pack].text = economy.coinPackCoins[pack].ToString("N0");
            coinPackPriceLabels[pack].text = cost.ToString("N0");
            coinPackButtons[pack].interactable = Services.Save != null && cost > 0 && gems >= cost;
            coinPackPriceFaces[pack].color = coinPackButtons[pack].interactable ? readyColor : lockedColor;
        }
    }

    // Without the services (Play not started from Bootstrap) nothing can be bought or claimed, like the BATS page
    void ShowUnavailable()
    {
        dailyGiftLabel.text = "-";
        dailyGiftButtonLabel.text = "UNAVAILABLE";
        dailyGiftButton.interactable = false;
        dailyGiftFace.color = lockedColor;

        for (int pack = 0; pack < gemPackButtons.Length; pack++)
        {
            gemPackButtons[pack].interactable = false;
            gemPackAmountLabels[pack].text = "-";
            gemPackBonusBadges[pack].SetActive(false);
            gemPackPriceLabels[pack].text = "-";
        }

        adRewardLabel.text = "Watch an ad";
        adButtonLabel.text = "UNAVAILABLE";
        adButton.interactable = false;
        adFace.color = lockedColor;

        for (int pack = 0; pack < coinPackButtons.Length; pack++)
        {
            coinPackButtons[pack].interactable = false;
            coinPackAmountLabels[pack].text = "-";
            coinPackPriceLabels[pack].text = "-";
            coinPackPriceFaces[pack].color = lockedColor;
        }
    }
}
