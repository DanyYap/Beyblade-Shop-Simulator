// WholesaleShopDatabase.cs
// ScriptableObject listing all items available for the player to restock from the supplier.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [CreateAssetMenu(fileName = "WholesaleDatabase", menuName = "BeybladeShop/Wholesale Database")]
    public class WholesaleShopDatabase : ScriptableObject
    {
        [Header("Beyblade Packs")]
        public List<BeybladePackData> availablePacks = new();

        [Header("Stadiums")]
        public List<StadiumData> availableStadiums = new();

        [Header("Launchers")]
        public List<LauncherData> availableLaunchers = new();
    }
}
