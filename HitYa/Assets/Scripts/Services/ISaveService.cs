// ISaveService.cs: the contract. What, not how.
using System.Threading.Tasks;

public interface ISaveService
{
    int GetInt(string key, int fallback = 0);
    void SetInt(string key, int value);
    void SetInts(string firstKey, int firstValue, string secondKey, int secondValue);

    bool HasUnsavedChanges { get; }      // true while there is progress the cloud doesn't have yet

    void SaveNow();                      // synchronous local flush on focus lost / pause / quit (no network call)
    Task LoadAsync();
    Task PushAsync();
    Task LoadForSwitchedAccountAsync();   // after a sign-in to another account: that account's cloud save replaces the one on this phone
}

