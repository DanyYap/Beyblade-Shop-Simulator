// ShopRackRegistry.cs
// Place ONE of these in the scene. All ShopRacks register themselves here automatically.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public class ShopRackRegistry : MonoBehaviour
    {
        public static ShopRackRegistry Instance { get; private set; }

        private List<ShopRack> _racks = new();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Register(ShopRack rack)
        {
            if (!_racks.Contains(rack))
                _racks.Add(rack);
        }

        public void Unregister(ShopRack rack)
        {
            _racks.Remove(rack);
        }

        /// <summary>Returns a random rack that currently has at least one item on it.</summary>
        public ShopRack GetRandomAvailableRack()
        {
            var available = _racks.FindAll(r => r.HasStock());
            if (available.Count == 0) return null;
            return available[Random.Range(0, available.Count)];
        }

        public List<ShopRack> GetAllRacks() => _racks;
    }
}
