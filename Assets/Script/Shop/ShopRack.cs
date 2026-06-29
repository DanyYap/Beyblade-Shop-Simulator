// ShopRack.cs  — updated version
// Adds: self-registration, NPC standing spot, NPCTakeItem(), HasStock()

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [System.Serializable]
    public class RackSlot
    {
        public Transform slotTransform;
        public GameObject displayedItem;
        public bool IsOccupied => displayedItem != null;
    }

    public class ShopRack : MonoBehaviour
    {
        [Header("Rack Config")]
        [SerializeField] private RackSize _rackSize = RackSize.Small;

        [Header("NPC Standing Spot")]
        [SerializeField] private Transform _npcStandingSpot; // Empty GO placed in front of rack

        [Header("Slots (assigned in Inspector)")]
        [SerializeField] private List<RackSlot> _slots = new();

        // ?? Stock tracking (mirrors PlayerInventory for display purposes) ??????
        // Each slot knows which product it holds
        [SerializeField] private List<RackSlotProduct> _stockedProducts = new();

        public int MaxSlots => _rackSize switch
        {
            RackSize.Small => 3,
            RackSize.Normal => 6,
            RackSize.Big => 9,
            RackSize.Huge => 12,
            _ => 3
        };

        public float BuyCost => _rackSize switch
        {
            RackSize.Small => 20f,
            RackSize.Normal => 40f,
            RackSize.Big => 60f,
            RackSize.Huge => 80f,
            _ => 20f
        };

        // ?? Lifecycle ??????????????????????????????????????????????????????????

        private void OnEnable() => ShopRackRegistry.Instance?.Register(this);
        private void OnDisable() => ShopRackRegistry.Instance?.Unregister(this);

        // ?? NPC Interface ??????????????????????????????????????????????????????

        /// <summary>Returns the world position the NPC should stand at to browse this rack.</summary>
        public Vector3 GetStandingPosition()
        {
            return _npcStandingSpot != null
                ? _npcStandingSpot.position
                : transform.position + transform.forward * 1.2f; // fallback
        }

        /// <summary>True if this rack has anything in stock for an NPC to buy.</summary>
        public bool HasStock() => _stockedProducts.Count > 0;

        /// <summary>
        /// NPC picks a random product from this rack and adds it to their cart.
        /// Removes it from the rack's display and from PlayerInventory.
        /// </summary>
        public void NPCTakeItem(CustomerCart cart)
        {
            if (_stockedProducts.Count == 0) return;

            int idx = Random.Range(0, _stockedProducts.Count);
            RackSlotProduct product = _stockedProducts[idx];

            int qty = product.GetRandomBuyQty();

            // Remove from PlayerInventory
            bool removed = product.TryRemoveFromInventory(qty);
            if (!removed) { _stockedProducts.RemoveAt(idx); return; }

            // Add to NPC cart
            cart.AddItem(product.DisplayName, product.SellPrice, qty);

            // Remove from rack display if inventory now empty
            if (product.GetInventoryCount() <= 0)
                _stockedProducts.RemoveAt(idx);

            Debug.Log($"[ShopRack] NPC took {qty}x {product.DisplayName} at ${product.SellPrice}");
        }

        // ?? Player stocking ????????????????????????????????????????????????????

        public void StockPack(BeybladePackData pack)
        {
            _stockedProducts.Add(new RackSlotProduct(pack));
        }

        public void StockStadium(StadiumData stadium)
        {
            _stockedProducts.Add(new RackSlotProduct(stadium));
        }

        public void StockLauncher(LauncherData launcher)
        {
            _stockedProducts.Add(new RackSlotProduct(launcher));
        }
    }

    // ?? Product wrapper ???????????????????????????????????????????????????????
    // Wraps any product type so ShopRack doesn't need to know the difference.

    [System.Serializable]
    public class RackSlotProduct
    {
        private BeybladePackData _pack;
        private StadiumData _stadium;
        private LauncherData _launcher;

        public RackSlotProduct(BeybladePackData p) { _pack = p; }
        public RackSlotProduct(StadiumData s) { _stadium = s; }
        public RackSlotProduct(LauncherData l) { _launcher = l; }

        public string DisplayName =>
            _pack != null ? _pack.productName :
            _stadium != null ? _stadium.productName :
            _launcher != null ? _launcher.productName : "Unknown";

        public float SellPrice =>
            _pack != null ? _pack.GetRandomSellPrice() :
            _stadium != null ? _stadium.GetRandomSellPrice() :
            _launcher != null ? _launcher.GetRandomSellPrice() : 0f;

        public int GetRandomBuyQty() =>
            _pack != null ? _pack.GetRandomNPCBuyAmount() :
            _stadium != null ? Random.Range(_stadium.npcBuyAmountMin, _stadium.npcBuyAmountMax + 1) :
            _launcher != null ? Random.Range(_launcher.npcBuyAmountMin, _launcher.npcBuyAmountMax + 1) : 1;

        public int GetInventoryCount() =>
            _pack != null ? PlayerInventory.Instance.GetPackStock(_pack) :
            _stadium != null ? (PlayerInventory.Instance.StadiumStock.TryGetValue(_stadium, out int sv) ? sv : 0) :
            _launcher != null ? (PlayerInventory.Instance.LauncherStock.TryGetValue(_launcher, out int lv) ? lv : 0) : 0;

        public bool TryRemoveFromInventory(int qty) =>
            _pack != null ? PlayerInventory.Instance.TryRemovePackStock(_pack, qty) :
            _stadium != null ? PlayerInventory.Instance.TryRemoveStadiumStock(_stadium, qty) :
            _launcher != null ? PlayerInventory.Instance.TryRemoveLauncherStock(_launcher, qty) : false;
    }
}
