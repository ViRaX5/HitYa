public interface ICoinService
{
    int Balance { get; }
    void AddCoins(int amount);
    bool TryPurchase(int amount, string ownershipKey);
    bool TryBuyAmount(int price, string countKey, int amount);   // takes the coins and adds to a saved count, can be repeated
    int AwardForDistance(int distance);
    int AdRewardsLeftToday { get; }     // optional ads left today (EconomyConfig.adDailyLimit)
    bool TryClaimAdReward();            // after a watched ad: adds EconomyConfig.adReward coins
}
