// PlayerPrefsSaveService.cs: today's "how", saved on the phone
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerPrefsSaveService : ISaveService
{
    private const string ProgressPendingKey = "progress.cloud.pending";
    private readonly HashSet<string> progressKeys;

    public bool HasPendingProgress { get; private set; }
    public long ProgressRevision { get; private set; }

    public PlayerPrefsSaveService(params string[] progressKeys)
    {
        this.progressKeys = new HashSet<string>(progressKeys);
        // Saves from before cloud sync need one upload if they already contain progress.
        int pending = PlayerPrefs.GetInt(ProgressPendingKey, -1);
        HasPendingProgress = pending == 1 || (pending == -1 && Array.Exists(progressKeys, PlayerPrefs.HasKey));
    }

    public int GetInt(string key, int fallback = 0) => PlayerPrefs.GetInt(key, fallback);

    public void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        if (progressKeys.Contains(key)) MarkProgressPending();
        PlayerPrefs.Save();                  // write now: the phone may close us any time
    }

    public void SetInts(string firstKey, int firstValue, string secondKey, int secondValue)
    {
        PlayerPrefs.SetInt(firstKey, firstValue);
        PlayerPrefs.SetInt(secondKey, secondValue);
        if (progressKeys.Contains(firstKey) || progressKeys.Contains(secondKey)) MarkProgressPending();
        PlayerPrefs.Save();
    }

    public Dictionary<string, int> GetProgress()
    {
        var progress = new Dictionary<string, int>();
        foreach (string key in progressKeys)
        {
            progress.Add(key, GetInt(key));
        }
        return progress;
    }

    public void MarkProgressSynced(long revision)
    {
        // A reward or purchase can arrive while the snapshot is uploading.
        if (revision != ProgressRevision) return;

        HasPendingProgress = false;
        PlayerPrefs.SetInt(ProgressPendingKey, 0);
        PlayerPrefs.Save();
    }

    private void MarkProgressPending()
    {
        ProgressRevision++;
        HasPendingProgress = true;
        PlayerPrefs.SetInt(ProgressPendingKey, 1);
    }
}

