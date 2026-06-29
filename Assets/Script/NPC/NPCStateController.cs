// NPCStateController.cs
// Attach to your NPC prefab alongside NavMeshAgent and CustomerCart.
// This fully replaces the old NPCCustomer.cs.

using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace BeybladeShop
{
    public enum NPCState
    {
        Spawning,
        Entering,
        Browsing,
        WalkingToShelf,
        PickingUpItem,
        WalkingToCounter,
        Paying,
        Leaving
    }

    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(CustomerCart))]
    public class NPCStateController : MonoBehaviour
    {
        // ?? Inspector ?????????????????????????????????????????????????????????

        [Header("Waypoints")]
        [SerializeField] private Transform _entryPoint;     // door / spawn arrival spot
        [SerializeField] private Transform _exitPoint;      // where NPC walks to leave
        [SerializeField] private Transform _counterPoint;   // in front of cashier counter

        [Header("Behaviour Tuning")]
        [SerializeField] private float _browseDecideTime = 2f;   // think time before picking shelf
        [SerializeField] private float _pickupDuration = 1.5f; // how long "grabbing" takes
        [SerializeField] private float _maxShelfVisits = 3;    // how many racks NPC checks
        [SerializeField] private float _arrivalThreshold = 0.4f; // distance to consider "arrived"

        [Header("References")]
        [SerializeField] private CashierScanner _cashierScanner;   // assign in Inspector or found at runtime

        // ?? Runtime State ?????????????????????????????????????????????????????

        public NPCState CurrentState { get; private set; } = NPCState.Spawning;

        private NavMeshAgent _agent;
        private CustomerCart _cart;
        private ShopRackRegistry _rackRegistry;   // knows all racks in the scene
        private ShopRack _targetRack;
        private int _shelfVisitCount;

        // ?? Lifecycle ?????????????????????????????????????????????????????????

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _cart = GetComponent<CustomerCart>();
            _rackRegistry = FindObjectOfType<ShopRackRegistry>();

            if (_cashierScanner == null)
                _cashierScanner = FindObjectOfType<CashierScanner>();
        }

        private void Start()
        {
            TransitionTo(NPCState.Entering);
        }

        private void Update()
        {
            switch (CurrentState)
            {
                case NPCState.Entering: UpdateEntering(); break;
                case NPCState.WalkingToShelf: UpdateWalkingToShelf(); break;
                case NPCState.WalkingToCounter: UpdateWalkingToCounter(); break;
                case NPCState.Leaving: UpdateLeaving(); break;
            }
        }

        // ?? State Transitions ?????????????????????????????????????????????????

        private void TransitionTo(NPCState next)
        {
            CurrentState = next;

            switch (next)
            {
                case NPCState.Entering:
                    MoveTo(_entryPoint.position);
                    break;

                case NPCState.Browsing:
                    StartCoroutine(DoBrowsing());
                    break;

                case NPCState.WalkingToShelf:
                    MoveTo(_targetRack.GetStandingPosition());
                    break;

                case NPCState.PickingUpItem:
                    StartCoroutine(DoPickup());
                    break;

                case NPCState.WalkingToCounter:
                    MoveTo(_counterPoint.position);
                    break;

                case NPCState.Paying:
                    StartCoroutine(DoPaying());
                    break;

                case NPCState.Leaving:
                    MoveTo(_exitPoint.position);
                    break;
            }
        }

        // ?? Per-State Update Checks ???????????????????????????????????????????

        private void UpdateEntering()
        {
            if (HasArrived())
                TransitionTo(NPCState.Browsing);
        }

        private void UpdateWalkingToShelf()
        {
            if (HasArrived())
                TransitionTo(NPCState.PickingUpItem);
        }

        private void UpdateWalkingToCounter()
        {
            if (HasArrived())
                TransitionTo(NPCState.Paying);
        }

        private void UpdateLeaving()
        {
            if (HasArrived())
                Destroy(gameObject);
        }

        // ?? Coroutine States ??????????????????????????????????????????????????

        private IEnumerator DoBrowsing()
        {
            _agent.isStopped = true;
            yield return new WaitForSeconds(_browseDecideTime);
            _agent.isStopped = false;

            _shelfVisitCount++;

            // Decide: done shopping or visit another shelf?
            bool doneShopping = _shelfVisitCount >= _maxShelfVisits
                             || (_cart.items.Count > 0 && Random.value < 0.4f);

            if (doneShopping)
            {
                TransitionTo(NPCState.WalkingToCounter);
                yield break;
            }

            // Pick a rack that has stock
            _targetRack = _rackRegistry.GetRandomAvailableRack();
            if (_targetRack == null)
            {
                // Nothing in stock — go straight to counter (empty-handed)
                TransitionTo(NPCState.WalkingToCounter);
                yield break;
            }

            TransitionTo(NPCState.WalkingToShelf);
        }

        private IEnumerator DoPickup()
        {
            _agent.isStopped = true;

            // Face the rack
            Vector3 dir = (_targetRack.transform.position - transform.position);
            dir.y = 0;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(dir);

            yield return new WaitForSeconds(_pickupDuration);

            // Try to grab an item from this rack
            _targetRack.NPCTakeItem(_cart);

            _agent.isStopped = false;

            // Go back to browsing to decide what to do next
            TransitionTo(NPCState.Browsing);
        }

        private IEnumerator DoPaying()
        {
            _agent.isStopped = true;

            // Face the counter
            if (_counterPoint != null)
            {
                Vector3 dir = (_counterPoint.position - transform.position);
                dir.y = 0;
                if (dir != Vector3.zero)
                    transform.rotation = Quaternion.LookRotation(dir);
            }

            yield return new WaitForSeconds(0.5f); // brief pause before scanning

            if (_cart.items.Count > 0)
                _cashierScanner.StartCheckout(_cart);
            else
                Debug.Log("[NPC] Reached counter with empty cart — leaving.");

            // Wait for scanning to finish then leave
            float waitTime = _cart.items.Count * 0.8f + 1f;
            yield return new WaitForSeconds(waitTime);

            TransitionTo(NPCState.Leaving);
        }

        // ?? Helpers ???????????????????????????????????????????????????????????

        private void MoveTo(Vector3 destination)
        {
            _agent.isStopped = false;
            _agent.SetDestination(destination);
        }

        private bool HasArrived()
        {
            if (_agent.pathPending) return false;
            return _agent.remainingDistance <= _arrivalThreshold;
        }
    }
}
