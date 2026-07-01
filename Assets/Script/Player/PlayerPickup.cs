using UnityEngine;

namespace BeybladeShop
{
    public class PlayerPickup : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private Camera _lookCamera;
        [SerializeField] private float _interactRange = 2.5f;
        [SerializeField] private Transform _holdPoint;
        [SerializeField] private KeyCode _interactKey = KeyCode.E;
        [SerializeField] private KeyCode _dropKey = KeyCode.G;

        [Header("Layers")]
        [SerializeField] private LayerMask _pickupLayer;
        [SerializeField] private LayerMask _rackLayer;
        [SerializeField] private LayerMask _dustbinLayer;

        private ProductBox _heldBox;
        private RackStockSlot _focusedRackSlot;
        private Dustbin _focusedDustbin;

        public bool IsHoldingBox => _heldBox != null;
        public string HeldBoxName => _heldBox != null ? _heldBox.DisplayName : string.Empty;
        public int HeldBoxQty => _heldBox != null ? _heldBox.quantity : 0;

        private void Awake()
        {
            if (_lookCamera == null)
            {
                _lookCamera = GetComponentInChildren<Camera>(true);
            }

            if (_lookCamera == null)
            {
                _lookCamera = Camera.main;
            }

            if (_pickupLayer.value == 0) _pickupLayer = LayerMask.GetMask("Product");
            if (_rackLayer.value == 0) _rackLayer = LayerMask.GetMask("Rack");
            if (_dustbinLayer.value == 0) _dustbinLayer = LayerMask.GetMask("Dustbin");
        }

        private void Update()
        {
            UpdateFocusedTargets();

            if (Input.GetKeyDown(_interactKey))
            {
                HandleInteract();
            }

            if (_heldBox != null && Input.GetKeyDown(_dropKey))
            {
                DropBox();
            }
        }

        private void LateUpdate()
        {
            if (_heldBox == null || _holdPoint == null)
            {
                return;
            }

            _heldBox.transform.SetPositionAndRotation(_holdPoint.position, _holdPoint.rotation);
        }

        private void HandleInteract()
        {
            if (_heldBox == null)
            {
                TryPickup();
                return;
            }

            if (_focusedRackSlot != null)
            {
                _focusedRackSlot.TryPlaceOneUnit(_heldBox);
                return;
            }

            if (_focusedDustbin != null && _heldBox.IsEmpty)
            {
                if (_focusedDustbin.TryDiscard(_heldBox))
                {
                    _heldBox = null;
                }

                return;
            }

            Debug.Log("[Pickup] Hold a product box and look at a rack shelf layer to stock it.");
        }

        private void TryPickup()
        {
            ProductBox target = null;

            if (TryRaycastProductBox(out ProductBox raycastBox))
            {
                target = raycastBox;
            }
            else
            {
                target = FindClosestProductBox();
            }

            if (target == null)
            {
                return;
            }

            _heldBox = target;
            _heldBox.transform.SetParent(_holdPoint, true);
            _heldBox.transform.SetPositionAndRotation(_holdPoint.position, _holdPoint.rotation);

            if (_heldBox.TryGetComponent(out Rigidbody rigidbody))
            {
                rigidbody.isKinematic = true;
                rigidbody.linearVelocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;
            }

            Debug.Log($"[Pickup] Picked up {_heldBox.DisplayName} ({_heldBox.quantity} left).");
        }

        private void DropBox()
        {
            if (_heldBox == null)
            {
                return;
            }

            ProductBox box = _heldBox;
            _heldBox = null;
            box.transform.SetParent(null, true);

            if (box.TryGetComponent(out Rigidbody rigidbody))
            {
                rigidbody.isKinematic = false;
            }
        }

        private void UpdateFocusedTargets()
        {
            RackStockSlot newRackSlot = null;
            Dustbin newDustbin = null;

            if (_heldBox != null)
            {
                TryRaycastRackSlot(out newRackSlot);
                TryRaycastDustbin(out newDustbin);
            }

            if (newRackSlot != _focusedRackSlot)
            {
                _focusedRackSlot?.SetHighlight(false);
                _focusedRackSlot = newRackSlot;
                _focusedRackSlot?.SetHighlight(true);
            }

            if (newDustbin != _focusedDustbin)
            {
                _focusedDustbin?.SetHighlight(false);
                _focusedDustbin = newDustbin;
                _focusedDustbin?.SetHighlight(true);
            }
        }

        private bool TryRaycastProductBox(out ProductBox box)
        {
            box = null;
            if (!TryGetLookRay(out Ray ray))
            {
                return false;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, _interactRange, _pickupLayer, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            box = hit.collider.GetComponentInParent<ProductBox>();
            return box != null;
        }

        private bool TryRaycastRackSlot(out RackStockSlot slot)
        {
            slot = null;
            if (!TryGetLookRay(out Ray ray))
            {
                return false;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, _interactRange, _rackLayer, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            slot = hit.collider.GetComponentInParent<RackStockSlot>();
            return slot != null;
        }

        private bool TryRaycastDustbin(out Dustbin dustbin)
        {
            dustbin = null;
            if (!TryGetLookRay(out Ray ray) || _dustbinLayer.value == 0)
            {
                return false;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, _interactRange, _dustbinLayer, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            dustbin = hit.collider.GetComponentInParent<Dustbin>();
            return dustbin != null;
        }

        private ProductBox FindClosestProductBox()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, _interactRange, _pickupLayer, QueryTriggerInteraction.Collide);
            ProductBox closestBox = null;
            float closestDistance = float.MaxValue;

            foreach (Collider hit in hits)
            {
                ProductBox candidate = hit.GetComponentInParent<ProductBox>();
                if (candidate == null)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(candidate.transform.position - transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestBox = candidate;
                }
            }

            return closestBox;
        }

        private bool TryGetLookRay(out Ray ray)
        {
            Camera cameraToUse = _lookCamera != null ? _lookCamera : Camera.main;
            if (cameraToUse == null)
            {
                ray = default;
                return false;
            }

            ray = cameraToUse.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _interactRange);
        }
    }
}
