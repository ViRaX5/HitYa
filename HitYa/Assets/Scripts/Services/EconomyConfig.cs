using UnityEngine;

// EconomyConfig.cs (Assets/Scripts/Services): every economy number in one asset
[CreateAssetMenu(menuName = "Game/Economy Config")]
public class EconomyConfig : ScriptableObject
{
    [Header("Sources")]
    public int metersPerCoin = 10;   // step
    public int coinsPerStep = 1;     // coins for each step
    public int dailyGift = 3;        // coins in the daily gift popup on Home
    public int dailyGiftGems = 2;    // gems in the daily gift popup on Home
    public int adReward = 25;        // coins for one optional ad in the Shop
    public int adDailyLimit = 5;     // ads a player can watch for coins each day (UTC)
    public int questReward = 20;

    [Header("Upgrade, the big sink")]
    public int upgradeBaseCost = 100;
    public float upgradeGrowth = 1.6f;
    public int upgradeMaxLevel = 10;
    public int boosterPrice = 30;    // gems, for a one-run booster

    [Header("Gems")]
    public int startingGems = 0;     // given once to every new player
    public int[] gemPackGems = { 100, 550, 1200, 2600 };                    // gems in each real-money pack
    public int[] gemPackBonusPercent = { 0, 10, 20, 30 };                   // shown on the pack card
    public string[] gemPackPrices = { "$0.99", "$4.99", "$9.99", "$19.99" }; // shown only, until a store is connected

    [Header("Coin Packs, bought with gems")]
    public int[] coinPackGemCost = { 70, 200, 400, 900 };
    public int[] coinPackCoins = { 100, 320, 700, 1700 };

    [Header("Bats")]
    public int[] batPowerBonusPercent = { 0, 5, 10, 25, 15, 20 };   // hit power bonus by bat id: Classic Wood, Steel Bat, Neon Zap, Golden Slugger, Candy Cane, Flame Bat

    [Header("Skins, bought with gems")]
    public int[] skinGemPrices = { 0, 60, 120, 300, 120, 250 };     // by skin id, same order as the bats (0 = free). Skins only change the look

    [Header("Perfect Bounce items, bought with coins")]             // sold in the Shop's BOUNCE tab, used by PerfectBounce in Level
    public int firstBounceRegularPrice = 60;                        // shown crossed out next to the lower first price
    public int[] bounceCountPrices = { 30, 40, 70, 150 };           // First Bounce (once), then packs of 1, 2 and 5 that can be bought again
    public int[] bounceCounts = { 1, 1, 2, 5 };                     // bounces in each item; each one is used up by one successful bounce
    public int[] bouncePowerPrices = { 80, 200, 450 };              // Power Bounce I, II, III
    public int[] bouncePowerPercent = { 5, 10, 20 };                // kept forever: faster bounce with each item (the best one counts); +10% speed is about +21% distance

    [Header("Daily Deal")]
    public int dailyDealBatId = 3;
    [Range(0, 99)] public int dailyDealDiscountPercent = 50;

    [Header("Availability")]
    public int[] enabledBatIds = { 0, 1, 2, 3, 4, 5 };

    [Header("Perfect Bounce")]
    public int perfectBounceMaxCount = 0;                           // free bounces in a run, without buying the First Bounce (the tutorial always has 1)
    public int perfectBounceRunLimit = 9;                           // most bounces in one run, the others wait for the next run
    public float perfectBounceAngleSpread = 15f;
    public float perfectBounceFlatPower = 15f;
    public float perfectBounceInitialPowerPercent = 60f;


    // Price of the next upgrade: base × growth, once per level bought. Same as the sheet.
    // Rounds .5 and above up and below .5 down (Mathf.RoundToInt would round .5 to the even number).
    public int UpgradeCost(int level) =>
        Mathf.FloorToInt(upgradeBaseCost * Mathf.Pow(upgradeGrowth, level) + 0.5f);
}
