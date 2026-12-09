using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class OurCloudSaveService : ISaveService
{

    private const string _FileName = "save.json";
    private const string _HashSalt = "something funny for now";
    private SaveData _data = new();
    private bool _isDirty;
    private bool _hasLocalFile;
    private readonly string _filePath;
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

    }

    public Task LoadAsync()
    {
        LoadLocal(); return Task.CompletedTask; //temporary
    }

    public Task PushAsync()
    {
        return Task.CompletedTask; //temporary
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
        _data.savedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _isDirty = true;
        _hasLocalFile = true;
        SaveLocal();
    }

    private void SaveLocal()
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
            File.WriteAllText(_filePath, fileJson);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Save] Local write failed: {e.Message}");
        }

    }

    private void LoadLocal()
    {
        if(!File.Exists(_filePath))
        {
            ResetLocalState();
            return;
        }
        try
        {
            string json = File.ReadAllText(_filePath);
            SignedSaveFile file = JsonConvert.DeserializeObject<SignedSaveFile>(json);
            if(file == null || string.IsNullOrEmpty(file.payload) || string.IsNullOrEmpty(file.hash))
            {
                GameLog.LogError("invalid file");
                ResetLocalState();
                return;
            }
            string expectedHash = ComputeHash(file.payload);
            if(expectedHash != file.hash)
            {
                GameLog.LogWarning("Tampered file detected");
                ResetLocalState();
                return;
            }
            SaveData savedData = JsonConvert.DeserializeObject<SaveData>(file.payload);
            if(savedData == null)
            {
                GameLog.LogWarning("no data saved");
                ResetLocalState();
                return;
            }
            _data = savedData;
            _data.values ??= new Dictionary<string, int>();
            _isDirty = file.isDirty;
            _hasLocalFile = true;
        }
        catch(Exception e)
        {
            GameLog.LogWarning($"[Load] Local load failed: {e.Message}");
            ResetLocalState();
        }
    }

    private static string ComputeHash(string payload)
    {
        using var sha = SHA256.Create();
        //byte[] payload_salt = Encoding.UTF8.GetBytes(payload + _HashSalt);
        //byte[] hashBytes = sha.ComputeHash(payload_salt);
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

    [Serializable]
    private class SaveData
    {
        public int version = 1;
        public long savedAtUtc;
        public Dictionary<string, int> values = new();
    }

    [Serializable]
    private class SignedSaveFile
    {
        public string payload;
        public string hash;
        public bool isDirty;
    }
}
