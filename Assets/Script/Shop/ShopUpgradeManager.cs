// ShopUpgradeManager.cs
// Handles purchasing racks, counters, and cashier NPCs to expand the shop.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [System.Serializable]
    public class RackUpgradeOption
    {
        public RackSize size;
        public float cost;
        public GameObject rackPrefab;
        public Transform placementSpot;
    }

    public class ShopUpgradeManager : MonoBehaviour
    {
        public static ShopUpgradeManager Instance { get; private set; }

        [Header("Upgrade Options")]
        [SerializeField] private List<RackUpgradeOption> _rackOptions = new()
        {
            new() { size = RackSize.Small,  cost = 20f },
            new() { size = RackSize.Normal, cost = 40f },
            new() { size = RackSize.Big,    cost = 60f },
            new() { size = RackSize.Huge,   cost = 80f },
        };

        [Header("Counter & Cashier")]
        [SerializeField] private float _counterCost         = 50f;
        [SerializeField] private float _cashierDailyCost    = 20f;
        [SerializeField] private GameObject _counterPrefab;
        [SerializeField] private GameObject _cashierPrefab;
        [SerializeField] private Transform  _counterPlacementSpot;

        public bool HasCounter   { get; private set; }
        public bool HasCashier   { get; private set; }

        public event System.Action OnShopUpgraded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ─── Rack ─────────────────────────────────────────────────────────────────

        public bool BuyRack(RackSize size)
        {
            var option = _rackOptions.Find(r => r.size == size);
            if (option == null) return false;
            if (!PlayerInventory.Instance.TrySpend(option.cost)) return false;

            if (option.rackPrefab != null && option.placementSpot != null)
                Instantiate(option.rackPrefab, option.placementSpot.position,
                            option.placementSpot.rotation);

            Debug.Log($"[ShopUpgrade] Bought {size} rack for ${option.cost}");
            OnShopUpgraded?.Invoke();
            return true;
        }

        // ─── Counter ──────────────────────────────────────────────────────────────

        public bool BuyCounter()
        {
            if (HasCounter) { Debug.LogWarning("[ShopUpgrade] Counter already placed."); return false; }
            if (!PlayerInventory.Instance.TrySpend(_counterCost)) return false;

            if (_counterPrefab != null && _counterPlacementSpot != null)
                Instantiate(_counterPrefab, _counterPlacementSpot.position,
                            _counterPlacementSpot.rotation);

            HasCounter = true;
            Debug.Log($"[ShopUpgrade] Counter placed for ${_counterCost}");
            OnShopUpgraded?.Invoke();
            return true;
        }

        // ─── Cashier NPC ─────────────────────────────────────────────────────────

        public bool HireCashier()
        {
            if (!HasCounter) { Debug.LogWarning("[ShopUpgrade] Need counter first."); return false; }
            if (HasCashier)  { Debug.LogWarning("[ShopUpgrade] Cashier already hired."); return false; }
            if (!PlayerInventory.Instance.TrySpend(_cashierDailyCost)) return false;

            if (_cashierPrefab != null && _counterPlacementSpot != null)
                Instantiate(_cashierPrefab, _counterPlacementSpot.position,
                            _counterPlacementSpot.rotation);

            HasCashier = true;
            Debug.Log($"[ShopUpgrade] Cashier hired for ${_cashierDailyCost}/day");
            OnShopUpgraded?.Invoke();
            return true;
        }

        public float GetRackCost(RackSize size) =>
            _rackOptions.Find(r => r.size == size)?.cost ?? 0f;
    }
}
