// HUDController.cs
// Drives the main HUD: money display, shop level, and tab navigation.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class HUDController : MonoBehaviour
    {
        [Header("Money & Stats")]
        [SerializeField] private TextMeshProUGUI _moneyText;
        [SerializeField] private TextMeshProUGUI _shopLevelText;
        [SerializeField] private TextMeshProUGUI _revenueText;

        [Header("Navigation Buttons")]
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _inventoryButton;
        [SerializeField] private Button _workbenchButton;
        [SerializeField] private Button _battleButton;
        [SerializeField] private Button _tournamentButton;

        [Header("Panels")]
        [SerializeField] private GameObject _shopPanel;
        [SerializeField] private GameObject _inventoryPanel;
        [SerializeField] private GameObject _workbenchPanel;
        [SerializeField] private GameObject _battlePanel;
        [SerializeField] private GameObject _tournamentPanel;

        private void Start()
        {
            PlayerInventory.Instance.OnMoneyChanged += UpdateMoneyDisplay;
            ShopProgressionSystem.Instance.OnShopLevelUp += UpdateShopLevel;

            UpdateMoneyDisplay(PlayerInventory.Instance.Money);
            UpdateShopLevel(ShopProgressionSystem.Instance.CurrentLevel);

            // Wire navigation
            _shopButton?.onClick.AddListener(()       => ShowPanel(_shopPanel));
            _inventoryButton?.onClick.AddListener(()  => ShowPanel(_inventoryPanel));
            _workbenchButton?.onClick.AddListener(()  => ShowPanel(_workbenchPanel));
            _battleButton?.onClick.AddListener(()     => ShowPanel(_battlePanel));
            _tournamentButton?.onClick.AddListener(() => ShowPanel(_tournamentPanel));

            // Start on the shop panel
            ShowPanel(_shopPanel);
        }

        private void UpdateMoneyDisplay(float money)
        {
            if (_moneyText) _moneyText.text = $"${money:F2}";
            if (_revenueText) _revenueText.text = $"Revenue: ${PlayerInventory.Instance.TotalRevenue:F0}";
        }

        private void UpdateShopLevel(ShopLevel level)
        {
            if (_shopLevelText) _shopLevelText.text = $"Lv.{(int)level} {level}";
        }

        private void ShowPanel(GameObject target)
        {
            _shopPanel?.SetActive(false);
            _inventoryPanel?.SetActive(false);
            _workbenchPanel?.SetActive(false);
            _battlePanel?.SetActive(false);
            _tournamentPanel?.SetActive(false);

            target?.SetActive(true);
        }
    }
}
