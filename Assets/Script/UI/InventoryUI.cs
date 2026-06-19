// InventoryUI.cs
// Shows the player's current pack stock, parts collection, and assembled Beyblades.
// Provides "Open Pack" button for each pack in stock.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class InventoryUI : MonoBehaviour
    {
        [Header("Tab Panels")]
        [SerializeField] private GameObject _packsPanel;
        [SerializeField] private GameObject _partsPanel;
        [SerializeField] private GameObject _assembledPanel;

        [Header("Pack Tab")]
        [SerializeField] private Transform _packListParent;
        [SerializeField] private GameObject _packRowPrefab;

        [Header("Parts Tab")]
        [SerializeField] private Transform _partsListParent;
        [SerializeField] private GameObject _partRowPrefab;

        [Header("Assembled Beyblades Tab")]
        [SerializeField] private Transform _assembledListParent;
        [SerializeField] private GameObject _assembledRowPrefab;

        [Header("Pack Opening Feedback")]
        [SerializeField] private TextMeshProUGUI _openPackFeedback;

        private void OnEnable()
        {
            PlayerInventory.Instance.OnInventoryChanged += Refresh;
            PackOpeningSystem.Instance.OnPackOpened     += OnPackOpened;
            Refresh();
        }

        private void OnDisable()
        {
            if (PlayerInventory.Instance)
                PlayerInventory.Instance.OnInventoryChanged -= Refresh;
            if (PackOpeningSystem.Instance)
                PackOpeningSystem.Instance.OnPackOpened -= OnPackOpened;
        }

        public void ShowPacks()     { _packsPanel.SetActive(true);    _partsPanel.SetActive(false); _assembledPanel.SetActive(false); }
        public void ShowParts()     { _packsPanel.SetActive(false);   _partsPanel.SetActive(true);  _assembledPanel.SetActive(false); }
        public void ShowAssembled() { _packsPanel.SetActive(false);   _partsPanel.SetActive(false); _assembledPanel.SetActive(true); }

        private void Refresh()
        {
            RefreshPacks();
            RefreshParts();
            RefreshAssembled();
        }

        private void RefreshPacks()
        {
            if (_packListParent == null) return;
            foreach (Transform c in _packListParent) Destroy(c.gameObject);

            foreach (var kv in PlayerInventory.Instance.PackStock)
            {
                if (_packRowPrefab == null) continue;
                var row = Instantiate(_packRowPrefab, _packListParent);

                var nameText  = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                var qtyText   = row.transform.Find("QtyText")?.GetComponent<TextMeshProUGUI>();
                var openBtn   = row.transform.Find("OpenButton")?.GetComponent<Button>();
                var iconImg   = row.transform.Find("Icon")?.GetComponent<Image>();

                if (nameText) nameText.text = kv.Key.productName;
                if (qtyText)  qtyText.text  = $"x{kv.Value}";
                if (iconImg && kv.Key.packSprite) iconImg.sprite = kv.Key.packSprite;

                var pack = kv.Key; // capture for lambda
                openBtn?.onClick.AddListener(() =>
                {
                    PackOpeningSystem.Instance.OpenPack(pack);
                });
            }
        }

        private void RefreshParts()
        {
            if (_partsListParent == null) return;
            foreach (Transform c in _partsListParent) Destroy(c.gameObject);

            foreach (var part in PlayerInventory.Instance.CollectedParts)
            {
                if (_partRowPrefab == null) continue;
                var row = Instantiate(_partRowPrefab, _partsListParent);

                var nameText = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                var catText  = row.transform.Find("CategoryText")?.GetComponent<TextMeshProUGUI>();
                var statsText= row.transform.Find("StatsText")?.GetComponent<TextMeshProUGUI>();
                var iconImg  = row.transform.Find("Icon")?.GetComponent<Image>();

                if (nameText) nameText.text = part.partName;
                if (catText)  catText.text  = part.category.ToString();
                if (iconImg && part.partIcon) iconImg.sprite = part.partIcon;

                if (statsText)
                {
                    statsText.text = part.category switch
                    {
                        PartCategory.MainBody => $"HP:{part.hpAmount} ATK:{part.attackValue} DEF:{part.defenceValue}",
                        PartCategory.Ratchet  => $"HP:{part.hpAmount} DEF+:{part.ratchetDefenceBonus} SPD+:{part.ratchetSpeedBonus}",
                        PartCategory.Bit      => $"HP:{part.hpAmount} SPD:{part.moveSpeedValue}",
                        _ => ""
                    };
                }
            }
        }

        private void RefreshAssembled()
        {
            if (_assembledListParent == null) return;
            foreach (Transform c in _assembledListParent) Destroy(c.gameObject);

            foreach (var blade in PlayerInventory.Instance.AssembledBeyblades)
            {
                if (_assembledRowPrefab == null) continue;
                var row = Instantiate(_assembledRowPrefab, _assembledListParent);

                var nameText  = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                var statsText = row.transform.Find("StatsText")?.GetComponent<TextMeshProUGUI>();
                var synergyText = row.transform.Find("SynergyText")?.GetComponent<TextMeshProUGUI>();

                if (nameText)    nameText.text    = blade.customName;
                if (statsText)   statsText.text   = $"HP:{blade.FinalHP} ATK:{blade.FinalAttack} DEF:{blade.FinalDefence} SPD:{blade.FinalSpeed}";
                if (synergyText) synergyText.text = blade.ActiveSynergy != SynergyType.None
                                                   ? $"✦ {blade.ActiveSynergy}" : "";
            }
        }

        private void OnPackOpened(BeybladePackData pack, System.Collections.Generic.List<BeybladePart> parts)
        {
            if (_openPackFeedback == null) return;
            var names = parts.ConvertAll(p => p.partName);
            _openPackFeedback.text = $"Got: {string.Join(", ", names)}";
        }
    }
}
