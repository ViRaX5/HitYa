using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;

// Uploads saved progress in the background while Bootstrap keeps gameplay running locally.
public class ProgressSync : MonoBehaviour
{
    private const string CloudProgressKey = "progress_v1";
    private const float CheckInterval = 5f;
    private const float RetryInterval = 20f;

    private PlayerPrefsSaveService save;

    public void Configure(PlayerPrefsSaveService saveService)
    {
        save = saveService;
    }

    IEnumerator Start()
    {
        var checkDelay = new WaitForSecondsRealtime(CheckInterval);
        var retryDelay = new WaitForSecondsRealtime(RetryInterval);
        yield return null;

        while (true)
        {
            if (!save.HasPendingProgress || Application.internetReachability == NetworkReachability.NotReachable)
            {
                yield return checkDelay;
                continue;
            }

            Task<bool> sync = UploadProgress();
            while (!sync.IsCompleted) yield return null;
            yield return sync.Result ? checkDelay : retryDelay;
        }
    }

    private async Task<bool> UploadProgress()
    {
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (this == null) return false;

            if (!AuthenticationService.Instance.IsAuthorized)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            if (this == null) return false;

            long revision = save.ProgressRevision;
            var data = new Dictionary<string, object> { { CloudProgressKey, save.GetProgress() } };
            await CloudSaveService.Instance.Data.Player.SaveAsync(data);

            if (this == null) return false;
            save.MarkProgressSynced(revision);
            GameLog.LogDev("[Cloud Save] Progress uploaded.");
            return true;
        }
        catch (Exception exception)
        {
            GameLog.LogWarning($"[Cloud Save] Progress is saved locally. Upload will retry ({exception.GetType().Name}).");
            return false;
        }
    }
}
