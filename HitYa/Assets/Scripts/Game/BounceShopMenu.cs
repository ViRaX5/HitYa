using TMPro;
using UnityEngine;
using UnityEngine.UI;

// BOUNCE tab of the Shop: the Perfect Bounce items, bought with coins. Packs of bounces can be bought again and again.
// The First Bounce is the banner at the top, the other items are cards.
public class BounceShopMenu : MonoBehaviour
{
    [SerializeField] TMP_Text coinBalanceLabel;

    [Header("First Bounce banner")]             // On Click () → BounceShopMenu.SelectItem (0)
    [SerializeField] TMP_Text firstRegularPriceLabel;
    [SerializeField] TMP_Text firstPriceLabel;
    [SerializeField] TMP_Text firstStateLabel;  // the bounces left, in the middle of the price tag
    [SerializeField] Image firstPriceIcon;
    [SerializeField] Image firstPriceFace;

    [Header("Selected item")]
    [SerializeField] TMP_Text selectedTypeLabel;
    [SerializeField] TMP_Text itemNameLabel;
    [SerializeField] TMP_Text descriptionLabel;
    [SerializeField] TMP_Text actionLabel;
    [SerializeField] Button actionButton;       // On Click () → BounceShopMenu.BuySelectedItem
    [SerializeField] Image actionFace;

    [Header("Cards, items 1 to 6 of BounceCatalog")]     // each card: On Click () → BounceShopMenu.SelectItem
    [SerializeField] Image[] cardHighlights;
    [SerializeField] Image[] cardFaces;
    [SerializeField] TMP_Text[] effectLabels;   // the badge in the corner
    [SerializeField] Image[] priceFaces;
    [SerializeField] Image[] priceIcons;
    [SerializeField] TMP_Text[] priceLabels;    // next to the coin
    [SerializeField] TMP_Text[] stateLabels;    // OWNED, in the middle of the price tag

    private static readonly Color32 buyColor = new Color32(101, 203, 18, 255);
    private static readonly Color32 ownedColor = new Color32(28, 149, 221, 255);
    private static readonly Color32 lockedColor = new Color32(164, 169, 188, 255);
    private static readonly Color32 selectedCardColor = new Color32(255, 249, 222, 255);

    private int selectedItem = BounceCatalog.FirstBounce;

    public void SelectItem(int item)
    {
        if (item < 0 || item >= BounceCatalog.Count) return;

        Services.Haptics?.Play(Haptic.Tick);
        selectedItem = item;
        Show();
    }

    public void BuySelectedItem()
    {
        if (Services.Save == null || Services.Coins == null || !BounceCatalog.IsUnlocked(selectedItem)) return;

        int price = BounceCatalog.Price(selectedItem);
        bool bought = BounceCatalog.IsPack(selectedItem)
            ? Services.Coins.TryBuyAmount(price, BounceCatalog.BoughtKey, BounceCatalog.Effect(selectedItem))
            : Services.Coins.TryPurchase(price, BounceCatalog.OwnershipKey(selectedItem));
        if (bought)
        {
            _ = Services.Save.PushAsync();
            Services.Haptics?.Play(Haptic.DoubleClick);
        }

        Show();
    }

    public void Show()                          // ShopTabs, when the BOUNCE tab opens
    {
        int coins = Services.Coins?.Balance ?? 0;
        coinBalanceLabel.text = coins.ToString("N0");

        ShowFirstBounce();
        for (int card = 0; card < cardFaces.Length; card++)
        {
            int item = card + 1;
            bool owns = BounceCatalog.Owns(item);
            bool selected = item == selectedItem;
            int itemPrice = BounceCatalog.Price(item);
            cardHighlights[card].enabled = selected;
            cardFaces[card].color = selected ? selectedCardColor : Color.white;
            effectLabels[card].text = BounceCatalog.IsPower(item) ? "+" + BounceCatalog.Effect(item) + "%" : "BOOSTER";
            priceFaces[card].color = owns ? ownedColor : BounceCatalog.IsUnlocked(item) ? buyColor : lockedColor;
            priceIcons[card].enabled = !owns;
            priceLabels[card].text = owns ? "" : itemPrice > 0 ? itemPrice.ToString("N0") : "-";
            stateLabels[card].text = owns ? "OWNED" : "";
        }

        bool unlocked = BounceCatalog.IsUnlocked(selectedItem);
        selectedTypeLabel.text = BounceCatalog.IsPower(selectedItem) ? "BOUNCE POWER" : "PERFECT BOUNCE";
        itemNameLabel.text = BounceCatalog.Name(selectedItem);
        descriptionLabel.text = unlocked ? BounceCatalog.Description(selectedItem)
            : "Buy " + BounceCatalog.Name(BounceCatalog.Required(selectedItem)) + " first";

        bool selectedIsOwned = BounceCatalog.Owns(selectedItem);
        int price = BounceCatalog.Price(selectedItem);
        bool canBuy = Services.Save != null && Services.Coins != null && !selectedIsOwned && unlocked && price > 0 && coins >= price;
        if (selectedIsOwned)
            actionLabel.text = "OWNED";
        else if (Services.Coins == null || price <= 0)
            actionLabel.text = "UNAVAILABLE";
        else if (!unlocked)
            actionLabel.text = "LOCKED";
        else if (!canBuy)
            actionLabel.text = "NEED " + (price - coins).ToString("N0") + " COINS";
        else
            actionLabel.text = "BUY " + price.ToString("N0");

        actionButton.interactable = canBuy;
        actionFace.color = canBuy ? buyColor : lockedColor;
    }

    private void ShowFirstBounce()
    {
        bool owns = BounceCatalog.Owns(BounceCatalog.FirstBounce);
        int price = BounceCatalog.Price(BounceCatalog.FirstBounce);
        int regularPrice = Services.Config?.Economy?.firstBounceRegularPrice ?? 0;
        firstRegularPriceLabel.text = !owns && regularPrice > price ? "<s>" + regularPrice.ToString("N0") + "</s>" : "";
        firstPriceLabel.text = owns ? "" : price > 0 ? price.ToString("N0") : "-";
        firstStateLabel.text = owns ? BounceCatalog.BouncesLeft + " LEFT" : "";
        firstPriceIcon.enabled = !owns;
        firstPriceFace.color = owns ? ownedColor : buyColor;
    }
}
