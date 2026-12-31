using System;

public class GemService : IGemService
{
    internal const string GemsKey = "gems";
    private const string StartingGemsKey = "gems.starting.given";
    private const string DailyGiftDayKey = "gift.day";
    private readonly ISaveService save;

    public GemService(ISaveService saveService)
    {
        save = saveService ?? throw new ArgumentNullException(nameof(saveService));

        // A new player gets the starting gems once (EconomyConfig.startingGems)
        if (save.GetInt(StartingGemsKey) == 0)
            save.SetInts(GemsKey, checked(Balance + Services.Config.Economy.startingGems), StartingGemsKey, 1);
    }

    public int Balance => save.GetInt(GemsKey);

    public void AddGems(int amount)
    {
        if (amount <= 0) return;
        save.SetInt(GemsKey, checked(Balance + amount));
    }

    public bool TryBuyCoins(int gemCost, int coins)
    {
        int balance = Balance;
        if (gemCost <= 0 || coins <= 0 || gemCost > balance) return false;

        save.SetInts(GemsKey, balance - gemCost, CoinService.CoinsKey, checked(save.GetInt(CoinService.CoinsKey) + coins));
        return true;
    }

    public bool TryPurchase(int amount, string ownershipKey)
    {
        int balance = Balance;
        if (amount <= 0 || amount > balance || save.GetInt(ownershipKey) != 0) return false;

        save.SetInts(GemsKey, balance - amount, ownershipKey, 1);
        return true;
    }

    public bool CanClaimDailyGift => save.GetInt(DailyGiftDayKey) != CoinService.Today;

    public bool TryClaimDailyGift()
    {
        if (!CanClaimDailyGift) return false;

        EconomyConfig economy = Services.Config.Economy;
        save.SetInts(DailyGiftDayKey, CoinService.Today, GemsKey, checked(Balance + Math.Max(0, economy.dailyGiftGems)));
        if (economy.dailyGift > 0)
            save.SetInt(CoinService.CoinsKey, checked(save.GetInt(CoinService.CoinsKey) + economy.dailyGift));
        return true;
    }
}
