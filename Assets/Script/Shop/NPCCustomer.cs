// NPCCustomer.cs
// Simulates a customer visiting the shop: selects a product, pays, leaves.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public class NPCCustomer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WholesaleShopDatabase _database;

        [Header("Behaviour")]
        [SerializeField] private float _browseTime     = 3f;
        [SerializeField] private float _decideTime     = 1.5f;
        [SerializeField] private float _leaveDelay     = 2f;
        [SerializeField] private float _impulseChance  = 0.2f; // Chance to buy extra pack

        public event System.Action<NPCCustomer> OnCustomerLeft;

        // ─── Lifecycle ────────────────────────────────────────────────────────────

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(Random.Range(0.5f, _browseTime));
            yield return TryPurchase();
            yield return new WaitForSeconds(_leaveDelay);
            OnCustomerLeft?.Invoke(this);
            Destroy(gameObject);
        }

        // ─── Purchase Logic ───────────────────────────────────────────────────────

        private IEnumerator TryPurchase()
        {
            yield return new WaitForSeconds(_decideTime);

            var inv = PlayerInventory.Instance;
            var prog = ShopProgressionSystem.Instance;

            // Build a list of available items this NPC can buy
            var purchasableOptions = new List<System.Action>();

            // --- Beyblade packs ---
            foreach (var kv in inv.PackStock)
            {
                if (kv.Value <= 0) continue;
                if (!prog.IsPackTierUnlocked(kv.Key.tier)) continue;
                purchasableOptions.Add(() => BuyPacks(kv.Key));
            }

            // --- Stadiums ---
            foreach (var kv in inv.StadiumStock)
            {
                if (kv.Value <= 0) continue;
                purchasableOptions.Add(() => BuyStadium(kv.Key));
            }

            // --- Launchers ---
            foreach (var kv in inv.LauncherStock)
            {
                if (kv.Value <= 0) continue;
                purchasableOptions.Add(() => BuyLauncher(kv.Key));
            }

            if (purchasableOptions.Count == 0)
            {
                Debug.Log("[NPC] Browsed but found nothing to buy.");
                yield break;
            }

            // Pick a random available item
            purchasableOptions[Random.Range(0, purchasableOptions.Count)]?.Invoke();

            // Impulse buy a second item
            if (Random.value < _impulseChance && purchasableOptions.Count > 1)
            {
                yield return new WaitForSeconds(0.5f);
                purchasableOptions[Random.Range(0, purchasableOptions.Count)]?.Invoke();
            }
        }

        private void BuyPacks(BeybladePackData pack)
        {
            int qty = pack.GetRandomNPCBuyAmount();
            for (int i = 0; i < qty; i++)
            {
                if (!PlayerInventory.Instance.TryRemovePackStock(pack)) break;
                float price = pack.GetRandomSellPrice();
                PlayerInventory.Instance.AddMoney(price);
                Debug.Log($"[NPC] Bought {pack.productName} x1 for ${price:F2}");
            }
        }

        private void BuyStadium(StadiumData stadium)
        {
            int qty = Random.Range(stadium.npcBuyAmountMin, stadium.npcBuyAmountMax + 1);
            for (int i = 0; i < qty; i++)
            {
                if (!PlayerInventory.Instance.TryRemoveStadiumStock(stadium)) break;
                float price = stadium.GetRandomSellPrice();
                PlayerInventory.Instance.AddMoney(price);
                Debug.Log($"[NPC] Bought {stadium.productName} for ${price:F2}");
            }
        }

        private void BuyLauncher(LauncherData launcher)
        {
            int qty = Random.Range(launcher.npcBuyAmountMin, launcher.npcBuyAmountMax + 1);
            for (int i = 0; i < qty; i++)
            {
                if (!PlayerInventory.Instance.TryRemoveLauncherStock(launcher)) break;
                float price = launcher.GetRandomSellPrice();
                PlayerInventory.Instance.AddMoney(price);
                Debug.Log($"[NPC] Bought {launcher.productName} for ${price:F2}");
            }
        }
    }
}
