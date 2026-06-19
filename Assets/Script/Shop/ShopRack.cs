// ShopRack.cs
// Represents a physical rack in the store that holds and displays stock.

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
        [SerializeField] private int _layerCount  = 3;

        [Header("Slots (assigned in Inspector)")]
        [SerializeField] private List<RackSlot> _slots = new();

        // Rack capacities per GDD
        public int MaxSlots => _rackSize switch
        {
            RackSize.Small  => 3,
            RackSize.Normal => 6,
            RackSize.Big    => 9,
            RackSize.Huge   => 12,
            _ => 3
        };

        public int BeybladeCapacity => 14;
        public int LauncherCapacity => 8;
        public int StadiumCapacity  => 4;

        public float BuyCost => _rackSize switch
        {
            RackSize.Small  => 20f,
            RackSize.Normal => 40f,
            RackSize.Big    => 60f,
            RackSize.Huge   => 80f,
            _ => 20f
        };

        public int OccupiedSlots => _slots.FindAll(s => s.IsOccupied).Count;
        public bool HasFreeSlot  => OccupiedSlots < _slots.Count;

        public bool PlaceItem(GameObject itemPrefab)
        {
            foreach (var slot in _slots)
            {
                if (!slot.IsOccupied)
                {
                    slot.displayedItem = Instantiate(itemPrefab, slot.slotTransform.position,
                                                     slot.slotTransform.rotation, slot.slotTransform);
                    return true;
                }
            }
            return false;
        }

        public bool RemoveItem(int slotIndex)
        {
            if (slotIndex >= _slots.Count) return false;
            if (!_slots[slotIndex].IsOccupied) return false;

            Destroy(_slots[slotIndex].displayedItem);
            _slots[slotIndex].displayedItem = null;
            return true;
        }
    }
}
