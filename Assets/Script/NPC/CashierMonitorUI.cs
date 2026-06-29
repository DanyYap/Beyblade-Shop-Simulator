// CashierMonitorUI.cs
// Attach to the Canvas on your monitor.
// Assign _rowPrefab and _rowContainer in the Inspector.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class CashierMonitorUI : MonoBehaviour
    {
        [Header("Table")]
        [SerializeField] private Transform _rowContainer;   // Vertical Layout Group here
        [SerializeField] private GameObject _rowPrefab;      // One row prefab (see below)

        [Header("Footer")]
        [SerializeField] private TextMeshProUGUI _totalText;     // "Total: $7.20"

        // ?? Public API ????????????????????????????????????????????????????????

        public void ClearReceipt()
        {
            foreach (Transform child in _rowContainer)
                Destroy(child.gameObject);

            if (_totalText) _totalText.text = "Total: $0.00";
        }

        public void AddReceiptRow(string itemName, float unitPrice, int qty)
        {
            if (_rowPrefab == null || _rowContainer == null) return;

            var row = Instantiate(_rowPrefab, _rowContainer);

            // These child names must match your prefab exactly
            SetText(row, "NameText", itemName);
            SetText(row, "PriceText", $"${unitPrice:F2}");
            SetText(row, "AmountText", qty.ToString());
            SetText(row, "TotalText", $"${unitPrice * qty:F2}");
        }

        public void ShowGrandTotal(float total)
        {
            if (_totalText) _totalText.text = $"Total: ${total:F2}";
        }

        // ?? Helper ????????????????????????????????????????????????????????????

        private void SetText(GameObject row, string childName, string value)
        {
            var child = row.transform.Find(childName);
            if (child == null) return;

            var tmp = child.GetComponent<TextMeshProUGUI>();
            if (tmp) tmp.text = value;
        }
    }
}
