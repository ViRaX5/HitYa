// Analytics wrapper interface so Game screens never call the Unity Analytics SDK directly.
public interface IAnalyticsService
{
    void ConfigAssigned(string assignmentId, int metersPerCoin);

    void LevelStarted(int levelIndex, int batId, string batName, int coinsBalance);

    void LevelEnded(
        int levelIndex,
        int distanceM,
        int coinsEarned,
        int launchAngle,
        int launchPower,
        int perfectBounces,
        int maxBounces,
        int durationSec,
        int stars,
        bool nextMapUnlocked);

    void PerfectBounceResolved(int levelIndex, int bounceNumber, string result, int distanceM);

    void RunExitedEarly(int levelIndex, string exitAction, int distanceM);

    void ShopOpened(string source, int coinsBalance, int gemsBalance, int ownedBatsCount, int equippedBatId);

    void DailyDealClicked(int batId, int discountPct, bool canAfford);

    void ItemAcquired(int batId, string batName, int price, bool isDailyDeal, int coinsAfter);

    void BatEquipped(int batId, string batName, int powerBonusPct);

    void DailyGiftClaimed(int gemsReward, int coinsReward, int gemsBalance, int coinsBalance);

    void TutorialReplayed(string source, int coinsBalance);

    void RequestDataDeletion();
}
