// WorkbenchUI.cs
// UI for the assembly workbench: shows parts list, slot buttons, and stat preview.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class WorkbenchUI : MonoBehaviour
    {
        [Header("Slot Display")]
        [SerializeField] private TextMeshProUGUI _mainBodySlotText;
        [SerializeField] private TextMeshProUGUI _ratchetSlotText;
        [SerializeField] private TextMeshProUGUI _bitSlotText;
        [SerializeField] private Button _clearMainBodyBtn;
        [SerializeField] private Button _clearRatchetBtn;
        [SerializeField] private Button _clearBitBtn;

        [Header("Stats Preview")]
        [SerializeField] private TextMeshProUGUI _statsPreviewText;
        [SerializeField] private TextMeshProUGUI _synergyText;

        [Header("Assembly Finish")]
        [SerializeField] private TMP_InputField _nameInputField;
        [SerializeField] private Button _finishButton;
        [SerializeField] private TextMeshProUGUI _feedbackText;

        [Header("Parts List")]
        [SerializeField] private Transform _partsListParent;
        [SerializeField] private GameObject _partButtonPrefab;

        private void OnEnable()
        {
            AssemblyWorkbench.Instance.OnAssemblyUpdated += OnAssemblyUpdated;
            PlayerInventory.Instance.OnInventoryChanged   += RefreshPartsList;
            RefreshPartsList();
            OnAssemblyUpdated(AssemblyWorkbench.Instance.WorkInProgress);

            _clearMainBodyBtn?.onClick.AddListener(() => AssemblyWorkbench.Instance.UnslotPart(PartCategory.MainBody));
            _clearRatchetBtn?.onClick.AddListener(()  => AssemblyWorkbench.Instance.UnslotPart(PartCategory.Ratchet));
            _clearBitBtn?.onClick.AddListener(()      => AssemblyWorkbench.Instance.UnslotPart(PartCategory.Bit));
            _finishButton?.onClick.AddListener(OnFinish);
        }

        private void OnDisable()
        {
            if (AssemblyWorkbench.Instance)
                AssemblyWorkbench.Instance.OnAssemblyUpdated -= OnAssemblyUpdated;
            if (PlayerInventory.Instance)
                PlayerInventory.Instance.OnInventoryChanged -= RefreshPartsList;
        }

        private void OnAssemblyUpdated(BeybladeAssembly wip)
        {
            if (_mainBodySlotText) _mainBodySlotText.text = wip.mainBody != null ? wip.mainBody.partName : "— Empty —";
            if (_ratchetSlotText)  _ratchetSlotText.text  = wip.ratchet  != null ? wip.ratchet.partName  : "— Empty —";
            if (_bitSlotText)      _bitSlotText.text       = wip.bit      != null ? wip.bit.partName      : "— Empty —";

            if (_statsPreviewText)
            {
                if (wip.IsComplete)
                    _statsPreviewText.text = $"HP: {wip.FinalHP}  ATK: {wip.FinalAttack}  DEF: {wip.FinalDefence}  SPD: {wip.FinalSpeed}";
                else
                    _statsPreviewText.text = "Slot all 3 parts to see stats";
            }

            if (_synergyText)
                _synergyText.text = wip.IsComplete && wip.ActiveSynergy != SynergyType.None
                    ? $"✦ Synergy: {wip.ActiveSynergy}" : "";

            if (_finishButton) _finishButton.interactable = wip.IsComplete;
        }

        private void RefreshPartsList()
        {
            if (_partsListParent == null) return;
            foreach (Transform c in _partsListParent) Destroy(c.gameObject);

            foreach (var part in PlayerInventory.Instance.CollectedParts)
            {
                if (_partButtonPrefab == null) continue;
                var btn = Instantiate(_partButtonPrefab, _partsListParent);
                var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (label) label.text = $"[{part.category}] {part.partName}";

                var captured = part;
                btn.GetComponent<Button>()?.onClick.AddListener(() =>
                {
                    AssemblyWorkbench.Instance.SlotPart(captured);
                });
            }
        }

        private void OnFinish()
        {
            string name = (_nameInputField != null && !string.IsNullOrWhiteSpace(_nameInputField.text))
                ? _nameInputField.text
                : "My Beyblade";

            bool ok = AssemblyWorkbench.Instance.FinishAssembly(name);
            if (_feedbackText)
                _feedbackText.text = ok ? $"'{name}' assembled!" : "Assembly incomplete.";
        }
    }
}
