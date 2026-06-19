// BattleUI.cs
// Lets the player select 3 Beyblades, choose first to fight, and see battle progress.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class BattleUI : MonoBehaviour
    {
        [Header("Selection")]
        [SerializeField] private Transform _bladeSelectParent;
        [SerializeField] private GameObject _bladeSelectRowPrefab;
        [SerializeField] private TextMeshProUGUI _selectionHintText;

        [Header("Battle Display")]
        [SerializeField] private TextMeshProUGUI _bladeANameText;
        [SerializeField] private TextMeshProUGUI _bladeBNameText;
        [SerializeField] private TextMeshProUGUI _battleLogText;
        [SerializeField] private TextMeshProUGUI _roundScoreText;
        [SerializeField] private Button _startBattleButton;
        [SerializeField] private GameObject _battleResultPanel;
        [SerializeField] private TextMeshProUGUI _resultText;

        private List<BeybladeAssembly> _selectedBlades = new();
        private BeybladeAssembly _bladeFight1;
        private BeybladeAssembly _bladeFight2;
        private int _winsA, _winsB;

        private void OnEnable()
        {
            _selectedBlades.Clear();
            _battleResultPanel?.SetActive(false);
            _winsA = _winsB = 0;
            RefreshBladePicker();
            _startBattleButton?.onClick.RemoveAllListeners();
            _startBattleButton?.onClick.AddListener(StartBattle);
        }

        private void RefreshBladePicker()
        {
            if (_bladeSelectParent == null) return;
            foreach (Transform c in _bladeSelectParent) Destroy(c.gameObject);

            foreach (var blade in PlayerInventory.Instance.AssembledBeyblades)
            {
                if (_bladeSelectRowPrefab == null) continue;
                var row    = Instantiate(_bladeSelectRowPrefab, _bladeSelectParent);
                var toggle = row.GetComponentInChildren<Toggle>();
                var label  = row.GetComponentInChildren<TextMeshProUGUI>();
                if (label) label.text = $"{blade.customName}  HP:{blade.FinalHP} ATK:{blade.FinalAttack}";

                var captured = blade;
                toggle?.onValueChanged.AddListener(on =>
                {
                    if (on)  _selectedBlades.Add(captured);
                    else     _selectedBlades.Remove(captured);
                    UpdateSelectionHint();
                });
            }
        }

        private void UpdateSelectionHint()
        {
            int count = _selectedBlades.Count;
            if (_selectionHintText)
                _selectionHintText.text = count < 2
                    ? $"Select {2 - count} more Beyblade(s) to battle"
                    : count == 2 ? "Ready! Press Start Battle."
                    : "Select only 2 Beyblades to fight.";

            if (_startBattleButton) _startBattleButton.interactable = (count == 2);
        }

        private void StartBattle()
        {
            if (_selectedBlades.Count < 2) return;
            _bladeFight1 = _selectedBlades[0];
            _bladeFight2 = _selectedBlades[1];
            _winsA = _winsB = 0;

            if (_bladeANameText) _bladeANameText.text = _bladeFight1.customName;
            if (_bladeBNameText) _bladeBNameText.text = _bladeFight2.customName;
            UpdateScore();

            BattleSimulator.Instance.OnRoundEnd  += OnRoundEnd;
            BattleSimulator.Instance.OnMatchEnd  += OnMatchEnd;
            BattleSimulator.Instance.StartMatch(_bladeFight1, _bladeFight2);

            if (_battleLogText) _battleLogText.text = "Battle started!\n";
        }

        private void OnRoundEnd(BattleRoundResult result)
        {
            if (result.winner == _bladeFight1) _winsA++;
            else _winsB++;

            AppendLog($"Round over: {result.winner.customName} wins by {result.endReason} " +
                      $"({result.battleDuration:F1}s)");
            UpdateScore();
        }

        private void OnMatchEnd(BattleMatchResult result)
        {
            BattleSimulator.Instance.OnRoundEnd -= OnRoundEnd;
            BattleSimulator.Instance.OnMatchEnd -= OnMatchEnd;

            _battleResultPanel?.SetActive(true);
            if (_resultText)
                _resultText.text = $"🏆 {result.matchWinner.customName} wins the match!\n" +
                                   $"{_winsA} - {_winsB}";
        }

        private void UpdateScore()
        {
            if (_roundScoreText)
                _roundScoreText.text = $"{_winsA} - {_winsB}";
        }

        private void AppendLog(string msg)
        {
            if (_battleLogText) _battleLogText.text += msg + "\n";
        }
    }
}
