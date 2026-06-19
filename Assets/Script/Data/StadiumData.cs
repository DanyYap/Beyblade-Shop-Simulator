// StadiumData.cs
using UnityEngine;

namespace BeybladeShop
{
    [CreateAssetMenu(fileName = "NewStadium", menuName = "BeybladeShop/Stadium")]
    public class StadiumData : ScriptableObject
    {
        [Header("Identity")]
        public string productName;
        public string productID;
        public ItemCategory category = ItemCategory.Stadium;

        [Header("Economy")]
        public float marketBuyPrice;
        public float marketSellMin;
        public float marketSellMax;
        public int npcBuyAmountMin = 1;
        public int npcBuyAmountMax = 3;

        [Header("Stadium Properties")]
        public float npcAveragePlaytime;   // Seconds NPCs use the stadium
        public float stadiumIncomePerSecond;

        [Header("Visuals")]
        public Sprite stadiumSprite;
        public GameObject stadiumPrefab;

        public float GetRandomSellPrice() => Random.Range(marketSellMin, marketSellMax);
    }
}
