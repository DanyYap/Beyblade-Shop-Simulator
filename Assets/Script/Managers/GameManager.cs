// GameManager.cs
// Bootstraps all game systems and acts as the single scene-level controller.

using UnityEngine;

namespace BeybladeShop
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private PlayerInventory    _playerInventory;
        [SerializeField] private ShopProgressionSystem _shopProgression;
        [SerializeField] private PackOpeningSystem  _packOpening;
        [SerializeField] private RestockManager     _restockManager;
        [SerializeField] private BattleSimulator    _battleSimulator;
        [SerializeField] private TournamentManager  _tournamentManager;
        [SerializeField] private AssemblyWorkbench  _workbench;
        [SerializeField] private CustomerSpawner    _customerSpawner;

        [Header("Starting Money")]
        [SerializeField] private float _startingMoney = 100f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            // Give player starting money (set on PlayerInventory directly for inspector clarity)
            Debug.Log($"[GameManager] Beyblade Shop Simulator started. Money: ${_startingMoney}");
            Debug.Log($"[GameManager] Shop Level: {_shopProgression.CurrentLevel}");
            Debug.Log($"[GameManager] {_shopProgression.GetUnlockSummary()}");
        }

        // ─── Convenience Passthrough ──────────────────────────────────────────────

        public PlayerInventory     Inventory      => _playerInventory;
        public ShopProgressionSystem ShopProgress => _shopProgression;
        public PackOpeningSystem   PackOpener     => _packOpening;
        public RestockManager      Restock        => _restockManager;
        public BattleSimulator     Battle         => _battleSimulator;
        public TournamentManager   Tournament     => _tournamentManager;
        public AssemblyWorkbench   Workbench      => _workbench;
    }
}
