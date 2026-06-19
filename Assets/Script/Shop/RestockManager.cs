// RestockManager.cs
// Handles the player purchasing wholesale stock to fill their shop shelves.

using UnityEngine;

namespace BeybladeShop
{
    public class RestockManager : MonoBehaviour
    {
        public static RestockManager Instance { get; private set; }

        [SerializeField] private WholesaleShopDatabase _database;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ─── Purchase Helpers ─────────────────────────────────────────────────────

        /// <summary>Player buys qty packs from the wholesale supplier.</summary>
        public bool BuyPacks(BeybladePackData pack, int qty)
        {
            if (!ShopProgressionSystem.Instance.IsPackTierUnlocked(pack.tier))
            {
                Debug.LogWarning($"[Restock] Pack tier {pack.tier} not yet unlocked.");
                return false;
            }

            float totalCost = pack.marketBuyValue * qty;
            if (!PlayerInventory.Instance.TrySpend(totalCost))
            {
                Debug.LogWarning("[Restock] Not enough money.");
                return false;
            }

            PlayerInventory.Instance.AddPackStock(pack, qty);
            Debug.Log($"[Restock] Bought {qty}x {pack.productName} for ${totalCost:F2}");
            return true;
        }

        /// <summary>Player buys qty stadiums from the wholesale supplier.</summary>
        public bool BuyStadium(StadiumData stadium, int qty)
        {
            float totalCost = stadium.marketBuyPrice * qty;
            if (!PlayerInventory.Instance.TrySpend(totalCost))
            {
                Debug.LogWarning("[Restock] Not enough money.");
                return false;
            }

            PlayerInventory.Instance.AddStadiumStock(stadium, qty);
            Debug.Log($"[Restock] Bought {qty}x {stadium.productName} for ${totalCost:F2}");
            return true;
        }

        /// <summary>Player buys qty launchers from the wholesale supplier.</summary>
        public bool BuyLauncher(LauncherData launcher, int qty)
        {
            float totalCost = launcher.marketBuyPrice * qty;
            if (!PlayerInventory.Instance.TrySpend(totalCost))
            {
                Debug.LogWarning("[Restock] Not enough money.");
                return false;
            }

            PlayerInventory.Instance.AddLauncherStock(launcher, qty);
            Debug.Log($"[Restock] Bought {qty}x {launcher.productName} for ${totalCost:F2}");
            return true;
        }

        public WholesaleShopDatabase GetDatabase() => _database;
    }
}
