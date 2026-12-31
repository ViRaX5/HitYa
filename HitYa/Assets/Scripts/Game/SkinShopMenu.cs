using TMPro;
using UnityEngine;
using UnityEngine.UI;

// SKINS tab of the Shop: the skin cards and the buy or equip button. Skins cost gems and only change the look.
public class SkinShopMenu : MonoBehaviour
{
    [SerializeField] TMP_Text gemBalanceLabel;

    [Header("Preview")]
    [SerializeField] RawImage previewSkin;
    [SerializeField] RawImage previewBat;
    [SerializeField] TMP_Text previewNameLabel;

    [Header("Selected skin")]
    [SerializeField] TMP_Text selectedRarityLabel;
    [SerializeField] TMP_Text skinNameLabel;
    [SerializeField] TMP_Text descriptionLabel;
    [SerializeField] TMP_Text actionLabel;
    [SerializeField] Button actionButton;       // On Click () → SkinShopMenu.UseSelectedSkin
    [SerializeField] Image actionFace;

    [Header("Cards, in SkinCatalog order")]     // each card: On Click () → SkinShopMenu.SelectSkin
    [SerializeField] RawImage[] cardIcons;
    [SerializeField] RawImage[] batIcons;       // the bat cards' pictures, for the preview
    [SerializeField] Image[] cardHighlights;
    [SerializeField] Image[] cardFaces;
    [SerializeField] Image[] priceFaces;
    [SerializeField] Image[] priceIcons;
    [SerializeField] TMP_Text[] priceLabels;    // next to the gem
    [SerializeField] TMP_Text[] stateLabels;    // OWNED or EQUIPPED, in the middle of the price tag

    private static readonly Color32 buyColor = new Color32(101, 203, 18, 255);
    private static readonly Color32 ownedColor = new Color32(28, 149, 221, 255);
    private static readonly Color32 lockedColor = new Color32(164, 169, 188, 255);
    private static readonly Color32 selectedCardColor = new Color32(255, 249, 222, 255);

    private int selectedSkin;

    void Awake()
    {
        selectedSkin = SkinCatalog.Equipped;
        gemBalanceLabel.text = (Services.Gems?.Balance ?? 0).ToString("N0");     // right from the start, also on the BATS tab
    }

    public void SelectSkin(int skin)
    {
        if (skin < 0 || skin >= SkinCatalog.Count) return;

        Services.Haptics?.Play(Haptic.Tick);
        selectedSkin = skin;
        Show();
    }

    public void UseSelectedSkin()
    {
        if (Services.Save == null || selectedSkin == SkinCatalog.Equipped) return;

        if (SkinCatalog.Owns(selectedSkin))
        {
            Services.Save.SetInt(SkinCatalog.EquippedKey, selectedSkin);
            Services.Haptics?.Play(Haptic.HeavyClick);
        }
        else if (Services.Gems != null &&
                 Services.Gems.TryPurchase(SkinCatalog.Price(selectedSkin), SkinCatalog.OwnershipKey(selectedSkin)))
        {
            _ = Services.Save.PushAsync();
            Services.Haptics?.Play(Haptic.DoubleClick);
        }

        Show();
    }

    public void Show()                          // ShopTabs, when the SKINS tab opens
    {
        int gems = Services.Gems?.Balance ?? 0;
        int equipped = SkinCatalog.Equipped;
        gemBalanceLabel.text = gems.ToString("N0");

        for (int skin = 0; skin < SkinCatalog.Count; skin++)
        {
            bool owns = SkinCatalog.Owns(skin);
            bool selected = skin == selectedSkin;
            int skinPrice = SkinCatalog.Price(skin);
            cardHighlights[skin].enabled = selected;
            cardFaces[skin].color = selected ? selectedCardColor : Color.white;
            priceFaces[skin].color = owns ? ownedColor : buyColor;
            priceIcons[skin].enabled = !owns;
            priceLabels[skin].text = owns ? "" : skinPrice > 0 ? skinPrice.ToString("N0") : "-";
            stateLabels[skin].text = skin == equipped ? "EQUIPPED" : owns ? "OWNED" : "";
        }

        previewSkin.uvRect = cardIcons[selectedSkin].uvRect;
        previewBat.texture = batIcons[selectedSkin].texture;
        previewBat.uvRect = batIcons[selectedSkin].uvRect;
        previewNameLabel.text = SkinCatalog.Name(selectedSkin);

        selectedRarityLabel.text = SkinCatalog.Rarity(selectedSkin).ToString().ToUpperInvariant() + " SKIN";
        skinNameLabel.text = SkinCatalog.Name(selectedSkin);
        descriptionLabel.text = SkinCatalog.Description(selectedSkin);

        bool selectedIsOwned = SkinCatalog.Owns(selectedSkin);
        int price = SkinCatalog.Price(selectedSkin);
        bool canBuy = Services.Gems != null && price > 0 && gems >= price;
        if (selectedSkin == equipped)
            actionLabel.text = "EQUIPPED";
        else if (selectedIsOwned)
            actionLabel.text = "EQUIP";
        else if (Services.Gems == null || price <= 0)
            actionLabel.text = "UNAVAILABLE";
        else if (!canBuy)
            actionLabel.text = "NEED " + (price - gems).ToString("N0") + " GEMS";
        else
            actionLabel.text = "BUY " + price.ToString("N0");

        actionButton.interactable = Services.Save != null && selectedSkin != equipped && (selectedIsOwned || canBuy);
        actionFace.color = actionButton.interactable ? buyColor : lockedColor;
    }
}
