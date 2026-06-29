// CashierScanner.cs
// Attach to your Cashier Counter GameObject.
// Drag the CashierMonitorUI reference in the Inspector.

using System.Collections;
using UnityEngine;

namespace BeybladeShop
{
    public class CashierScanner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CashierMonitorUI _monitor;

        [Header("Timing")]
        [SerializeField] private float _scanDelaySeconds = 0.6f; // pause between each beep

        // Call this when a customer reaches the counter
        public void StartCheckout(CustomerCart cart)
        {
            StartCoroutine(ScanItems(cart));
        }

        private IEnumerator ScanItems(CustomerCart cart)
        {
            _monitor.ClearReceipt();   // wipe the screen clean

            foreach (var item in cart.items)
            {
                _monitor.AddReceiptRow(item.itemName, item.unitPrice, item.quantity);
                yield return new WaitForSeconds(_scanDelaySeconds);
            }

            _monitor.ShowGrandTotal(cart.GrandTotal());
        }
    }
}
