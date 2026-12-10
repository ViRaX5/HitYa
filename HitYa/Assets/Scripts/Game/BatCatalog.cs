using System;

// Shop prices and saved bat IDs shared by Shop and Level.
public static class BatCatalog
{
    public const int ClassicWood = 0;
    public const int GoldenSlugger = 3;
    public const string EquippedKey = "shop.bat.equipped";

    // Shop order for prices: Steel Bat, Neon Zap, Candy Cane, Flame Bat, Golden Slugger.
    // The first one costs UpgradeCost(0), the next UpgradeCost(1), and so on.
    private static readonly int[] priceOrder = { 1, 2, 4, 5, GoldenSlugger };

    private static readonly string[] names = { "Classic Wood", "Steel Bat", "Neon Zap", "Golden Slugger", "Candy Cane", "Flame Bat" };
    private static readonly string[] descriptions = { "Reliable all-rounder", "Polished steel finish", "Electric aqua finish", "", "Pink and white stripes", "Orange flame finish" };
    private static readonly BatRarity[] rarities =
    {
        BatRarity.Regular, BatRarity.Regular, BatRarity.Rare,
        BatRarity.Legendary, BatRarity.Rare, BatRarity.Legendary
    };

    public static int Count => names.Length;
    public static int Equipped => Services.Save?.GetInt(EquippedKey, ClassicWood) ?? ClassicWood;
    public static string Name(int bat) => names[bat];
    // A bat with a hit power bonus shows it (from EconomyConfig), the others show their text.
    public static string Description(int bat) => PowerBonus(bat) > 0 ? "+" + PowerBonus(bat) + "% hit power" : descriptions[bat];
    public static BatRarity Rarity(int bat) => rarities[bat];
    public static string OwnershipKey(int bat) => "shop.bat.owned." + bat;
    public static bool Owns(int bat) => bat == ClassicWood || Services.Save?.GetInt(OwnershipKey(bat)) == 1;

    public static bool IsEnabled(int bat)
    {
        if (bat < 0 || bat >= Count) return false;
        if (bat == ClassicWood) return true;

        int[] enabled = Services.Config?.Economy?.enabledBatIds;
        if (enabled == null) return true;

        return Array.IndexOf(enabled, bat) >= 0;
    }

    public static bool IsVisibleInShop(int bat) => IsEnabled(bat) || Owns(bat);

    public static int DailyDealBat
    {
        get
        {
            EconomyConfig economy = Services.Config?.Economy;
            if (economy == null || economy.dailyDealDiscountPercent <= 0) return -1;

            int bat = economy.dailyDealBatId;
            if (bat <= ClassicWood || bat >= Count || !IsEnabled(bat)) return -1;

            return bat;
        }
    }

    public static int DailyDealDiscountPercent
    {
        get
        {
            if (DailyDealBat < 0) return 0;

            EconomyConfig economy = Services.Config?.Economy;
            return economy != null ? Math.Min(99, Math.Max(0, economy.dailyDealDiscountPercent)) : 0;
        }
    }

    public static int RegularPrice(int bat)
    {
        EconomyConfig economy = Services.Config?.Economy;
        int place = Array.IndexOf(priceOrder, bat);
        if (place < 0 || economy == null) return 0;

        return economy.UpgradeCost(place);
    }

    public static int Price(int bat)
    {
        int regular = RegularPrice(bat);
        if (regular <= 0 || bat != DailyDealBat) return regular;

        int discount = DailyDealDiscountPercent;
        long discounted = ((long)regular * (100 - discount) + 50L) / 100L;
        return Math.Max(1, (int)discounted);
    }

    // Hit power bonus in percent, from EconomyConfig (0 for the Classic Wood or if the config is missing).
    public static int PowerBonus(int bat)
    {
        int[] bonuses = Services.Config?.Economy?.batPowerBonusPercent;
        if (bonuses == null || bat < 0 || bat >= bonuses.Length) return 0;

        return bonuses[bat];
    }
}
