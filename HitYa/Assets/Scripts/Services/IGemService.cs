// IGemService.cs: the premium currency. Real money buys gems (later); gems buy coin packs and boosters.
public interface IGemService
{
    int Balance { get; }
    void AddGems(int amount);
    bool TryBuyCoins(int gemCost, int coins);   // takes the gems and adds the coins in one save
    bool TryPurchase(int amount, string ownershipKey);   // takes the gems and marks the item as owned in one save
    bool CanClaimDailyGift { get; }             // true once a day (UTC) until the gift is claimed
    bool TryClaimDailyGift();                   // adds EconomyConfig.dailyGiftGems and dailyGift coins
}
