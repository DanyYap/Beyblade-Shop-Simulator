// PackOpeningSystem.cs
// Handles the logic of opening a Beyblade pack: weighted random part selection.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public class PackOpeningSystem : MonoBehaviour
    {
        public static PackOpeningSystem Instance { get; private set; }

        public event System.Action<BeybladePackData, List<BeybladePart>> OnPackOpened;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>
        /// Opens one pack from the player's inventory.
        /// Deducts the pack from stock, selects parts by weighted probability,
        /// adds parts to inventory and fires the OnPackOpened event.
        /// Each pack yields exactly 3 parts (1 Main Body, 1 Ratchet, 1 Bit).
        /// </summary>
        public bool OpenPack(BeybladePackData pack)
        {
            var inventory = PlayerInventory.Instance;
            if (!inventory.TryRemovePackStock(pack)) return false;

            var droppedParts = new List<BeybladePart>();

            // We want exactly one of each category
            var mainBodyCandidates = FilterByCategory(pack, PartCategory.MainBody);
            var ratchetCandidates  = FilterByCategory(pack, PartCategory.Ratchet);
            var bitCandidates      = FilterByCategory(pack, PartCategory.Bit);

            BeybladePart mainBody = WeightedRandom(mainBodyCandidates, pack);
            BeybladePart ratchet  = WeightedRandom(ratchetCandidates, pack);
            BeybladePart bit      = WeightedRandom(bitCandidates, pack);

            if (mainBody != null) { droppedParts.Add(mainBody); inventory.AddPart(mainBody); }
            if (ratchet  != null) { droppedParts.Add(ratchet);  inventory.AddPart(ratchet); }
            if (bit      != null) { droppedParts.Add(bit);      inventory.AddPart(bit); }

            OnPackOpened?.Invoke(pack, droppedParts);
            Debug.Log($"[PackOpening] Opened {pack.productName}: {string.Join(", ", droppedParts.ConvertAll(p => p.partName))}");
            return true;
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private List<PartDropEntry> FilterByCategory(BeybladePackData pack, PartCategory cat)
        {
            var result = new List<PartDropEntry>();
            foreach (var entry in pack.possibleParts)
                if (entry.part != null && entry.part.category == cat)
                    result.Add(entry);
            return result;
        }

        private BeybladePart WeightedRandom(List<PartDropEntry> candidates, BeybladePackData pack)
        {
            if (candidates.Count == 0) return null;

            float totalWeight = 0f;
            foreach (var c in candidates) totalWeight += c.appearPercentage;
            if (totalWeight <= 0f) return candidates[Random.Range(0, candidates.Count)].part;

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;
            foreach (var c in candidates)
            {
                cumulative += c.appearPercentage;
                if (roll <= cumulative) return c.part;
            }
            return candidates[candidates.Count - 1].part;
        }
    }
}
