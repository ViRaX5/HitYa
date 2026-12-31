// Stickman skins and their saved IDs, shared by Shop and Level.
// Skins only change how the stickman looks. Each one matches the bat with the same ID in BatCatalog.
public static class SkinCatalog
{
    public const int Classic = 0;
    public const string EquippedKey = "shop.skin.equipped";

    private static readonly string[] names = { "Classic Stick", "Steel Stick", "Neon Stick", "Golden Stick", "Candy Stick", "Flame Stick" };

    public static int Count => names.Length;
    public static string Name(int skin) => names[skin];
    public static string Description(int skin) => "Matches " + BatCatalog.Name(skin);
    public static BatRarity Rarity(int skin) => BatCatalog.Rarity(skin);
    public static string OwnershipKey(int skin) => "shop.skin.owned." + skin;
    public static bool Owns(int skin) => skin == Classic || Services.Save?.GetInt(OwnershipKey(skin)) == 1;

    // The equipped skin, or the Classic if the saved one doesn't exist or isn't owned
    public static int Equipped
    {
        get
        {
            int skin = Services.Save?.GetInt(EquippedKey, Classic) ?? Classic;
            return skin >= 0 && skin < Count && Owns(skin) ? skin : Classic;
        }
    }

    // Price in gems, from EconomyConfig (0 if the config is missing: then the skin can't be bought)
    public static int Price(int skin)
    {
        int[] prices = Services.Config?.Economy?.skinGemPrices;
        if (prices == null || skin < 0 || skin >= prices.Length) return 0;

        return prices[skin];
    }
}
