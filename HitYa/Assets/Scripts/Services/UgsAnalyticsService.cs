using System;
using Unity.Services.Analytics;
using Unity.Services.Core;

// UGS implementation of IAnalyticsService. The only script in the project that touches Unity.Services.Analytics.
public class UgsAnalyticsService : IAnalyticsService
{
    public void ConfigAssigned(string assignmentId, int metersPerCoin)
    {
        Record(new ConfigAssignedEvent
        {
            AssignmentId = assignmentId ?? string.Empty,
            MetersPerCoin = metersPerCoin
        }, $"config_assigned(assignment_id={assignmentId}, meters_per_coin={metersPerCoin})");
    }

    public void LevelStarted(int levelIndex, int batId, string batName, int coinsBalance)
    {
        Record(new LevelStartedEvent
        {
            LevelIndex = levelIndex,
            BatId = batId,
            BatName = batName ?? string.Empty,
            CoinsBalance = coinsBalance
        }, $"level_started(level_index={levelIndex}, bat_id={batId}, bat_name={batName}, coins_balance={coinsBalance})");
    }

    public void LevelEnded(
        int levelIndex,
        int distanceM,
        int coinsEarned,
        int launchAngle,
        int launchPower,
        int perfectBounces,
        int maxBounces,
        int durationSec,
        int stars,
        bool nextMapUnlocked)
    {
        Record(new LevelEndedEvent
        {
            LevelIndex = levelIndex,
            DistanceM = distanceM,
            CoinsEarned = coinsEarned,
            LaunchAngle = launchAngle,
            LaunchPower = launchPower,
            PerfectBounces = perfectBounces,
            MaxBounces = maxBounces,
            DurationSec = durationSec,
            Stars = stars,
            NextMapUnlocked = nextMapUnlocked
        }, $"level_ended(level_index={levelIndex}, distance_m={distanceM}, coins_earned={coinsEarned}, bounces={perfectBounces}/{maxBounces}, duration_sec={durationSec})");
    }

    public void PerfectBounceResolved(int levelIndex, int bounceNumber, string result, int distanceM)
    {
        Record(new PerfectBounceResolvedEvent
        {
            LevelIndex = levelIndex,
            BounceNumber = bounceNumber,
            Result = result ?? string.Empty,
            DistanceM = distanceM
        }, $"perfect_bounce_resolved(level_index={levelIndex}, bounce_number={bounceNumber}, result={result}, distance_m={distanceM})");
    }

    public void RunExitedEarly(int levelIndex, string exitAction, int distanceM)
    {
        Record(new RunExitedEarlyEvent
        {
            LevelIndex = levelIndex,
            ExitAction = exitAction ?? string.Empty,
            DistanceM = distanceM
        }, $"run_exited_early(level_index={levelIndex}, exit_action={exitAction}, distance_m={distanceM})");
    }

    public void ShopOpened(string source, int coinsBalance, int gemsBalance, int ownedBatsCount, int equippedBatId)
    {
        Record(new ShopOpenedEvent
        {
            Source = source ?? string.Empty,
            CoinsBalance = coinsBalance,
            GemsBalance = gemsBalance,
            OwnedBatsCount = ownedBatsCount,
            EquippedBatId = equippedBatId
        }, $"shop_opened(source={source}, coins_balance={coinsBalance}, gems_balance={gemsBalance}, owned_bats_count={ownedBatsCount}, equipped_bat_id={equippedBatId})");
    }

    public void DailyDealClicked(int batId, int discountPct, bool canAfford)
    {
        Record(new DailyDealClickedEvent
        {
            BatId = batId,
            DiscountPct = discountPct,
            CanAfford = canAfford
        }, $"daily_deal_clicked(bat_id={batId}, discount_pct={discountPct}, can_afford={canAfford})");
    }

    public void ItemAcquired(int batId, string batName, int price, bool isDailyDeal, int coinsAfter)
    {
        Record(new ItemAcquiredEvent
        {
            BatId = batId,
            BatName = batName ?? string.Empty,
            Price = price,
            IsDailyDeal = isDailyDeal,
            CoinsAfter = coinsAfter
        }, $"item_acquired(bat_id={batId}, bat_name={batName}, price={price}, is_daily_deal={isDailyDeal}, coins_after={coinsAfter})");
    }

    public void BatEquipped(int batId, string batName, int powerBonusPct)
    {
        Record(new BatEquippedEvent
        {
            BatId = batId,
            BatName = batName ?? string.Empty,
            PowerBonusPct = powerBonusPct
        }, $"bat_equipped(bat_id={batId}, bat_name={batName}, power_bonus_pct={powerBonusPct})");
    }

    public void DailyGiftClaimed(int gemsReward, int coinsReward, int gemsBalance, int coinsBalance)
    {
        Record(new DailyGiftClaimedEvent
        {
            GemsReward = gemsReward,
            CoinsReward = coinsReward,
            GemsBalance = gemsBalance,
            CoinsBalance = coinsBalance
        }, $"daily_gift_claimed(gems_reward={gemsReward}, coins_reward={coinsReward}, gems_balance={gemsBalance}, coins_balance={coinsBalance})");
    }

    public void TutorialReplayed(string source, int coinsBalance)
    {
        Record(new TutorialReplayedEvent
        {
            Source = source ?? string.Empty,
            CoinsBalance = coinsBalance
        }, $"tutorial_replayed(source={source}, coins_balance={coinsBalance})");
    }

    public void RequestDataDeletion()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            GameLog.LogDev("[Analytics] Skipped RequestDataDeletion (UnityServices not initialized).");
            return;
        }

        try
        {
            AnalyticsService.Instance.RequestDataDeletion();
            GameLog.LogDev("[Analytics] Requested data deletion.");
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Analytics] Failed requesting data deletion: {e.Message}");
        }
    }

    // Check UnityServices.State (not BackendInit.IsOnline) so offline events still buffer
    // into the Unity Analytics DiskCache and upload automatically once connectivity returns.
    private static void Record(Unity.Services.Analytics.Event analyticsEvent, string debugSummary)
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            GameLog.LogDev($"[Analytics] Skipped {debugSummary} (UnityServices not initialized).");
            return;
        }

        try
        {
            AnalyticsService.Instance.RecordEvent(analyticsEvent);
            GameLog.LogDev($"[Analytics] Recorded {debugSummary}");
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Analytics] Failed recording {debugSummary}: {e.Message}");
        }
    }

    private class ConfigAssignedEvent : Unity.Services.Analytics.Event
    {
        public ConfigAssignedEvent() : base("config_assigned") { }
        public string AssignmentId { set { SetParameter("assignment_id", value); } }
        public int MetersPerCoin { set { SetParameter("meters_per_coin", value); } }
    }

    private class LevelStartedEvent : Unity.Services.Analytics.Event
    {
        public LevelStartedEvent() : base("level_started") { }
        public int LevelIndex { set { SetParameter("level_index", value); } }
        public int BatId { set { SetParameter("bat_id", value); } }
        public string BatName { set { SetParameter("bat_name", value); } }
        public int CoinsBalance { set { SetParameter("coins_balance", value); } }
    }

    private class LevelEndedEvent : Unity.Services.Analytics.Event
    {
        public LevelEndedEvent() : base("level_ended") { }
        public int LevelIndex { set { SetParameter("level_index", value); } }
        public int DistanceM { set { SetParameter("distance_m", value); } }
        public int CoinsEarned { set { SetParameter("coins_earned", value); } }
        public int LaunchAngle { set { SetParameter("launch_angle", value); } }
        public int LaunchPower { set { SetParameter("launch_power", value); } }
        public int PerfectBounces { set { SetParameter("perfect_bounces", value); } }
        public int MaxBounces { set { SetParameter("max_bounces", value); } }
        public int DurationSec { set { SetParameter("duration_sec", value); } }
        public int Stars { set { SetParameter("stars", value); } }
        public bool NextMapUnlocked { set { SetParameter("next_map_unlocked", value); } }
    }

    private class PerfectBounceResolvedEvent : Unity.Services.Analytics.Event
    {
        public PerfectBounceResolvedEvent() : base("perfect_bounce_resolved") { }
        public int LevelIndex { set { SetParameter("level_index", value); } }
        public int BounceNumber { set { SetParameter("bounce_number", value); } }
        public string Result { set { SetParameter("result_str", value); } }
        public int DistanceM { set { SetParameter("distance_m", value); } }
    }

    private class RunExitedEarlyEvent : Unity.Services.Analytics.Event
    {
        public RunExitedEarlyEvent() : base("run_exited_early") { }
        public int LevelIndex { set { SetParameter("level_index", value); } }
        public string ExitAction { set { SetParameter("exit_action", value); } }
        public int DistanceM { set { SetParameter("distance_m", value); } }
    }

    private class ShopOpenedEvent : Unity.Services.Analytics.Event
    {
        public ShopOpenedEvent() : base("shop_opened") { }
        public string Source { set { SetParameter("source", value); } }
        public int CoinsBalance { set { SetParameter("coins_balance", value); } }
        public int GemsBalance { set { SetParameter("gems_balance", value); } }
        public int OwnedBatsCount { set { SetParameter("owned_bats_count", value); } }
        public int EquippedBatId { set { SetParameter("equipped_bat_id", value); } }
    }

    private class DailyDealClickedEvent : Unity.Services.Analytics.Event
    {
        public DailyDealClickedEvent() : base("daily_deal_clicked") { }
        public int BatId { set { SetParameter("bat_id", value); } }
        public int DiscountPct { set { SetParameter("discount_pct", value); } }
        public bool CanAfford { set { SetParameter("can_afford", value); } }
    }

    private class ItemAcquiredEvent : Unity.Services.Analytics.Event
    {
        public ItemAcquiredEvent() : base("item_acquired") { }
        public int BatId { set { SetParameter("bat_id", value); } }
        public string BatName { set { SetParameter("bat_name", value); } }
        public int Price { set { SetParameter("price", value); } }
        public bool IsDailyDeal { set { SetParameter("is_daily_deal", value); } }
        public int CoinsAfter { set { SetParameter("coins_after", value); } }
    }

    private class BatEquippedEvent : Unity.Services.Analytics.Event
    {
        public BatEquippedEvent() : base("bat_equipped") { }
        public int BatId { set { SetParameter("bat_id", value); } }
        public string BatName { set { SetParameter("bat_name", value); } }
        public int PowerBonusPct { set { SetParameter("power_bonus_pct", value); } }
    }

    private class DailyGiftClaimedEvent : Unity.Services.Analytics.Event
    {
        public DailyGiftClaimedEvent() : base("daily_gift_claimed") { }
        public int GemsReward { set { SetParameter("gems_reward", value); } }
        public int CoinsReward { set { SetParameter("coins_reward", value); } }
        public int GemsBalance { set { SetParameter("gems_balance", value); } }
        public int CoinsBalance { set { SetParameter("coins_balance", value); } }
    }

    private class TutorialReplayedEvent : Unity.Services.Analytics.Event
    {
        public TutorialReplayedEvent() : base("tutorial_replayed") { }
        public string Source { set { SetParameter("source", value); } }
        public int CoinsBalance { set { SetParameter("coins_balance", value); } }
    }
}
