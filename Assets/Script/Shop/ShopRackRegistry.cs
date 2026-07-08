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

        public bool HasAvailableStock
        {
            get
            {
                RefreshRacksIfNeeded();
                _racks.RemoveAll(rack => rack == null);
                return _racks.Exists(rack => rack.HasStock());
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            RefreshRacksIfNeeded();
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
            RefreshRacksIfNeeded();
            _racks.RemoveAll(rack => rack == null);
            var available = _racks.FindAll(rack => rack.HasStock());
            if (available.Count == 0) return null;
            return available[Random.Range(0, available.Count)];
        }

        public List<ShopRack> GetAllRacks() => _racks;

        private void RefreshRacksIfNeeded()
        {
            if (_racks.Count > 0)
            {
                return;
            }

            foreach (ShopRack rack in FindObjectsByType<ShopRack>(FindObjectsSortMode.None))
            {
                Register(rack);
            }
        }
    }
}
