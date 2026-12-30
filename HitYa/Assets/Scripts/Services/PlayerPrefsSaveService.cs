// PlayerPrefsSaveService.cs: today's "how", saved on the phone
using System.Threading.Tasks;
using UnityEngine;
public class PlayerPrefsSaveService : ISaveService
{
    public int GetInt(string key, int fallback = 0) => PlayerPrefs.GetInt(key, fallback);
    public void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();                  // write now: the phone may close us any time
    }

    public void SetInts(string firstKey, int firstValue, string secondKey, int secondValue)
    {
        PlayerPrefs.SetInt(firstKey, firstValue);
        PlayerPrefs.SetInt(secondKey, secondValue);
        PlayerPrefs.Save();
    }

    public bool HasUnsavedChanges => false;

    public void SaveNow() => PlayerPrefs.Save();

    public Task LoadAsync()
    {
        return Task.CompletedTask;
    }

    public Task PushAsync()
    {
        return Task.CompletedTask;
    }

    public Task LoadForSwitchedAccountAsync()
    {
        return Task.CompletedTask;
    }
}

