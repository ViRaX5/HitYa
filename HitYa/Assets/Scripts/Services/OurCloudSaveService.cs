using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.CloudSave;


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
        if (!BackendInit.IsOnline) return;
        try
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { _CloudKey });
            if(!items.TryGetValue(_CloudKey, out var item))
            {
                HandleMissingCloudSave();
                return;
            }
            SaveData cloudData = item.Value.GetAs<SaveData>();
            if(cloudData == null)
            {
                HandleMissingCloudSave();
                return;
            }
            cloudData.values ??= new Dictionary<string, int>();
            if(!_hasLocalFile || cloudData.savedAtUtc >= _data.savedAtUtc)
            {
                bool wasTampered = _tamperDetected;
                _data = cloudData;
                _hasLocalFile = true;
                _isDirty = false;
                _tamperDetected = false;
                SaveLocal(createBackup: !wasTampered);
            }
            else
            {
                _isDirty = true;
                SaveLocal();
            }
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Load] Cloud load failed: {e.Message}");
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
        try
        {
            if (!BackendInit.IsOnline)
            {
                bool connected = await BackendInit.InitializeAsync(_environment);
                if (!connected) return;
            }
            long pushedTimestamp = _data.savedAtUtc;
            var dataToSave = new Dictionary<string, object>
            {
                {_CloudKey, _data }
            };
            await CloudSaveService.Instance.Data.Player.SaveAsync(dataToSave);
            if(_data.savedAtUtc == pushedTimestamp)
            {
                _isDirty = false;
                SaveLocal(createBackup: false);
            }
        }
        catch(Exception e)
        {
            GameLog.LogWarning($"[Push] Cloud push failed: {e.Message}");
            _isDirty = true;
        }
        finally
        {
            _isPushing = false;
        }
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
        _data.savedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _isDirty = true;
        _hasLocalFile = true;
        SaveLocal();
    }

    private void HandleMissingCloudSave()
    {
        if (_hasLocalFile)
        {
            _isDirty = true;
            SaveLocal();
        }
        else if (_tamperDetected)
        {
            // Cloud confirmed empty for this account; clear corrupted files so the player isn't locked out
            _tamperDetected = false;
            DeleteCorruptedFiles();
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

    private void DeleteCorruptedFiles()
    {
        try
        {
            if (File.Exists(_filePath)) File.Delete(_filePath);
            if (File.Exists(_backupPath)) File.Delete(_backupPath);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Load] Failed deleting corrupted save files: {e.Message}");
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
        public Dictionary<string, int> values = new();
    }

    private class SignedSaveFile
    {
        public string payload;
        public string hash;
        public bool isDirty;
    }
}
