using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RaceReaper.Core
{
    [Serializable]
    public class OwnedCar
    {
        public string carId;
        public string paintHex = "#1A1A1A";
        public float metallic = 0.6f;
        public float smoothness = 0.8f;
        public List<string> installedParts = new List<string>();
        public int performanceTier;
    }

    [Serializable]
    public class ProfileData
    {
        public int money = 5000;
        public int reputation;
        public string activeCarId;
        public List<OwnedCar> garage = new List<OwnedCar>();
        public List<string> unlockedParts = new List<string>();
        public List<string> completedRaces = new List<string>();
        public int perkPoints;
    }

    /// <summary>Persistent player progress. Saved as JSON in the user's app data folder.</summary>
    public static class PlayerProfile
    {
        const string FileName = "profile.json";
        static ProfileData _data;

        public static ProfileData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        static string PathOnDisk => Path.Combine(Application.persistentDataPath, FileName);

        public static void Load()
        {
            try
            {
                _data = File.Exists(PathOnDisk)
                    ? JsonUtility.FromJson<ProfileData>(File.ReadAllText(PathOnDisk))
                    : new ProfileData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Profile load failed, starting fresh: {e.Message}");
                _data = new ProfileData();
            }
        }

        public static void Save()
        {
            try { File.WriteAllText(PathOnDisk, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogError($"Profile save failed: {e.Message}"); }
        }

        public static void AddMoney(int amount)
        {
            Data.money = Mathf.Max(0, Data.money + amount);
            GameEvents.RaiseMoneyChanged(Data.money);
        }

        public static bool TrySpend(int amount)
        {
            if (Data.money < amount) return false;
            AddMoney(-amount);
            return true;
        }

        public static void AddReputation(int amount)
        {
            Data.reputation = Mathf.Max(0, Data.reputation + amount);
            GameEvents.RaiseReputationChanged(Data.reputation);
        }

        public static OwnedCar ActiveCar => Data.garage.Find(c => c.carId == Data.activeCarId);
    }
}
