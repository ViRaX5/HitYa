using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Updates the bat cards and the buy or equip button in the Shop scene.
public class ShopMenu : MonoBehaviour
{
    [SerializeField] TMP_Text balanceLabel;
    [SerializeField] TMP_Text selectedRarityLabel;
    [SerializeField] TMP_Text batNameLabel;
    [SerializeField] TMP_Text descriptionLabel;
    [SerializeField] TMP_Text actionLabel;
    [SerializeField] TMP_Text dealOriginalPriceLabel;
    [SerializeField] TMP_Text dealPriceLabel;
    [SerializeField] Button actionButton;
    [SerializeField] Image actionFace;
    [SerializeField] Image[] cardHighlights;
    [SerializeField] Image[] cardFaces;
    [SerializeField] Image[] rarityBadges;
    [SerializeField] Image[] priceFaces;
    [SerializeField] Image[] priceIcons;
    [SerializeField] TMP_Text[] priceLabels;

    [Header("Remote Config UI")]
    [SerializeField] GameObject dealBanner;
    [SerializeField] TMP_Text dealBatNameLabel;
    [SerializeField] TMP_Text dealBonusLabel;
    [SerializeField] TMP_Text dealDiscountLabel;
    [SerializeField] RawImage dealBatIcon;
    [SerializeField] RawImage[] batCardIcons;      // size 6: each card's "Bat Art" RawImage (IDs 0..5)
    [SerializeField] GameObject[] batCards;        // size 6: each card's root GameObject (IDs 0..5)
    [SerializeField] RectTransform dealCardBadge;  // the red "-50%" badge root on Golden Slugger
    [SerializeField] TMP_Text dealCardBadgeLabel;  // the TMP_Text inside that red badge

    private int selectedBat;
    private Vector2[] priceLabelPositions;
    private static readonly Color32[] rarityColors =
    {
        new Color32(231, 237, 246, 255),
        new Color32(201, 233, 255, 255),
        new Color32(255, 212, 94, 255)
    };

    void Start()
    {
        priceLabelPositions = new Vector2[BatCatalog.Count];
        for (int bat = 0; bat < BatCatalog.Count; bat++)
        {
            priceLabelPositions[bat] = priceLabels[bat].rectTransform.anchoredPosition;
            BatRarity rarity = BatCatalog.Rarity(bat);
            Image badge = rarityBadges[bat];
            badge.color = rarityColors[(int)rarity];
            badge.GetComponentInChildren<TMP_Text>().text = rarity.ToString().ToUpperInvariant();
        }

        int equipped = BatCatalog.Equipped;
        ApplySelectedBat(equipped >= 0 && equipped < BatCatalog.Count && BatCatalog.Owns(equipped)
            ? equipped : BatCatalog.ClassicWood);

        int coinsBalance = Services.Coins?.Balance ?? 0;
        int gemsBalance = Services.Gems?.Balance ?? 0;
        Services.Analytics?.ShopOpened(
            ScreenFlow.LastShopSource,
            coinsBalance,
            gemsBalance,
            CountOwnedBats(),
            equipped);
    }

    public void SelectBat(int bat)
    {
        if (bat < 0 || bat >= BatCatalog.Count || !BatCatalog.IsVisibleInShop(bat)) return;

        Services.Haptics?.Play(Haptic.Tick);
        ApplySelectedBat(bat);
    }

    private void ApplySelectedBat(int bat)
    {
        if (bat < 0 || bat >= BatCatalog.Count || !BatCatalog.IsVisibleInShop(bat)) return;

        selectedBat = bat;
        Show();
    }

    public void SelectDailyDealBat()
    {
        int dealBat = BatCatalog.DailyDealBat;
        if (dealBat >= 0)
        {
            int dealPrice = BatCatalog.Price(dealBat);
            int balance = Services.Coins?.Balance ?? 0;
            bool canAfford = !BatCatalog.Owns(dealBat) && dealPrice > 0 && balance >= dealPrice;
            Services.Analytics?.DailyDealClicked(dealBat, BatCatalog.DailyDealDiscountPercent, canAfford);
            SelectBat(dealBat);
        }
    }

    public void UseSelectedBat()
    {
        if (Services.Save == null || selectedBat == BatCatalog.Equipped) return;

        if (BatCatalog.Owns(selectedBat))
        {
            Services.Save.SetInt(BatCatalog.EquippedKey, selectedBat);
            Services.Haptics?.Play(Haptic.HeavyClick);
            Services.Analytics?.BatEquipped(selectedBat, BatCatalog.Name(selectedBat), BatCatalog.PowerBonus(selectedBat));
        }
        else
        {
            int price = BatCatalog.Price(selectedBat);
            bool isDailyDeal = selectedBat == BatCatalog.DailyDealBat;
            if (BatCatalog.IsEnabled(selectedBat) && Services.Coins != null &&
                Services.Coins.TryPurchase(price, BatCatalog.OwnershipKey(selectedBat)))
            {
                _ = Services.Save.PushAsync();
                Services.Haptics?.Play(Haptic.DoubleClick);
                Services.Analytics?.ItemAcquired(
                    selectedBat,
                    BatCatalog.Name(selectedBat),
                    price,
                    isDailyDeal,
                    Services.Coins.Balance);
            }
        }

        Show();
    }

    public void Refresh() => Show();      // ShopTabs, when the BATS tab opens

    private static int CountOwnedBats()
    {
        int owned = 0;
        for (int bat = 0; bat < BatCatalog.Count; bat++)
        {
            if (BatCatalog.Owns(bat)) owned++;
        }
        return owned;
    }

    void Show()
    {
        if (selectedBat < 0 || selectedBat >= BatCatalog.Count || !BatCatalog.IsVisibleInShop(selectedBat))
            selectedBat = BatCatalog.ClassicWood;

        ICoinService coins = Services.Coins;
        int balance = coins?.Balance ?? 0;
        int equipped = BatCatalog.Equipped;
        balanceLabel.text = balance.ToString("N0");
        selectedRarityLabel.text = BatCatalog.Rarity(selectedBat).ToString().ToUpperInvariant() + " BAT";
        batNameLabel.text = BatCatalog.Name(selectedBat);
        descriptionLabel.text = BatCatalog.Description(selectedBat);

        int dealBat = BatCatalog.DailyDealBat;
        int dealPrice = dealBat >= 0 ? BatCatalog.Price(dealBat) : 0;
        bool showDeal = dealBat >= 0 && dealPrice > 0;

        if (dealBanner != null)
            dealBanner.SetActive(showDeal);
        if (dealOriginalPriceLabel != null)
            dealOriginalPriceLabel.text = showDeal
                ? "<s>" + BatCatalog.RegularPrice(dealBat).ToString("N0") + "</s>"
                : "";
        if (dealPriceLabel != null)
            dealPriceLabel.text = showDeal ? dealPrice.ToString("N0") : "-";
        if (dealBatNameLabel != null)
            dealBatNameLabel.text = showDeal ? BatCatalog.Name(dealBat) : "";
        if (dealBonusLabel != null)
            dealBonusLabel.text = showDeal ? BatCatalog.Description(dealBat) : "";
        if (dealDiscountLabel != null)
            dealDiscountLabel.text = showDeal ? $"{BatCatalog.DailyDealDiscountPercent}% OFF" : "";

        if (dealBatIcon != null && showDeal && batCardIcons != null &&
            dealBat < batCardIcons.Length && batCardIcons[dealBat] != null)
        {
            dealBatIcon.texture = batCardIcons[dealBat].texture;
            dealBatIcon.uvRect = batCardIcons[dealBat].uvRect;
        }

        if (dealCardBadge != null)
        {
            bool showBadge = showDeal && batCards != null &&
                             dealBat < batCards.Length && batCards[dealBat] != null &&
                             BatCatalog.IsVisibleInShop(dealBat);
            dealCardBadge.gameObject.SetActive(showBadge);

            if (showBadge)
            {
                // worldPositionStays: false preserves the badge's exact corner anchors on the new card
                dealCardBadge.SetParent(batCards[dealBat].transform, false);
                dealCardBadge.SetAsLastSibling();
                if (dealCardBadgeLabel != null)
                    dealCardBadgeLabel.text = $"-{BatCatalog.DailyDealDiscountPercent}%";
            }
        }

        for (int bat = 0; bat < BatCatalog.Count; bat++)
        {
            if (batCards != null && bat < batCards.Length && batCards[bat] != null)
                batCards[bat].SetActive(BatCatalog.IsVisibleInShop(bat));

            bool owns = BatCatalog.Owns(bat);
            bool selected = bat == selectedBat;
            int batPrice = BatCatalog.Price(bat);
            cardHighlights[bat].enabled = selected;
            cardFaces[bat].color = selected ? new Color32(255, 249, 222, 255) : Color.white;
            priceIcons[bat].enabled = !owns && batPrice > 0;
            TMP_Text priceLabel = priceLabels[bat];
            priceLabel.alignment = owns ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineRight;
            priceLabel.rectTransform.anchoredPosition = priceLabelPositions[owns ? BatCatalog.ClassicWood : bat];
            priceLabel.text = bat == equipped ? "EQUIPPED" : owns ? "OWNED" : batPrice > 0 ? batPrice.ToString("N0") : "-";
            priceFaces[bat].color = owns ? new Color32(28, 149, 221, 255)
                : new Color32(101, 203, 18, 255);
        }

        bool selectedIsOwned = BatCatalog.Owns(selectedBat);
        bool selectedIsEnabled = BatCatalog.IsEnabled(selectedBat);
        int price = BatCatalog.Price(selectedBat);
        if (selectedBat == equipped)
            actionLabel.text = "EQUIPPED";
        else if (selectedIsOwned)
            actionLabel.text = "EQUIP";
        else if (!selectedIsEnabled || price <= 0 || coins == null)
            actionLabel.text = "UNAVAILABLE";
        else if (balance < price)
            actionLabel.text = "NEED " + (price - balance).ToString("N0") + " COINS";
        else
            actionLabel.text = "BUY " + price.ToString("N0");

        actionButton.interactable = Services.Save != null && selectedBat != equipped &&
            (selectedIsOwned || (selectedIsEnabled && price > 0 && coins != null && balance >= price));
        actionFace.color = actionButton.interactable ? new Color32(101, 203, 18, 255) : new Color32(164, 169, 188, 255);
    }
}
