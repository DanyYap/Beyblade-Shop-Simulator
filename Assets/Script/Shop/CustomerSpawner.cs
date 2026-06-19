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

        private float _timer;
        private float _currentInterval;

        private void Start()
        {
            RefreshInterval();
            ShopProgressionSystem.Instance.OnShopLevelUp += _ => RefreshInterval();
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= _currentInterval)
            {
                _timer = 0f;
                SpawnCustomer();
            }
        }

        private void RefreshInterval()
        {
            // Higher shop level = more frequent customers
            int levelIndex = (int)ShopProgressionSystem.Instance.CurrentLevel;
            _currentInterval = Mathf.Max(5f, _baseSpawnInterval / levelIndex);
        }

        private void SpawnCustomer()
        {
            if (_customerPrefab == null || _spawnPoints.Length == 0) return;
            Transform spawnPt = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
            Instantiate(_customerPrefab, spawnPt.position, spawnPt.rotation);
        }
    }
}
