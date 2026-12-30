using Newtonsoft.Json;
using System;
using System.IO;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.RemoteConfig;
using UnityEngine;

// Fetches economy overrides from Unity Remote Config with an environment-scoped local JSON cache.
public class OurRemoteConfigService : IConfigService
{
    private const string KeyMetersPerCoin = "metersPerCoin";
    private const string KeyUpgradeBaseCost = "upgradeBaseCost";
    private const string KeyUpgradeGrowth = "upgradeGrowth";
    private const string KeyDailyDealBatId = "dailyDealBatId";
    private const string KeyDailyDealDiscountPercent = "dailyDealDiscountPercent";
    private const string KeyBatPowerBonusPercent = "batPowerBonusPercent";
    private const string KeyEnabledBatIds = "enabledBatIds";
    private const string KeyAdReward = "adReward";
    private const string KeyAdDailyLimit = "adDailyLimit";

    private readonly EconomyConfig _defaults;
    private readonly string _environment;
    private readonly string _cachePath;

    public EconomyConfig Economy { get; }
    public string LastAssignmentId { get; private set; } = string.Empty;
    public bool LastFetchSucceeded { get; private set; }

    public OurRemoteConfigService(EconomyConfig defaults, string environment)
    {
        if (defaults != null)
        {
            _defaults = defaults;
            Economy = ScriptableObject.Instantiate(defaults);
        }
        else
        {
            GameLog.LogWarning("[RemoteConfig] Missing default EconomyConfig asset; using runtime defaults.");
            _defaults = ScriptableObject.CreateInstance<EconomyConfig>();
            Economy = ScriptableObject.Instantiate(_defaults);
        }

        if (environment == "development" || environment == "production")
        {
            _environment = environment;
        }
        else
        {
            GameLog.LogWarning($"[RemoteConfig] Invalid environment '{environment}', defaulting to development.");
            _environment = "development";
        }

        _cachePath = Path.Combine(Application.persistentDataPath, $"remote_config_{_environment}.json");
    }

    public async Task FetchAsync()
    {
        LastFetchSucceeded = false;
        LastAssignmentId = string.Empty;
        LoadLocalCache();

        if (!BackendInit.IsOnline ||
            UnityServices.State != ServicesInitializationState.Initialized ||
            !AuthenticationService.Instance.IsSignedIn)
        {
            GameLog.LogDev($"[RemoteConfig] Offline or not signed in ({_environment}); using cached/default config.");
            return;
        }

        try
        {
            await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
            if (RemoteConfigService.Instance.requestStatus != ConfigRequestStatus.Success)
            {
                GameLog.LogWarning($"[RemoteConfig] Fetch did not succeed (status: {RemoteConfigService.Instance.requestStatus}); keeping cached/default config.");
                return;
            }

            ApplyRemoteConfig(RemoteConfigService.Instance.appConfig);
            LastAssignmentId = RemoteConfigService.Instance.appConfig.assignmentId ?? string.Empty;
            LastFetchSucceeded = true;
            SaveLocalCache();
            GameLog.LogDev($"[RemoteConfig] Fetched and applied remote config ({_environment}, assignmentId={LastAssignmentId}).");
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[RemoteConfig] Fetch failed: {e.Message}");
        }
    }

    private void ApplyRemoteConfig(RuntimeConfig config)
    {
        if (config == null) return;

        Economy.metersPerCoin = Mathf.Max(1, config.GetInt(KeyMetersPerCoin, _defaults.metersPerCoin));
        Economy.upgradeBaseCost = Mathf.Max(1, config.GetInt(KeyUpgradeBaseCost, _defaults.upgradeBaseCost));

        float growth = config.GetFloat(KeyUpgradeGrowth, _defaults.upgradeGrowth);
        Economy.upgradeGrowth = float.IsNaN(growth) || float.IsInfinity(growth)
            ? Mathf.Max(1f, _defaults.upgradeGrowth)
            : Mathf.Max(1f, growth);

        Economy.dailyDealBatId = config.GetInt(KeyDailyDealBatId, _defaults.dailyDealBatId);
        Economy.dailyDealDiscountPercent = Mathf.Clamp(
            config.GetInt(KeyDailyDealDiscountPercent, _defaults.dailyDealDiscountPercent), 0, 99);

        int[] bonuses = ReadIntArray(config, KeyBatPowerBonusPercent);
        Economy.batPowerBonusPercent = bonuses != null && bonuses.Length > 0
            ? bonuses
            : CloneArray(_defaults.batPowerBonusPercent);

        int[] enabled = ReadIntArray(config, KeyEnabledBatIds);
        Economy.enabledBatIds = enabled != null
            ? enabled
            : CloneArray(_defaults.enabledBatIds);

        Economy.adReward = Mathf.Max(0, config.GetInt(KeyAdReward, _defaults.adReward));
        Economy.adDailyLimit = Mathf.Max(0, config.GetInt(KeyAdDailyLimit, _defaults.adDailyLimit));
    }

    private void LoadLocalCache()
    {
        if (!File.Exists(_cachePath)) return;

        try
        {
            string json = File.ReadAllText(_cachePath);
            CachedConfig cached = JsonConvert.DeserializeObject<CachedConfig>(json);
            if (cached == null)
            {
                GameLog.LogWarning("[RemoteConfig] Local cache was empty or invalid; using defaults.");
                return;
            }

            Economy.metersPerCoin = Mathf.Max(1, cached.metersPerCoin ?? _defaults.metersPerCoin);
            Economy.upgradeBaseCost = Mathf.Max(1, cached.upgradeBaseCost ?? _defaults.upgradeBaseCost);

            float growth = cached.upgradeGrowth ?? _defaults.upgradeGrowth;
            Economy.upgradeGrowth = float.IsNaN(growth) || float.IsInfinity(growth)
                ? Mathf.Max(1f, _defaults.upgradeGrowth)
                : Mathf.Max(1f, growth);

            Economy.dailyDealBatId = cached.dailyDealBatId ?? _defaults.dailyDealBatId;
            Economy.dailyDealDiscountPercent = Mathf.Clamp(
                cached.dailyDealDiscountPercent ?? _defaults.dailyDealDiscountPercent, 0, 99);

            Economy.batPowerBonusPercent = cached.batPowerBonusPercent != null && cached.batPowerBonusPercent.Length > 0
                ? cached.batPowerBonusPercent
                : CloneArray(_defaults.batPowerBonusPercent);

            Economy.enabledBatIds = cached.enabledBatIds != null
                ? cached.enabledBatIds
                : CloneArray(_defaults.enabledBatIds);

            Economy.adReward = Mathf.Max(0, cached.adReward ?? _defaults.adReward);
            Economy.adDailyLimit = Mathf.Max(0, cached.adDailyLimit ?? _defaults.adDailyLimit);

            GameLog.LogDev($"[RemoteConfig] Loaded local cache ({_environment}).");
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[RemoteConfig] Failed loading local cache: {e.Message}");
        }
    }

    private void SaveLocalCache()
    {
        try
        {
            var cached = new CachedConfig
            {
                metersPerCoin = Economy.metersPerCoin,
                upgradeBaseCost = Economy.upgradeBaseCost,
                upgradeGrowth = Economy.upgradeGrowth,
                dailyDealBatId = Economy.dailyDealBatId,
                dailyDealDiscountPercent = Economy.dailyDealDiscountPercent,
                batPowerBonusPercent = Economy.batPowerBonusPercent,
                enabledBatIds = Economy.enabledBatIds,
                adReward = Economy.adReward,
                adDailyLimit = Economy.adDailyLimit
            };

            string json = JsonConvert.SerializeObject(cached);
            File.WriteAllText(_cachePath, json);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[RemoteConfig] Failed saving local cache: {e.Message}");
        }
    }

    private static int[] ReadIntArray(RuntimeConfig config, string key)
    {
        if (!config.HasKey(key)) return null;

        string json = config.GetJson(key, null);
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonConvert.DeserializeObject<int[]>(json);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[RemoteConfig] Failed parsing '{key}': {e.Message}");
            return null;
        }
    }

    private static int[] CloneArray(int[] source)
    {
        if (source == null) return null;

        var copy = new int[source.Length];
        Array.Copy(source, copy, source.Length);
        return copy;
    }

    private struct UserAttributes { }
    private struct AppAttributes { }

    private class CachedConfig
    {
        public int? metersPerCoin;
        public int? upgradeBaseCost;
        public float? upgradeGrowth;
        public int? dailyDealBatId;
        public int? dailyDealDiscountPercent;
        public int[] batPowerBonusPercent;
        public int[] enabledBatIds;
        public int? adReward;
        public int? adDailyLimit;
    }
}
