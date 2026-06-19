// ShopProgressionSystem.cs
// Manages shop level, unlock conditions, and available product tiers.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public class ShopProgressionSystem : MonoBehaviour
    {
        public static ShopProgressionSystem Instance { get; private set; }

        [Header("Current State")]
        [SerializeField] private ShopLevel _currentLevel = ShopLevel.Beginner;
        public ShopLevel CurrentLevel => _currentLevel;

        public event System.Action<ShopLevel> OnShopLevelUp;

        // ─── Level Requirements ───────────────────────────────────────────────────

        private static readonly Dictionary<ShopLevel, (float revenueReq, int tournamentsReq)> _requirements =
            new()
            {
                { ShopLevel.Beginner,   (0f,      0) },
                { ShopLevel.HobbyShop,  (500f,    0) },
                { ShopLevel.Specialist, (2500f,   0) },
                { ShopLevel.Tournament, (0f,      3) },   // Win 3 Local Tournaments
                { ShopLevel.Elite,      (10000f,  1) },   // $10,000 + Win 1 National Tournament
            };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            PlayerInventory.Instance.OnMoneyChanged += _ => CheckLevelUp();
        }

        // ─── Unlock Checks ────────────────────────────────────────────────────────

        /// <summary>Called whenever revenue or tournament wins change.</summary>
        public void CheckLevelUp()
        {
            var inv = PlayerInventory.Instance;
            ShopLevel next = _currentLevel + 1;
            if (next > ShopLevel.Elite) return;
            if (!_requirements.TryGetValue(next, out var req)) return;

            bool revenueOk     = req.revenueReq <= 0f    || inv.TotalRevenue   >= req.revenueReq;
            bool tournamentOk  = req.tournamentsReq <= 0  || inv.TournamentsWon >= req.tournamentsReq;

            if (revenueOk && tournamentOk)
            {
                _currentLevel = next;
                Debug.Log($"[ShopProgression] Shop levelled up to {_currentLevel}!");
                OnShopLevelUp?.Invoke(_currentLevel);
                CheckLevelUp(); // cascade in case multiple levels unlocked at once
            }
        }

        // ─── Unlock Queries ───────────────────────────────────────────────────────

        public bool IsPackTierUnlocked(PackTier tier) => tier switch
        {
            PackTier.BX => _currentLevel >= ShopLevel.Beginner,
            PackTier.RX => _currentLevel >= ShopLevel.HobbyShop,
            PackTier.CX => _currentLevel >= ShopLevel.Specialist,
            PackTier.UX => _currentLevel >= ShopLevel.Tournament,
            _ => false
        };

        public bool IsTournamentUnlocked(TournamentTier tier) => tier switch
        {
            TournamentTier.Local    => _currentLevel >= ShopLevel.HobbyShop,
            TournamentTier.Regional => _currentLevel >= ShopLevel.Tournament,
            TournamentTier.National => _currentLevel >= ShopLevel.Elite,
            TournamentTier.World    => _currentLevel >= ShopLevel.Elite &&
                                       PlayerInventory.Instance.TournamentsWon >= 1,
            _ => false
        };

        public string GetUnlockSummary()
        {
            return _currentLevel switch
            {
                ShopLevel.Beginner   => "BX Packs · Basic Stadium · Winder Launcher",
                ShopLevel.HobbyShop  => "+RX Packs · Standard Stadium · String Launcher",
                ShopLevel.Specialist => "+CX Packs · Xtreme Stadium · Grip Launcher",
                ShopLevel.Tournament => "+UX Packs · Infinite Stadium",
                ShopLevel.Elite      => "+Double Stream Stadium · World Tournament Hosting",
                _ => "Unknown"
            };
        }
    }
}
