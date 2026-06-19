// RestockShopUI.cs
// Displays available wholesale items for the player to purchase and restock their shop.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class RestockShopUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _itemListParent;
        [SerializeField] private GameObject _restockItemRowPrefab; // Has: icon, name, price, qty selector, buy btn
        [SerializeField] private TextMeshProUGUI _feedbackText;

        private void OnEnable() => RefreshList();

        private void RefreshList()
        {
            foreach (Transform child in _itemListParent) Destroy(child.gameObject);

            var db = RestockManager.Instance.GetDatabase();
            if (db == null) return;

            var prog = ShopProgressionSystem.Instance;

            // Packs
            foreach (var pack in db.availablePacks)
            {
                if (!prog.IsPackTierUnlocked(pack.tier)) continue;
                SpawnRow(pack.productName, pack.marketBuyValue, pack.packSprite,
                         qty => RestockManager.Instance.BuyPacks(pack, qty));
            }

            // Stadiums
            foreach (var stadium in db.availableStadiums)
            {
                SpawnRow(stadium.productName, stadium.marketBuyPrice, stadium.stadiumSprite,
                         qty => RestockManager.Instance.BuyStadium(stadium, qty));
            }

            // Launchers
            foreach (var launcher in db.availableLaunchers)
            {
                SpawnRow(launcher.productName, launcher.marketBuyPrice, launcher.launcherSprite,
                         qty => RestockManager.Instance.BuyLauncher(launcher, qty));
            }
        }

        private void SpawnRow(string itemName, float unitPrice, Sprite icon,
                              System.Func<int, bool> buyAction)
        {
            if (_restockItemRowPrefab == null) return;
            var row = Instantiate(_restockItemRowPrefab, _itemListParent);

            // Assumes prefab has these children (adjust names to match your UI prefab)
            var nameText  = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var priceText = row.transform.Find("PriceText")?.GetComponent<TextMeshProUGUI>();
            var iconImg   = row.transform.Find("Icon")?.GetComponent<Image>();
            var buyBtn    = row.transform.Find("BuyButton")?.GetComponent<Button>();
            var qtyField  = row.transform.Find("QtyInput")?.GetComponent<TMP_InputField>();

            if (nameText)  nameText.text  = itemName;
            if (priceText) priceText.text = $"${unitPrice:F2}/ea";
            if (iconImg && icon) iconImg.sprite = icon;

            buyBtn?.onClick.AddListener(() =>
            {
                int qty = 1;
                if (qtyField != null) int.TryParse(qtyField.text, out qty);
                qty = Mathf.Max(1, qty);
                bool success = buyAction(qty);
                if (_feedbackText)
                    _feedbackText.text = success
                        ? $"Bought {qty}x {itemName}!"
                        : "Not enough money!";
                RefreshList();
            });
        }
    }
}
