// PlayerInventory.cs
// Central inventory for the player: money, stock, parts, assembled Beyblades.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public class PlayerInventory : MonoBehaviour
    {
        public static PlayerInventory Instance { get; private set; }

        // ─── Economy ────────────────────────────────────────────────────────────
        [Header("Economy")]
        [SerializeField] private float _money = 100f;
        public float Money => _money;
        public event Action<float> OnMoneyChanged;

        public float TotalRevenue { get; private set; }
        public int TournamentsWon { get; private set; }

        // ─── Stock ──────────────────────────────────────────────────────────────
        [Header("Stock")]
        // Key = pack/launcher/stadium data asset, Value = quantity
        public Dictionary<BeybladePackData, int> PackStock    = new();
        public Dictionary<StadiumData, int>      StadiumStock = new();
        public Dictionary<LauncherData, int>     LauncherStock= new();

        // ─── Parts (opened from packs) ──────────────────────────────────────────
        public List<BeybladePart> CollectedParts { get; private set; } = new();

        // ─── Assembled Beyblades ────────────────────────────────────────────────
        public List<BeybladeAssembly> AssembledBeyblades { get; private set; } = new();

        // ─── Events ─────────────────────────────────────────────────────────────
        public event Action OnInventoryChanged;

        // ────────────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Money ───────────────────────────────────────────────────────────────

        /// <summary>Returns true and deducts amount if player can afford it.</summary>
        public bool TrySpend(float amount)
        {
            if (_money < amount) return false;
            _money -= amount;
            OnMoneyChanged?.Invoke(_money);
            return true;
        }

        public void AddMoney(float amount)
        {
            _money += amount;
            TotalRevenue += amount;
            OnMoneyChanged?.Invoke(_money);
        }

        public void RecordTournamentWin() => TournamentsWon++;

        // ─── Pack Stock ──────────────────────────────────────────────────────────

        public void AddPackStock(BeybladePackData pack, int qty)
        {
            if (!PackStock.ContainsKey(pack)) PackStock[pack] = 0;
            PackStock[pack] += qty;
            OnInventoryChanged?.Invoke();
        }

        public bool TryRemovePackStock(BeybladePackData pack, int qty = 1)
        {
            if (!PackStock.TryGetValue(pack, out int current) || current < qty) return false;
            PackStock[pack] -= qty;
            if (PackStock[pack] <= 0) PackStock.Remove(pack);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public int GetPackStock(BeybladePackData pack) =>
            PackStock.TryGetValue(pack, out int v) ? v : 0;

        // ─── Stadium Stock ───────────────────────────────────────────────────────

        public void AddStadiumStock(StadiumData stadium, int qty)
        {
            if (!StadiumStock.ContainsKey(stadium)) StadiumStock[stadium] = 0;
            StadiumStock[stadium] += qty;
            OnInventoryChanged?.Invoke();
        }

        public bool TryRemoveStadiumStock(StadiumData stadium, int qty = 1)
        {
            if (!StadiumStock.TryGetValue(stadium, out int current) || current < qty) return false;
            StadiumStock[stadium] -= qty;
            if (StadiumStock[stadium] <= 0) StadiumStock.Remove(stadium);
            OnInventoryChanged?.Invoke();
            return true;
        }

        // ─── Launcher Stock ──────────────────────────────────────────────────────

        public void AddLauncherStock(LauncherData launcher, int qty)
        {
            if (!LauncherStock.ContainsKey(launcher)) LauncherStock[launcher] = 0;
            LauncherStock[launcher] += qty;
            OnInventoryChanged?.Invoke();
        }

        public bool TryRemoveLauncherStock(LauncherData launcher, int qty = 1)
        {
            if (!LauncherStock.TryGetValue(launcher, out int current) || current < qty) return false;
            LauncherStock[launcher] -= qty;
            if (LauncherStock[launcher] <= 0) LauncherStock.Remove(launcher);
            OnInventoryChanged?.Invoke();
            return true;
        }

        // ─── Parts ───────────────────────────────────────────────────────────────

        public void AddPart(BeybladePart part)
        {
            CollectedParts.Add(part);
            OnInventoryChanged?.Invoke();
        }

        public bool RemovePart(BeybladePart part)
        {
            bool removed = CollectedParts.Remove(part);
            if (removed) OnInventoryChanged?.Invoke();
            return removed;
        }

        // ─── Assembled Beyblades ─────────────────────────────────────────────────

        public void AddAssembledBeyblade(BeybladeAssembly blade)
        {
            AssembledBeyblades.Add(blade);
            OnInventoryChanged?.Invoke();
        }

        public bool RemoveAssembledBeyblade(BeybladeAssembly blade)
        {
            bool removed = AssembledBeyblades.Remove(blade);
            if (removed) OnInventoryChanged?.Invoke();
            return removed;
        }
    }
}
