// Perfect Bounce items of the Shop and their saved IDs, bought with coins.
// 0: First Bounce, bought once. 1-3: packs of bounces, can be bought again and again.
// 4-6: Power Bounces, bought once and kept, make every bounce stronger (only the best one counts).
// PerfectBounce in Level reads BouncesLeft and PowerBonusOwned, and calls UseBounce.
public static class BounceCatalog
{
    public const int FirstBounce = 0;
    public const int FirstPower = 4;

    private static readonly string[] names = { "First Bounce", "+1 Bounce", "+2 Bounces", "+5 Bounces", "Power Bounce I", "Power Bounce II", "Power Bounce III" };

    public static int Count => names.Length;
    public static string Name(int item) => names[item];
    public static bool IsPower(int item) => item >= FirstPower;
    public static bool IsPack(int item) => item > FirstBounce && item < FirstPower;
    public const string BoughtKey = "shop.bounce.bought";     // all bounces bought in packs
    public const string UsedKey = "shop.bounce.used";         // all bounces used in runs
    public static string OwnershipKey(int item) => "shop.bounce.owned." + item;
    public static bool Owns(int item) => !IsPack(item) && Services.Save?.GetInt(OwnershipKey(item)) == 1;

    // The item that has to be bought before this one: the First Bounce, and for Power Bounce II and III the one before it
    public static int Required(int item) => item > FirstPower ? item - 1 : FirstBounce;
    public static bool IsUnlocked(int item) => item == FirstBounce || Owns(Required(item));

    // All numbers come from EconomyConfig (0 if it is missing: then the item can't be bought)
    public static int Price(int item)
    {
        EconomyConfig economy = Services.Config?.Economy;
        return IsPower(item) ? Value(economy?.bouncePowerPrices, item - FirstPower) : Value(economy?.bounceCountPrices, item);
    }

    // Bounces in the item, or the bonus to the bounce speed in percent
    public static int Effect(int item)
    {
        EconomyConfig economy = Services.Config?.Economy;
        return IsPower(item) ? Value(economy?.bouncePowerPercent, item - FirstPower) : Value(economy?.bounceCounts, item);
    }

    // Bounces the player has left. They stay from run to run until they are used.
    public static int BouncesLeft
    {
        get
        {
            if (Services.Save == null) return 0;
            int first = Owns(FirstBounce) ? Effect(FirstBounce) : 0;
            return System.Math.Max(0, first + Services.Save.GetInt(BoughtKey) - Services.Save.GetInt(UsedKey));
        }
    }

    public static void UseBounce()               // PerfectBounce, when a bounce succeeds
    {
        if (BouncesLeft > 0) Services.Save.SetInt(UsedKey, Services.Save.GetInt(UsedKey) + 1);
    }

    // Bonus to the bounce speed in Level: only the best bought Power Bounce counts (0 if none is bought)
    public static int PowerBonusOwned
    {
        get
        {
            int best = 0;
            for (int item = FirstPower; item < Count; item++)
            {
                if (Owns(item) && Effect(item) > best) best = Effect(item);
            }
            return best;
        }
    }

    public static string Description(int item)
    {
        if (IsPower(item)) return "+" + Effect(item) + "% bounce power";
        return item == FirstBounce && !Owns(item) ? "Unlocks the Perfect Bounce" : "You have " + BouncesLeft + " left";
    }

    private static int Value(int[] values, int place) => values != null && place >= 0 && place < values.Length ? values[place] : 0;
}
