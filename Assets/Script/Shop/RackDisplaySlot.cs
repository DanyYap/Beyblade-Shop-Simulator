// RackDisplaySlot.cs
// One per grid cell on a rack. Tracks whether it's occupied and holds the spawned pack model.

using UnityEngine;

namespace BeybladeShop
{
    public class RackDisplaySlot : MonoBehaviour
    {
        public bool IsOccupied { get; private set; }
        public bool IsReserved { get; private set; }
        public GameObject DisplayedModel { get; private set; }
        public bool IsAvailable => !IsOccupied && !IsReserved;

        public void Reserve()
        {
            IsReserved = true;
        }

        public void SetOccupied(GameObject model)
        {
            DisplayedModel = model;
            IsOccupied = true;
            IsReserved = false;
        }

        public void Clear()
        {
            if (DisplayedModel != null) Destroy(DisplayedModel);
            DisplayedModel = null;
            IsOccupied = false;
            IsReserved = false;
        }
    }
}
