// CustomerSpawner.cs
// Spawns NPC customers at regular intervals scaled to shop level.

using UnityEngine;

namespace BeybladeShop
{
    public class CustomerSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private GameObject _customerPrefab;
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField] private float _baseSpawnInterval = 15f;  // seconds between customers at level 1

        [Header("Customer Route")]
        [SerializeField] private Transform _entryPoint;
        [SerializeField] private Transform _exitPoint;
        [SerializeField] private Transform _counterPoint;
        [SerializeField] private CashierScanner _cashierScanner;

        private float _timer;
        private float _currentInterval;

        private void Awake()
        {
            ResolveSceneReferences();
        }

        private void Start()
        {
            ResolveSceneReferences();
            RefreshInterval();
            if (ShopProgressionSystem.Instance != null)
            {
                ShopProgressionSystem.Instance.OnShopLevelUp += HandleShopLevelUp;
            }
        }

        private void OnDestroy()
        {
            if (ShopProgressionSystem.Instance != null)
            {
                ShopProgressionSystem.Instance.OnShopLevelUp -= HandleShopLevelUp;
            }
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= _currentInterval && HasStockForCustomer())
            {
                _timer = 0f;
                SpawnCustomer();
            }
        }

        private void HandleShopLevelUp(ShopLevel _)
        {
            RefreshInterval();
        }

        private void RefreshInterval()
        {
            // Higher shop level = more frequent customers
            int levelIndex = ShopProgressionSystem.Instance != null
                ? Mathf.Max(1, (int)ShopProgressionSystem.Instance.CurrentLevel)
                : 1;
            _currentInterval = Mathf.Max(5f, _baseSpawnInterval / levelIndex);
        }

        private void SpawnCustomer()
        {
            if (_customerPrefab == null || _spawnPoints == null || _spawnPoints.Length == 0)
            {
                return;
            }

            Transform spawnPt = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
            GameObject customer = Instantiate(_customerPrefab, spawnPt.position, spawnPt.rotation);

            if (!customer.TryGetComponent(out NPCStateController controller))
            {
                Debug.LogError("[CustomerSpawner] Customer prefab requires an NPCStateController.", customer);
                Destroy(customer);
                return;
            }

            controller.Configure(_entryPoint, _exitPoint, _counterPoint, _cashierScanner);
        }

        private static bool HasStockForCustomer()
        {
            return ShopRackRegistry.Instance != null && ShopRackRegistry.Instance.HasAvailableStock;
        }

        private void ResolveSceneReferences()
        {
            if (_entryPoint == null) _entryPoint = FindTransform("Entry Point");
            if (_exitPoint == null) _exitPoint = FindTransform("Exit Point");
            if (_counterPoint == null) _counterPoint = FindTransform("Counter Point");
            if (_cashierScanner == null) _cashierScanner = FindFirstObjectByType<CashierScanner>();
        }

        private static Transform FindTransform(string objectName)
        {
            GameObject target = GameObject.Find(objectName);
            return target != null ? target.transform : null;
        }
    }
}
