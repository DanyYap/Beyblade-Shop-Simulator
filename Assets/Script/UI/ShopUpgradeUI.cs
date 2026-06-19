// ShopUpgradeUI.cs
// UI panel for purchasing racks, counters, and cashiers.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class ShopUpgradeUI : MonoBehaviour
    {
        [Header("Feedback")]
        [SerializeField] private TextMeshProUGUI _feedbackText;

        [Header("Rack Buttons")]
        [SerializeField] private Button _buySmallRackBtn;
        [SerializeField] private Button _buyNormalRackBtn;
        [SerializeField] private Button _buyBigRackBtn;
        [SerializeField] private Button _buyHugeRackBtn;

        [Header("Counter / Cashier")]
        [SerializeField] private Button _buyCounterBtn;
        [SerializeField] private Button _hireCashierBtn;

        private void OnEnable()
        {
            _buySmallRackBtn?.onClick.AddListener(()  => TryBuyRack(RackSize.Small,  "$20"));
            _buyNormalRackBtn?.onClick.AddListener(() => TryBuyRack(RackSize.Normal, "$40"));
            _buyBigRackBtn?.onClick.AddListener(()   => TryBuyRack(RackSize.Big,    "$60"));
            _buyHugeRackBtn?.onClick.AddListener(()  => TryBuyRack(RackSize.Huge,   "$80"));
            _buyCounterBtn?.onClick.AddListener(()   => TryBuyCounter());
            _hireCashierBtn?.onClick.AddListener(()  => TryHireCashier());
        }

        private void TryBuyRack(RackSize size, string price)
        {
            bool ok = ShopUpgradeManager.Instance.BuyRack(size);
            SetFeedback(ok, ok ? $"{size} Rack purchased for {price}!" : "Not enough money.");
        }

        private void TryBuyCounter()
        {
            bool ok = ShopUpgradeManager.Instance.BuyCounter();
            SetFeedback(ok, ok ? "Counter placed for $50!" : "Cannot place counter.");
        }

        private void TryHireCashier()
        {
            bool ok = ShopUpgradeManager.Instance.HireCashier();
            SetFeedback(ok, ok ? "Cashier hired for $20/day!" : "Need a counter first or already hired.");
        }

        private void SetFeedback(bool success, string msg)
        {
            if (_feedbackText)
            {
                _feedbackText.text  = msg;
                _feedbackText.color = success ? Color.green : Color.red;
            }
        }
    }
}
