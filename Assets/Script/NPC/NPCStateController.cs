using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace BeybladeShop
{
    public enum NPCState
    {
        Spawning,
        Entering,
        WalkingToBrowsePoint,
        Browsing,
        WalkingToShelf,
        PickingUpItem,
        QueueingForCheckout,
        WaitingForCheckout,
        Leaving
    }

    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(CustomerCart))]
    public class NPCStateController : MonoBehaviour
    {
        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

        [Header("Waypoints")]
        [SerializeField] private Transform _entryPoint;
        [SerializeField] private Transform _exitPoint;
        [SerializeField] private Transform _counterPoint;

        [Header("Human Shopping Behaviour")]
        [SerializeField] private List<Transform> _shoppingPoints = new();
        [SerializeField] private float _minimumThinkingTime = 1.5f;
        [SerializeField] private float _maximumThinkingTime = 4.5f;
        [SerializeField] private int _minimumWanderStops = 1;
        [SerializeField] private int _maximumWanderStops = 3;

        [Header("Behaviour Tuning")]
        [SerializeField] private float _pickupDuration = 1.5f;
        [SerializeField] private int _maxShelfVisits = 3;
        [SerializeField] private float _arrivalThreshold = 0.4f;
        [SerializeField] private float _maxCheckoutWaitTime = 45f;

        [Header("References")]
        [SerializeField] private CashierScanner _cashierScanner;
        [SerializeField] private Animator _animator;
        [SerializeField] private float _walkingSpeedThreshold = 0.05f;

        public NPCState CurrentState { get; private set; } = NPCState.Spawning;

        private NavMeshAgent _agent;
        private CustomerCart _cart;
        private ShopRackRegistry _rackRegistry;
        private ShopRack _targetRack;
        private Vector3 _browseDestination;
        private int _remainingWanderStops;
        private int _shelfVisitCount;
        private float _checkoutWaitTimer;
        private bool _hasWalkingParameter;
        private bool _isLeaving;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _cart = GetComponent<CustomerCart>();
            _rackRegistry = ShopRackRegistry.Instance != null
                ? ShopRackRegistry.Instance
                : FindFirstObjectByType<ShopRackRegistry>();

            if (_cashierScanner == null)
            {
                _cashierScanner = FindFirstObjectByType<CashierScanner>();
            }

            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            AutoCollectShoppingPoints();
            CacheAnimatorParameters();
        }

        private void Start()
        {
            if (!HasRequiredRoute())
            {
                Debug.LogError(
                    "[NPC] Entry Point, Exit Point, Counter Point, and Cashier Scanner must be assigned.",
                    this);
                enabled = false;
                return;
            }

            if (_cart.items.Count == 0 &&
                (_rackRegistry == null || !_rackRegistry.HasAvailableStock))
            {
                Destroy(gameObject);
                return;
            }

            TransitionTo(NPCState.Entering);
        }

        private void Update()
        {
            switch (CurrentState)
            {
                case NPCState.Entering:
                    if (HasArrived()) BeginBrowsingCycle();
                    break;

                case NPCState.WalkingToBrowsePoint:
                    if (HasArrivedAt(_browseDestination)) TransitionTo(NPCState.Browsing);
                    break;

                case NPCState.WalkingToShelf:
                    if (HasArrived()) TransitionTo(NPCState.PickingUpItem);
                    break;

                case NPCState.QueueingForCheckout:
                    UpdateCheckoutQueue();
                    break;

                case NPCState.WaitingForCheckout:
                    UpdateCheckoutPatience();
                    break;

                case NPCState.Leaving:
                    if (HasArrived()) Destroy(gameObject);
                    break;
            }

            UpdateAnimation();
        }

        private void OnDisable()
        {
            _cashierScanner?.LeaveQueue(this);
            SetWalkingAnimation(false);
        }

        public void Configure(Transform entryPoint, Transform exitPoint, Transform counterPoint,
                              CashierScanner cashierScanner)
        {
            _entryPoint = entryPoint;
            _exitPoint = exitPoint;
            _counterPoint = counterPoint;
            _cashierScanner = cashierScanner;
        }

        public void CompleteCheckout()
        {
            if (CurrentState != NPCState.WaitingForCheckout &&
                CurrentState != NPCState.QueueingForCheckout)
            {
                return;
            }

            TransitionTo(NPCState.Leaving);
        }

        private void TransitionTo(NPCState next)
        {
            if (_isLeaving && next != NPCState.Leaving)
            {
                return;
            }

            CurrentState = next;

            switch (next)
            {
                case NPCState.Entering:
                    MoveTo(_entryPoint.position);
                    break;

                case NPCState.Browsing:
                    StartCoroutine(DoBrowsing());
                    break;

                case NPCState.WalkingToBrowsePoint:
                    MoveTo(_browseDestination);
                    break;

                case NPCState.WalkingToShelf:
                    MoveTo(_targetRack.GetStandingPosition());
                    break;

                case NPCState.PickingUpItem:
                    StartCoroutine(DoPickup());
                    break;

                case NPCState.QueueingForCheckout:
                    BeginCheckoutQueue();
                    break;

                case NPCState.WaitingForCheckout:
                    StopMoving();
                    FacePoint(_counterPoint);
                    if (!_cashierScanner.TryBeginCheckout(this, _cart))
                    {
                        CurrentState = NPCState.QueueingForCheckout;
                    }
                    break;

                case NPCState.Leaving:
                    _isLeaving = true;
                    _cashierScanner?.LeaveQueue(this);
                    MoveTo(_exitPoint.position);
                    break;
            }
        }

        private IEnumerator DoBrowsing()
        {
            StopMoving();
            ShopRack observedRack = _rackRegistry != null
                ? _rackRegistry.GetRandomAvailableRack()
                : null;
            FacePoint(observedRack != null ? observedRack.transform : null);

            float minimum = Mathf.Max(0f, _minimumThinkingTime);
            float maximum = Mathf.Max(minimum, _maximumThinkingTime);
            yield return new WaitForSeconds(Random.Range(minimum, maximum));

            if (CurrentState != NPCState.Browsing)
            {
                yield break;
            }

            _remainingWanderStops--;
            if (_remainingWanderStops > 0 && TryMoveToRandomShoppingPoint())
            {
                yield break;
            }

            bool doneShopping = _shelfVisitCount >= Mathf.Max(1, _maxShelfVisits) ||
                                (_cart.items.Count > 0 && Random.value < 0.4f);

            if (doneShopping)
            {
                TransitionTo(_cart.items.Count > 0
                    ? NPCState.QueueingForCheckout
                    : NPCState.Leaving);
                yield break;
            }

            _targetRack = _rackRegistry != null ? _rackRegistry.GetRandomAvailableRack() : null;
            if (_targetRack == null)
            {
                TransitionTo(_cart.items.Count > 0
                    ? NPCState.QueueingForCheckout
                    : NPCState.Leaving);
                yield break;
            }

            TransitionTo(NPCState.WalkingToShelf);
        }

        private IEnumerator DoPickup()
        {
            StopMoving();
            FacePoint(_targetRack != null ? _targetRack.transform : null);
            yield return new WaitForSeconds(_pickupDuration);

            if (CurrentState != NPCState.PickingUpItem)
            {
                yield break;
            }

            if (_targetRack != null)
            {
                _targetRack.NPCTakeItem(_cart);
                _shelfVisitCount++;
            }

            BeginBrowsingCycle();
        }

        private void BeginBrowsingCycle()
        {
            int minimumStops = Mathf.Max(1, _minimumWanderStops);
            int maximumStops = Mathf.Max(minimumStops, _maximumWanderStops);
            _remainingWanderStops = Random.Range(minimumStops, maximumStops + 1);

            if (!TryMoveToRandomShoppingPoint())
            {
                TransitionTo(NPCState.Browsing);
            }
        }

        private bool TryMoveToRandomShoppingPoint()
        {
            _shoppingPoints.RemoveAll(point => point == null || !point.gameObject.activeInHierarchy);
            if (_shoppingPoints.Count == 0)
            {
                return false;
            }

            int startIndex = Random.Range(0, _shoppingPoints.Count);
            for (int offset = 0; offset < _shoppingPoints.Count; offset++)
            {
                Transform point = _shoppingPoints[(startIndex + offset) % _shoppingPoints.Count];
                if (!NavMesh.SamplePosition(point.position, out NavMeshHit hit, 1.5f, _agent.areaMask))
                {
                    continue;
                }

                Vector3 distance = hit.position - transform.position;
                distance.y = 0f;
                if (_shoppingPoints.Count > 1 && distance.sqrMagnitude < 0.25f)
                {
                    continue;
                }

                _browseDestination = hit.position;
                TransitionTo(NPCState.WalkingToBrowsePoint);
                return true;
            }

            return false;
        }

        private void BeginCheckoutQueue()
        {
            _checkoutWaitTimer = 0f;
            if (_cart.items.Count == 0 || !_cashierScanner.TryJoinQueue(this))
            {
                TransitionTo(NPCState.Leaving);
                return;
            }

            MoveTo(_cashierScanner.GetQueueDestination(this));
        }

        private void UpdateCheckoutQueue()
        {
            UpdateCheckoutPatience();
            if (CurrentState != NPCState.QueueingForCheckout)
            {
                return;
            }

            Vector3 destination = _cashierScanner.GetQueueDestination(this);
            MoveTo(destination);

            if (_cashierScanner.IsFirstInQueue(this) && HasArrivedAt(destination))
            {
                TransitionTo(NPCState.WaitingForCheckout);
            }
        }

        private void UpdateCheckoutPatience()
        {
            _checkoutWaitTimer += Time.deltaTime;
            if (_maxCheckoutWaitTime <= 0f || _checkoutWaitTimer < _maxCheckoutWaitTime)
            {
                return;
            }

            Debug.Log($"[NPC] {name} left after waiting {_maxCheckoutWaitTime:F0} seconds for checkout.");
            TransitionTo(NPCState.Leaving);
        }

        private void MoveTo(Vector3 destination)
        {
            if (!_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            _agent.isStopped = false;
            _agent.SetDestination(destination);
        }

        private void StopMoving()
        {
            if (!_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            _agent.isStopped = true;
            _agent.ResetPath();
        }

        private bool HasArrived()
        {
            return !_agent.pathPending && _agent.isOnNavMesh &&
                   _agent.remainingDistance <= Mathf.Max(_arrivalThreshold, _agent.stoppingDistance);
        }

        private bool HasArrivedAt(Vector3 destination)
        {
            Vector3 offset = destination - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= _arrivalThreshold * _arrivalThreshold && HasArrived();
        }

        private void FacePoint(Transform point)
        {
            if (point == null)
            {
                return;
            }

            Vector3 direction = point.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private bool HasRequiredRoute()
        {
            return _entryPoint != null && _exitPoint != null && _counterPoint != null &&
                   _cashierScanner != null;
        }

        private void AutoCollectShoppingPoints()
        {
            _shoppingPoints.RemoveAll(point => point == null);
            if (_shoppingPoints.Count > 0)
            {
                return;
            }

            foreach (Transform point in FindObjectsByType<Transform>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string pointName = point.name.ToLowerInvariant();
                if (pointName == "shopping point" || pointName.StartsWith("visit point"))
                {
                    _shoppingPoints.Add(point);
                }
            }
        }

        private void CacheAnimatorParameters()
        {
            _hasWalkingParameter = false;
            if (_animator == null)
            {
                return;
            }

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.nameHash == IsWalkingHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    _hasWalkingParameter = true;
                    break;
                }
            }
        }

        private void UpdateAnimation()
        {
            bool walking = _agent.enabled && _agent.isOnNavMesh && !_agent.isStopped &&
                           _agent.desiredVelocity.sqrMagnitude >
                           _walkingSpeedThreshold * _walkingSpeedThreshold;
            SetWalkingAnimation(walking);
        }

        private void SetWalkingAnimation(bool walking)
        {
            if (_animator != null && _hasWalkingParameter)
            {
                _animator.SetBool(IsWalkingHash, walking);
            }
        }
    }
}
