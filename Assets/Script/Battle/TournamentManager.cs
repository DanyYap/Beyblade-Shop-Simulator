// TournamentManager.cs
// Manages tournament entry, NPC opponent generation, bracket logic, and rewards.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [Serializable]
    public class TournamentConfig
    {
        public TournamentTier tier;
        public string displayName;
        public float entryFee;
        public float rewardMoney;
        public string rewardPartTag; // e.g. "Rare", "Epic", "Legendary", "ExclusiveChampionship"
        public int opponentCount;    // 3 opponents for Local, 7 for World etc.
    }

    public class TournamentManager : MonoBehaviour
    {
        public static TournamentManager Instance { get; private set; }

        [Header("Tournament Configs")]
        [SerializeField] private List<TournamentConfig> _configs = new()
        {
            new() { tier = TournamentTier.Local,    displayName = "Local Tournament",    entryFee = 50f,    rewardMoney = 200f,    rewardPartTag = "Rare",                 opponentCount = 3  },
            new() { tier = TournamentTier.Regional, displayName = "Regional Tournament", entryFee = 200f,   rewardMoney = 1000f,   rewardPartTag = "Epic",                 opponentCount = 7  },
            new() { tier = TournamentTier.National, displayName = "National Tournament", entryFee = 1000f,  rewardMoney = 5000f,   rewardPartTag = "Legendary",            opponentCount = 7  },
            new() { tier = TournamentTier.World,    displayName = "World Tournament",    entryFee = 5000f,  rewardMoney = 25000f,  rewardPartTag = "ExclusiveChampionship",opponentCount = 15 },
        };

        [Header("NPC Beyblade Data")]
        [SerializeField] private List<BeybladePart> _allParts;  // Pool to build NPC Beyblades from

        public event Action<TournamentConfig, bool, float> OnTournamentComplete; // config, won, reward

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ─── Entry ────────────────────────────────────────────────────────────────

        public bool CanEnterTournament(TournamentTier tier)
        {
            var prog = ShopProgressionSystem.Instance;
            if (!prog.IsTournamentUnlocked(tier)) return false;

            var cfg = GetConfig(tier);
            return cfg != null && PlayerInventory.Instance.Money >= cfg.entryFee
                               && PlayerInventory.Instance.AssembledBeyblades.Count >= 3;
        }

        public void EnterTournament(TournamentTier tier, BeybladeAssembly playerBlade1,
                                    BeybladeAssembly playerBlade2, BeybladeAssembly playerBlade3)
        {
            var cfg = GetConfig(tier);
            if (cfg == null) return;
            if (!PlayerInventory.Instance.TrySpend(cfg.entryFee))
            {
                Debug.LogWarning("[Tournament] Cannot afford entry fee.");
                return;
            }

            StartCoroutine(RunTournament(cfg, new[] { playerBlade1, playerBlade2, playerBlade3 }));
        }

        // ─── Tournament Bracket ───────────────────────────────────────────────────

        private IEnumerator RunTournament(TournamentConfig cfg,
                                          BeybladeAssembly[] playerBlades)
        {
            Debug.Log($"[Tournament] Entering {cfg.displayName} (Entry: ${cfg.entryFee})");

            int wins = 0;
            int playerBladeIndex = 0;

            for (int opponentNum = 0; opponentNum < cfg.opponentCount; opponentNum++)
            {
                if (playerBladeIndex >= playerBlades.Length)
                {
                    Debug.Log("[Tournament] Player ran out of Beyblades. Eliminated.");
                    yield return new WaitForSeconds(0.5f);
                    OnTournamentComplete?.Invoke(cfg, false, 0f);
                    yield break;
                }

                BeybladeAssembly npcBlade = GenerateNPCBlade(cfg.tier, opponentNum);
                BeybladeAssembly playerBlade = playerBlades[playerBladeIndex];

                Debug.Log($"[Tournament] Round {opponentNum + 1}: {playerBlade.customName} vs {npcBlade.customName}");

                BattleMatchResult matchResult = null;
                BattleSimulator.Instance.OnMatchEnd += r => matchResult = r;
                BattleSimulator.Instance.StartMatch(playerBlade, npcBlade);

                // Wait for match to complete
                yield return new WaitUntil(() => matchResult != null);
                BattleSimulator.Instance.OnMatchEnd -= r => matchResult = r;

                if (matchResult.matchWinner == playerBlade)
                {
                    wins++;
                    Debug.Log($"[Tournament] Player wins round {opponentNum + 1}!");
                }
                else
                {
                    playerBladeIndex++; // Lost this Beyblade for the tournament
                    Debug.Log($"[Tournament] Player loses round {opponentNum + 1}. Next blade...");

                    if (opponentNum < cfg.opponentCount - 1)
                    {
                        Debug.Log("[Tournament] Player eliminated.");
                        OnTournamentComplete?.Invoke(cfg, false, 0f);
                        yield break;
                    }
                }
            }

            // Won the tournament!
            PlayerInventory.Instance.AddMoney(cfg.rewardMoney);
            PlayerInventory.Instance.RecordTournamentWin();
            ShopProgressionSystem.Instance.CheckLevelUp();

            Debug.Log($"[Tournament] {cfg.displayName} WON! Reward: ${cfg.rewardMoney} + {cfg.rewardPartTag} Part");
            OnTournamentComplete?.Invoke(cfg, true, cfg.rewardMoney);
        }

        // ─── NPC Beyblade Generation ──────────────────────────────────────────────

        private BeybladeAssembly GenerateNPCBlade(TournamentTier tier, int opponentIndex)
        {
            // Scale NPC stat multiplier with tier
            float statScale = tier switch
            {
                TournamentTier.Local    => 0.6f + opponentIndex * 0.1f,
                TournamentTier.Regional => 0.8f + opponentIndex * 0.05f,
                TournamentTier.National => 1.0f + opponentIndex * 0.05f,
                TournamentTier.World    => 1.2f + opponentIndex * 0.03f,
                _ => 1f
            };

            // Build a pseudo-assembly with scaled stats using available parts
            var blade = new BeybladeAssembly
            {
                customName = $"NPC-{tier}-{opponentIndex + 1}",
                mainBody   = GetRandomPartOfCategory(PartCategory.MainBody),
                ratchet    = GetRandomPartOfCategory(PartCategory.Ratchet),
                bit        = GetRandomPartOfCategory(PartCategory.Bit)
            };
            return blade;
        }

        private BeybladePart GetRandomPartOfCategory(PartCategory cat)
        {
            if (_allParts == null || _allParts.Count == 0) return null;
            var filtered = _allParts.FindAll(p => p.category == cat);
            return filtered.Count > 0 ? filtered[UnityEngine.Random.Range(0, filtered.Count)] : null;
        }

        private TournamentConfig GetConfig(TournamentTier tier) =>
            _configs.Find(c => c.tier == tier);
    }
}
