// TournamentUI.cs
// Displays available tournaments and lets the player enter with 3 Beyblades.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public class TournamentUI : MonoBehaviour
    {
        [Header("Tournament List")]
        [SerializeField] private Transform _tournamentListParent;
        [SerializeField] private GameObject _tournamentRowPrefab;

        [Header("Result")]
        [SerializeField] private TextMeshProUGUI _resultText;

        private static readonly TournamentTier[] AllTiers =
        {
            TournamentTier.Local, TournamentTier.Regional,
            TournamentTier.National, TournamentTier.World
        };

        private static readonly (string name, float entry, float reward)[] TierInfo =
        {
            ("Local Tournament",    50f,   200f),
            ("Regional Tournament", 200f,  1000f),
            ("National Tournament", 1000f, 5000f),
            ("World Tournament",    5000f, 25000f),
        };

        private void OnEnable() => RefreshList();

        private void RefreshList()
        {
            if (_tournamentListParent == null) return;
            foreach (Transform c in _tournamentListParent) Destroy(c.gameObject);

            var prog = ShopProgressionSystem.Instance;

            for (int i = 0; i < AllTiers.Length; i++)
            {
                var tier = AllTiers[i];
                var info = TierInfo[i];
                bool unlocked = prog.IsTournamentUnlocked(tier);
                bool canEnter = TournamentManager.Instance.CanEnterTournament(tier);

                if (_tournamentRowPrefab == null) continue;
                var row = Instantiate(_tournamentRowPrefab, _tournamentListParent);

                var nameText   = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                var entryText  = row.transform.Find("EntryText")?.GetComponent<TextMeshProUGUI>();
                var rewardText = row.transform.Find("RewardText")?.GetComponent<TextMeshProUGUI>();
                var enterBtn   = row.transform.Find("EnterButton")?.GetComponent<Button>();
                var lockImg    = row.transform.Find("LockIcon")?.GetComponent<Image>();

                if (nameText)   nameText.text   = info.name;
                if (entryText)  entryText.text  = $"Entry: ${info.entry:F0}";
                if (rewardText) rewardText.text = $"Win: ${info.reward:F0}";
                if (lockImg)    lockImg.enabled = !unlocked;
                if (enterBtn)
                {
                    enterBtn.interactable = canEnter;
                    var capturedTier = tier;
                    enterBtn.onClick.AddListener(() => OnEnterTournament(capturedTier));
                }
            }
        }

        private void OnEnterTournament(TournamentTier tier)
        {
            var blades = PlayerInventory.Instance.AssembledBeyblades;
            if (blades.Count < 3)
            {
                if (_resultText) _resultText.text = "You need at least 3 assembled Beyblades!";
                return;
            }

            TournamentManager.Instance.OnTournamentComplete += OnTournamentResult;
            TournamentManager.Instance.EnterTournament(tier, blades[0], blades[1], blades[2]);
        }

        private void OnTournamentResult(TournamentConfig cfg, bool won, float reward)
        {
            TournamentManager.Instance.OnTournamentComplete -= OnTournamentResult;
            if (_resultText)
                _resultText.text = won
                    ? $"🏆 Won {cfg.displayName}! +${reward:F0}"
                    : $"Defeated in {cfg.displayName}. Better luck next time!";
            RefreshList();
        }
    }
}
