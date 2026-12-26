using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;


public class OurCloudSaveService : ISaveService
{

    private const string _FileName = "save.json";
    private const string _BackupFileName = "save.json.bak";
    private const string _HashSalt = "something funny for now";
    private const string _CloudKey = "progress";

    private SaveData _data = new();
    private bool _isPushing;
    private bool _isDirty;
    private bool _hasLocalFile;
    private bool _tamperDetected;
    private readonly string _filePath;
    private readonly string _backupPath;
    private readonly string _environment;

    public bool HasUnsavedChanges => _isDirty;

    private static bool HasSignedInPlayer =>
        UnityServices.State == ServicesInitializationState.Initialized &&
        AuthenticationService.Instance.IsSignedIn;

    public OurCloudSaveService(string environment)
    {
        if(environment == "development" || environment == "production")
        {
            _environment = environment;
        }
        else
        {
            GameLog.LogError("Invalid environment, defaulting to development for now");
            _environment = "development";
        }
        _filePath = Path.Combine(Application.persistentDataPath, _FileName);
        _backupPath = Path.Combine(Application.persistentDataPath, _BackupFileName);
    }

    public async Task LoadAsync()
    {
        LoadLocal();
        if (!BackendInit.IsOnline || !HasSignedInPlayer) return;

        string currentPlayerId = AuthenticationService.Instance.PlayerId;
        bool foreignLocalSave = _hasLocalFile
            && !string.IsNullOrEmpty(_data.playerId)
            && !string.Equals(_data.playerId, currentPlayerId, StringComparison.Ordinal);
        try
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { _CloudKey });
            if (foreignLocalSave)
            {
                // The cloud answered: only now drop the save of the other player on this phone
                GameLog.LogWarning("[Load] Local save belongs to another player; discarding it.");
                ResetLocalState();
                _tamperDetected = false;
                DeleteLocalFiles();
            }
            if(!items.TryGetValue(_CloudKey, out var item))
            {
                HandleMissingCloudSave(currentPlayerId);
                return;
            }
            SaveData cloudData = item.Value.GetAs<SaveData>();
            if(cloudData == null)
            {
                HandleMissingCloudSave(currentPlayerId);
                return;
            }
            cloudData.values ??= new Dictionary<string, int>();
            bool cloudIsNewerOrSame = cloudData.savedAtUtc > _data.savedAtUtc
                || (cloudData.savedAtUtc == _data.savedAtUtc && cloudData.revision >= _data.revision);
            if (!_hasLocalFile || cloudIsNewerOrSame)
            {
                bool wasTampered = _tamperDetected;
                cloudData.playerId = currentPlayerId;
                _data = cloudData;
                _hasLocalFile = true;
                _isDirty = false;
                _tamperDetected = false;
                SaveLocal(createBackup: !wasTampered);
            }
            else
            {
                _data.playerId = currentPlayerId;
                _isDirty = true;
                SaveLocal();
            }
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Load] Cloud load failed: {e.Message}");
            if (foreignLocalSave)
            {
                _tamperDetected = true;   // the save of another player stays on disk, locked, until the cloud answers
            }
        }
    }

    // Called by AccountMenu after a sign-in to another account. save.json belongs to the player from before,
    // so the newer-wins rule of LoadAsync doesn't apply: the cloud save of the account replaces it.
    public async Task LoadForSwitchedAccountAsync()
    {
        if (!HasSignedInPlayer)
        {
            GameLog.LogWarning("[Load] Switched account load aborted: no signed-in player. Locking saves until cloud sync.");
            LockAsForeignSave();
            return;
        }

        string currentPlayerId = AuthenticationService.Instance.PlayerId;
        if (_hasLocalFile && string.Equals(_data.playerId, currentPlayerId, StringComparison.Ordinal))
        {
            await LoadAsync();    // signed in again to the same player: the save on this phone is its own, so newer wins as usual
            return;
        }
        if (string.IsNullOrEmpty(_data.playerId))
        {
            // A guest save made offline has no owner yet: mark it, so a push during the cloud load can't upload it to the account
            _data.playerId = "previous player";
            if (_hasLocalFile) SaveLocal(createBackup: false);
        }
        try
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { _CloudKey });

            // The cloud answered: only now drop the guest save on this phone
            ResetLocalState();
            _tamperDetected = false;
            DeleteLocalFiles();

            SaveData cloudData = items.TryGetValue(_CloudKey, out var item) ? item.Value.GetAs<SaveData>() : null;
            if (cloudData == null)
            {
                _data.playerId = currentPlayerId;    // the account has no save yet: start clean
                return;
            }

            cloudData.values ??= new Dictionary<string, int>();
            cloudData.playerId = currentPlayerId;
            _data = cloudData;
            _hasLocalFile = true;
            _isDirty = false;
            SaveLocal(createBackup: false);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Load] Cloud load after account switch failed: {e.Message}. Locking saves until cloud sync.");
            LockAsForeignSave();
        }
    }

    // Keeps the guest save on disk but marks it as another player's, so LoadAsync discards it
    // at the next online start and PushAsync never uploads it to the account.
    private void LockAsForeignSave()
    {
        _tamperDetected = true;
        if (_hasLocalFile && string.IsNullOrEmpty(_data.playerId))
        {
            _data.playerId = "previous player";
            SaveLocal(createBackup: false);
        }
    }

    public async Task PushAsync()
    {
        if(_tamperDetected)
        {
            GameLog.LogWarning("[Push] Refused: tampered local save detected.");
            return;
        }
        if (!_isDirty || _isPushing) return;
        _isPushing = true;
        bool needsFollowUpPush = false;
        string activePlayerId = null;
        try
        {
            if (!BackendInit.IsOnline || !HasSignedInPlayer)
            {
                bool connected = await BackendInit.InitializeAsync(_environment);
                if (!connected || !HasSignedInPlayer) return;
            }

            activePlayerId = AuthenticationService.Instance.PlayerId;
            if (!string.IsNullOrEmpty(_data.playerId) &&
                !string.Equals(_data.playerId, activePlayerId, StringComparison.Ordinal))
            {
                GameLog.LogWarning("[Push] Refused: local save belongs to a different player.");
                return;
            }

            _data.playerId = activePlayerId;
            long pushedTimestamp = _data.savedAtUtc;
            long pushedRevision = _data.revision;
            var snapshot = new SaveData
            {
                version = _data.version,
                savedAtUtc = _data.savedAtUtc,
                revision = _data.revision,
                playerId = _data.playerId,
                values = new Dictionary<string, int>(_data.values)
            };
            var dataToSave = new Dictionary<string, object>
            {
                { _CloudKey, snapshot }
            };
            await CloudSaveService.Instance.Data.Player.SaveAsync(dataToSave);
            // A sign-in to another account or a new edit during the upload changes playerId/revision:
            // only mark clean when nothing changed since this snapshot was taken.
            if (!_tamperDetected &&
                _data.savedAtUtc == pushedTimestamp &&
                _data.revision == pushedRevision &&
                string.Equals(_data.playerId, activePlayerId, StringComparison.Ordinal))
            {
                _isDirty = false;
                SaveLocal(createBackup: false);
            }
            else if (!_tamperDetected &&
                     _isDirty &&
                     string.Equals(_data.playerId, activePlayerId, StringComparison.Ordinal))
            {
                needsFollowUpPush = true;
            }
        }
        catch(Exception e)
        {
            GameLog.LogWarning($"[Push] Cloud push failed: {e.Message}");
            if (!_tamperDetected &&
                (activePlayerId == null || string.Equals(_data.playerId, activePlayerId, StringComparison.Ordinal)))
            {
                _isDirty = true;
            }
        }
        finally
        {
            _isPushing = false;
        }

        if (needsFollowUpPush)
        {
            await PushAsync();
        }
    }

    public void SaveNow()
    {
        if (_tamperDetected || (!_hasLocalFile && !_isDirty)) return;
        SaveLocal(createBackup: false);
    }

    public int GetInt(string key, int fallback = 0)
    {
        return _data.values.TryGetValue(key, out int value) ? value : fallback;
    }

    public void SetInt(string key, int value)
    {
        _data.values[key] = value;
        CommitLocalChange();
    }

    public void SetInts(string firstKey, int firstValue, string secondKey, int secondValue)
    {
        _data.values[firstKey] = firstValue;
        _data.values[secondKey] = secondValue;
        CommitLocalChange();
    }


    private void CommitLocalChange()
    {
        if (_tamperDetected)
        {
            GameLog.LogWarning("Tampered file detected, stopping sync");
            return;
        }
        if (string.IsNullOrEmpty(_data.playerId) && HasSignedInPlayer)
        {
            _data.playerId = AuthenticationService.Instance.PlayerId;
        }
        _data.savedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _data.revision++;
        _isDirty = true;
        _hasLocalFile = true;
        SaveLocal();
    }

    private void HandleMissingCloudSave(string currentPlayerId)
    {
        if (_hasLocalFile)
        {
            _data.playerId = currentPlayerId;
            _isDirty = true;
            SaveLocal();
        }
        else if (_tamperDetected)
        {
            // Cloud confirmed empty for this account; clear corrupted files so the player isn't locked out
            _tamperDetected = false;
            DeleteLocalFiles();
            _data.playerId = currentPlayerId;
        }
        else
        {
            _data.playerId = currentPlayerId;
        }
    }

    private void SaveLocal(bool createBackup = true)
    {
        try
        {
            string payload = JsonConvert.SerializeObject(_data);
            var signedFile = new SignedSaveFile
            {
                payload = payload,
                hash = ComputeHash(payload),
                isDirty = _isDirty
            };

            string fileJson = JsonConvert.SerializeObject(signedFile);

            if (createBackup && File.Exists(_filePath))
            {
                File.Copy(_filePath, _backupPath, overwrite: true);
            }

            File.WriteAllText(_filePath, fileJson);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Save] Local write failed: {e.Message}");
        }

    }

    private void LoadLocal()
    {
        bool primaryExists = File.Exists(_filePath);
        bool backupExists = File.Exists(_backupPath);

        if (!primaryExists && !backupExists)
        {
            ResetLocalState();
            _tamperDetected = false;
            return;
        }
 
        if (TryLoadFile(_filePath, out SaveData primaryData, out bool primaryDirty))
        {
            _data = primaryData;
            _isDirty = primaryDirty;
            _hasLocalFile = true;
            _tamperDetected = false;
            return;
        }

        if (TryLoadFile(_backupPath, out SaveData backupData, out bool backupDirty))
        {
            GameLog.LogWarning("[Load] Primary save invalid or tampered; restored from backup.");
            _data = backupData;
            _isDirty = backupDirty;
            _hasLocalFile = true;
            _tamperDetected = false;
            SaveLocal(createBackup: false);
            return;
        }

        GameLog.LogWarning("[Load] Primary and backup saves invalid or tampered; locking local saves until cloud sync.");
        ResetLocalState();
        _tamperDetected = true;
    }

    private bool TryLoadFile(string path, out SaveData data, out bool isDirty)
    {
        data = null;
        isDirty = false;

        if (!File.Exists(path)) return false;

        try
        {
            string json = File.ReadAllText(path);
            SignedSaveFile file = JsonConvert.DeserializeObject<SignedSaveFile>(json);
            if (file == null || string.IsNullOrEmpty(file.payload) || string.IsNullOrEmpty(file.hash))
            {
                GameLog.LogWarning($"[Load] Invalid save structure in {Path.GetFileName(path)}");
                return false;
            }

            string expectedHash = ComputeHash(file.payload);
            if (!string.Equals(expectedHash, file.hash, StringComparison.Ordinal))
            {
                GameLog.LogWarning($"[Load] Tampered file detected in {Path.GetFileName(path)}");
                return false;
            }

            SaveData savedData = JsonConvert.DeserializeObject<SaveData>(file.payload);
            if (savedData == null)
            {
                GameLog.LogWarning($"[Load] Empty payload in {Path.GetFileName(path)}");
                return false;
            }

            savedData.values ??= new Dictionary<string, int>();
            data = savedData;
            isDirty = file.isDirty;
            return true;
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Load] Failed reading {Path.GetFileName(path)}: {e.Message}");
            return false;
        }
    }

    private void DeleteLocalFiles()
    {
        try
        {
            if (File.Exists(_filePath)) File.Delete(_filePath);
            if (File.Exists(_backupPath)) File.Delete(_backupPath);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Load] Failed deleting local save files: {e.Message}");
        }
    }

    private static string ComputeHash(string payload)
    {
        using var sha = SHA256.Create();
        byte[] hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload + _HashSalt));
        string hashed = Convert.ToBase64String(hashBytes);
        return hashed;
    }

    private void ResetLocalState()
    {
        _data = new SaveData();
        _hasLocalFile = false;
        _isDirty = false;
    }

    private class SaveData
    {
        public int version = 1;
        public long savedAtUtc;
        public long revision;
        public string playerId;            // the player this save belongs to; a save of another player is never uploaded
        public Dictionary<string, int> values = new();
    }

    private class SignedSaveFile
    {
        public string payload;
        public string hash;
        public bool isDirty;
    }
}
