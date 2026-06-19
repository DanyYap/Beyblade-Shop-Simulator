// BeybladePackData.cs
// ScriptableObject defining a Beyblade pack sold in the shop

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [System.Serializable]
    public class PartDropEntry
    {
        public BeybladePart part;
        [Range(0f, 1f)] public float appearPercentage;
    }

    [CreateAssetMenu(fileName = "NewBeybladePack", menuName = "BeybladeShop/Beyblade Pack")]
    public class BeybladePackData : ScriptableObject
    {
        [Header("Identity")]
        public string productName;
        public string productID;
        public PackTier tier;
        public SpinDirection spinDirection = SpinDirection.Right;
        public ItemCategory category = ItemCategory.Beyblade;

        [Header("Economy")]
        public float marketBuyValue;    // What player pays to restock
        public float marketSellMin;     // Min sell price to NPC customer
        public float marketSellMax;     // Max sell price to NPC customer
        public int npcBuyAmountMin;
        public int npcBuyAmountMax;

        [Header("Parts Pool")]
        public List<PartDropEntry> possibleParts = new();

        [Header("Visuals")]
        public Sprite packSprite;

        // Returns a random sell price within the configured range
        public float GetRandomSellPrice()
        {
            return Random.Range(marketSellMin, marketSellMax);
        }

        // Returns a random NPC purchase quantity
        public int GetRandomNPCBuyAmount()
        {
            return Random.Range(npcBuyAmountMin, npcBuyAmountMax + 1);
        }
    }
}
