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
        [SerializeField] private bool _alignHeldBoxWithView = true;

        [Header("Feedback")]
        [SerializeField] private CrosshairFeedback _crosshairFeedback;
        [SerializeField] private bool _highlightLookTargets = true;

        [Header("Layers")]
        [SerializeField] private LayerMask _pickupLayer;
        [SerializeField] private LayerMask _rackLayer;
        [SerializeField] private LayerMask _dustbinLayer;

        private ProductBox _heldBox;
        private ProductBox _focusedProductBox;
        private RackStockSlot _focusedRackSlot;
        private Dustbin _focusedDustbin;
        private Vector3 _holdLocalOffset;
        private Quaternion _holdLocalRotation = Quaternion.identity;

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

            if (_crosshairFeedback == null)
            {
                _crosshairFeedback = CrosshairFeedback.FindOrCreateInScene();
            }

            if (_holdPoint != null)
            {
                _holdLocalOffset = transform.InverseTransformPoint(_holdPoint.position);
                _holdLocalRotation = Quaternion.Inverse(transform.rotation) * _holdPoint.rotation;
            }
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

        private void OnDisable()
        {
            ClearFocusedTargets();
            _crosshairFeedback?.SetState(CrosshairFeedbackState.Normal);
        }

        private void LateUpdate()
        {
            if (_heldBox == null || _holdPoint == null)
            {
                return;
            }

            UpdateHeldBoxPose();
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
            SetFocusedProductBox(null);
            _heldBox.transform.SetParent(null, true);
            UpdateHeldBoxPose();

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
            ProductBox newProductBox = null;
            RackStockSlot newRackSlot = null;
            Dustbin newDustbin = null;
            bool targetCanInteract = false;
            bool hasBlockedTarget = false;

            if (_heldBox == null)
            {
                targetCanInteract = TryRaycastProductBox(out newProductBox);
            }
            else if (TryRaycastRackSlot(out newRackSlot))
            {
                targetCanInteract = newRackSlot.CanPlaceOneUnit(_heldBox);
                hasBlockedTarget = !targetCanInteract;
            }
            else if (TryRaycastDustbin(out newDustbin))
            {
                targetCanInteract = _heldBox.IsEmpty;
                hasBlockedTarget = !targetCanInteract;
            }

            SetFocusedProductBox(newProductBox);
            SetFocusedRackSlot(newRackSlot, targetCanInteract);
            SetFocusedDustbin(newDustbin, targetCanInteract);

            CrosshairFeedbackState crosshairState = CrosshairFeedbackState.Normal;
            if (targetCanInteract)
            {
                crosshairState = CrosshairFeedbackState.Interactable;
            }
            else if (hasBlockedTarget)
            {
                crosshairState = CrosshairFeedbackState.Blocked;
            }

            _crosshairFeedback?.SetState(crosshairState);
        }

        private void SetFocusedProductBox(ProductBox newProductBox)
        {
            if (newProductBox == _focusedProductBox)
            {
                return;
            }

            if (_highlightLookTargets)
            {
                _focusedProductBox?.SetHighlight(false);
            }

            _focusedProductBox = newProductBox;

            if (_highlightLookTargets)
            {
                _focusedProductBox?.SetHighlight(true);
            }
        }

        private void SetFocusedRackSlot(RackStockSlot newRackSlot, bool canInteract)
        {
            if (newRackSlot == _focusedRackSlot)
            {
                if (_highlightLookTargets)
                {
                    _focusedRackSlot?.SetHighlight(true, canInteract);
                }

                return;
            }

            if (_highlightLookTargets)
            {
                _focusedRackSlot?.SetHighlight(false);
            }

            _focusedRackSlot = newRackSlot;

            if (_highlightLookTargets)
            {
                _focusedRackSlot?.SetHighlight(true, canInteract);
            }
        }

        private void SetFocusedDustbin(Dustbin newDustbin, bool canInteract)
        {
            if (newDustbin == _focusedDustbin)
            {
                if (_highlightLookTargets)
                {
                    _focusedDustbin?.SetHighlight(true, canInteract);
                }

                return;
            }

            if (_highlightLookTargets)
            {
                _focusedDustbin?.SetHighlight(false);
            }

            _focusedDustbin = newDustbin;

            if (_highlightLookTargets)
            {
                _focusedDustbin?.SetHighlight(true, canInteract);
            }
        }

        private void ClearFocusedTargets()
        {
            SetFocusedProductBox(null);
            SetFocusedRackSlot(null, false);
            SetFocusedDustbin(null, false);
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

        private void UpdateHeldBoxPose()
        {
            if (_heldBox == null || _holdPoint == null)
            {
                return;
            }

            if (!_alignHeldBoxWithView || _lookCamera == null)
            {
                _heldBox.transform.SetPositionAndRotation(_holdPoint.position, _holdPoint.rotation);
                return;
            }

            Vector3 forward = _lookCamera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = transform.forward;
                forward.y = 0f;
            }

            Quaternion viewYaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
            Vector3 scaledOffset = Vector3.Scale(_holdLocalOffset, transform.lossyScale);
            Vector3 position = transform.position + viewYaw * scaledOffset;
            Quaternion rotation = viewYaw * _holdLocalRotation;
            _heldBox.transform.SetPositionAndRotation(position, rotation);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _interactRange);
        }
    }
}
