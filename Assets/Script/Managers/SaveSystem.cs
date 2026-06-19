// SaveSystem.cs
// Simple JSON-based save/load for the player's persistent game state.

using System;
using System.IO;
using UnityEngine;

namespace BeybladeShop
{
    [Serializable]
    public class SaveData
    {
        public float money;
        public float totalRevenue;
        public int   tournamentsWon;
        public int   shopLevel;
        // Note: Part/pack references are stored as asset names and re-resolved on load.
        // For full save, extend with serialized part IDs matching ScriptableObject asset names.
    }

    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, "beyblade_save.json");

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void SaveGame()
        {
            var inv = PlayerInventory.Instance;
            var data = new SaveData
            {
                money           = inv.Money,
                totalRevenue    = inv.TotalRevenue,
                tournamentsWon  = inv.TournamentsWon,
                shopLevel       = (int)ShopProgressionSystem.Instance.CurrentLevel
            };

            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(SavePath, json);
            Debug.Log($"[SaveSystem] Saved to {SavePath}");
        }

        public SaveData LoadGame()
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("[SaveSystem] No save file found.");
                return null;
            }

            string json = File.ReadAllText(SavePath);
            var data = JsonUtility.FromJson<SaveData>(json);
            Debug.Log($"[SaveSystem] Loaded save. Money: ${data.money}");
            return data;
        }

        public void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            Debug.Log("[SaveSystem] Save deleted.");
        }

        private void OnApplicationPause(bool pause) { if (pause) SaveGame(); }
        private void OnApplicationQuit()             { SaveGame(); }
    }
}
