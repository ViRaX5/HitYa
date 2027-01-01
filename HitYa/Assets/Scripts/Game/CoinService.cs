using System;

public class CoinService : ICoinService
{
    internal const string CoinsKey = "coins";
    private const string AdDayKey = "ads.day";
    private const string AdCountKey = "ads.watched";
    private readonly ISaveService save;

    public CoinService(ISaveService saveService)
    {
        save = saveService ?? throw new ArgumentNullException(nameof(saveService));
    }

    public int Balance => save.GetInt(CoinsKey);

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        save.SetInt(CoinsKey, checked(Balance + amount));
    }

    public bool TryPurchase(int amount, string ownershipKey)
    {
        int balance = Balance;
        if (amount <= 0 || amount > balance || save.GetInt(ownershipKey) != 0) return false;

        save.SetInts(CoinsKey, balance - amount, ownershipKey, 1);
        return true;
    }

    public bool TryBuyAmount(int price, string countKey, int amount)
    {
        int balance = Balance;
        if (price <= 0 || amount <= 0 || price > balance) return false;

        save.SetInts(CoinsKey, balance - price, countKey, checked(save.GetInt(countKey) + amount));
        return true;
    }

    public int AwardForDistance(int distance)
    {
        EconomyConfig economy = Services.Config.Economy;
        int reward = distance / economy.metersPerCoin * economy.coinsPerStep;
        AddCoins(reward);
        return reward;
    }

    // Days since 1970 in UTC, so the ad limit and the daily gift start again every day
    internal static int Today => (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400);

    public int AdRewardsLeftToday
    {
        get
        {
            int watched = save.GetInt(AdDayKey) == Today ? save.GetInt(AdCountKey) : 0;
            return Math.Max(0, Services.Config.Economy.adDailyLimit - watched);
        }
    }

    public bool TryClaimAdReward()
    {
        int left = AdRewardsLeftToday;
        int reward = Services.Config.Economy.adReward;
        if (left <= 0 || reward <= 0) return false;

        int watched = Services.Config.Economy.adDailyLimit - left;
        save.SetInts(AdDayKey, Today, AdCountKey, watched + 1);
        AddCoins(reward);
        return true;
    }
}
