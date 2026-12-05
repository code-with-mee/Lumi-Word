using System;
using System.IO;
using UnityEngine;

namespace Lumi.Core
{
    /// <summary>
    /// JSON save with crash safety (F-K1): write to save.tmp, keep the previous file as save.bak,
    /// then move the temp file into place. Loading falls back to the backup if the main file is bad.
    /// </summary>
    public sealed class SaveService
    {
        readonly string _dir;
        string MainPath => Path.Combine(_dir, "save.json");
        string TempPath => Path.Combine(_dir, "save.tmp");
        string BackupPath => Path.Combine(_dir, "save.bak");

        public PlayerData Data { get; private set; }

        public SaveService(string directory = null)
        {
            _dir = directory ?? Application.persistentDataPath;
            Directory.CreateDirectory(_dir);
        }

        public PlayerData Load()
        {
            Data = TryRead(MainPath) ?? TryRead(BackupPath) ?? new PlayerData();
            Migrate(Data);
            return Data;
        }

        public void Save()
        {
            if (Data == null) return;
            var json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(TempPath, json);
            if (File.Exists(MainPath)) File.Copy(MainPath, BackupPath, true);
            if (File.Exists(MainPath)) File.Delete(MainPath);
            File.Move(TempPath, MainPath);
        }

        public void ResetAll()
        {
            foreach (var p in new[] { MainPath, TempPath, BackupPath })
                if (File.Exists(p)) File.Delete(p);
            Data = new PlayerData();
        }

        static PlayerData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var text = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(text)) return null;
                return JsonUtility.FromJson<PlayerData>(text);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lumi] Could not read save '{path}': {e.Message}");
                return null;
            }
        }

        static void Migrate(PlayerData d)
        {
            d.progress ??= new();
            d.hints ??= new();
            d.settings ??= new();
            d.flags ??= new();
            d.gift ??= new();
            d.shop ??= new();
            d.shop.ownedScenes ??= new();
            foreach (var p in d.progress) p.current ??= new CurrentWord();
            d.version = PlayerData.CurrentVersion;
        }
    }
}
