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
        [SerializeField] private Transform _npcStandingSpot;

        [Header("Legacy Slots")]
        [SerializeField] private List<RackSlot> _slots = new();
        [SerializeField] private List<RackDisplaySlot> _displaySlots = new();

        [Header("Shelf Layers")]
        [SerializeField] private List<RackStockSlot> _stockSlots = new();

        public IReadOnlyList<RackStockSlot> StockSlots => _stockSlots;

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

        private void Awake()
        {
            AutoWireShelfLayers();
        }

        private void OnEnable()
        {
            ShopRackRegistry.Instance?.Register(this);
        }

        private void OnDisable()
        {
            ShopRackRegistry.Instance?.Unregister(this);
        }

        public void NotifyStockChanged()
        {
            _stockSlots.RemoveAll(slot => slot == null);
        }

        public Vector3 GetStandingPosition()
        {
            return _npcStandingSpot != null
                ? _npcStandingSpot.position
                : transform.position + transform.forward * 1.2f;
        }

        public bool HasStock()
        {
            AutoWireShelfLayers();
            foreach (RackStockSlot slot in _stockSlots)
            {
                if (slot != null && slot.HasStock)
                {
                    return true;
                }
            }

            return false;
        }

        public void NPCTakeItem(CustomerCart cart)
        {
            AutoWireShelfLayers();

            List<RackStockSlot> availableSlots = new();
            foreach (RackStockSlot slot in _stockSlots)
            {
                if (slot != null && slot.HasStock)
                {
                    availableSlots.Add(slot);
                }
            }

            if (availableSlots.Count == 0)
            {
                return;
            }

            RackStockSlot selectedSlot = availableSlots[Random.Range(0, availableSlots.Count)];
            selectedSlot.TryTakeForCustomer(cart);
        }

        public void StockPack(BeybladePackData pack)
        {
            PlayerInventory.Instance?.AddPackStock(pack, 1);
        }

        public void StockStadium(StadiumData stadium)
        {
            PlayerInventory.Instance?.AddStadiumStock(stadium, 1);
        }

        public void StockLauncher(LauncherData launcher)
        {
            PlayerInventory.Instance?.AddLauncherStock(launcher, 1);
        }

        private void AutoWireShelfLayers()
        {
            _stockSlots.RemoveAll(slot => slot == null);

            RackStockSlot[] existingSlots = GetComponentsInChildren<RackStockSlot>(true);
            foreach (RackStockSlot slot in existingSlots)
            {
                RegisterStockSlot(slot);
            }

            foreach (Transform child in transform)
            {
                if (!LooksLikeShelfLayer(child))
                {
                    continue;
                }

                RackStockSlot stockSlot = child.GetComponent<RackStockSlot>();
                if (stockSlot == null)
                {
                    stockSlot = child.gameObject.AddComponent<RackStockSlot>();
                }

                RegisterStockSlot(stockSlot);
            }
        }

        private void RegisterStockSlot(RackStockSlot stockSlot)
        {
            if (stockSlot == null)
            {
                return;
            }

            stockSlot.Configure(this);
            if (!_stockSlots.Contains(stockSlot))
            {
                _stockSlots.Add(stockSlot);
            }
        }

        private static bool LooksLikeShelfLayer(Transform candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            string lowerName = candidate.name.ToLowerInvariant();
            return lowerName == "rack" || lowerName.StartsWith("rack ");
        }
    }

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
