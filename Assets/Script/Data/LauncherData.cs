// LauncherData.cs
using UnityEngine;

namespace BeybladeShop
{
    [CreateAssetMenu(fileName = "NewLauncher", menuName = "BeybladeShop/Launcher")]
    public class LauncherData : ScriptableObject
    {
        [Header("Identity")]
        public string productName;
        public string productID;
        public ItemCategory category = ItemCategory.Launcher;
        public SpinDirection spinDirection = SpinDirection.Right;

        [Header("Economy")]
        public float marketBuyPrice;
        public float marketSellMin;
        public float marketSellMax;
        public int npcBuyAmountMin = 1;
        public int npcBuyAmountMax = 3;

        [Header("Launcher Properties")]
        public float launchSpeed;          // Multiplier applied at launch

        [Header("Visuals")]
        public Sprite launcherSprite;
        public GameObject launcherPrefab;

        public float GetRandomSellPrice() => Random.Range(marketSellMin, marketSellMax);
    }
}
