using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [RequireComponent(typeof(Collider))]
    public class RackStockSlot : MonoBehaviour
    {
        [SerializeField] private ShopRack _rack;
        [SerializeField] private GameObject _highlightObject;
        [SerializeField] private InteractionHighlight _interactionHighlight;
        [SerializeField] private bool _highlightOnBoxTrigger;
        [SerializeField] private RackPlacementAnimator _animator;
        [SerializeField] private List<RackDisplaySlot> _displaySlots = new();

        private object _productKey;
        private ProductBoxType _productType;
        private BeybladePackData _pack;
        private StadiumData _stadium;
        private LauncherData _launcher;

        public bool HasStock => StockCount > 0;

        public int StockCount
        {
            get
            {
                int count = 0;
                foreach (RackDisplaySlot slot in _displaySlots)
                {
                    if (slot != null && slot.IsOccupied)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        private void Awake()
        {
            Collider slotCollider = GetComponent<Collider>();
            slotCollider.isTrigger = true;

            if (_rack == null) _rack = GetComponentInParent<ShopRack>();
            if (_animator == null) _animator = GetComponent<RackPlacementAnimator>();
            if (_animator == null) _animator = gameObject.AddComponent<RackPlacementAnimator>();

            AutoCollectDisplaySlots();
            ValidateHighlightObject();
        }

        public void Configure(ShopRack rack)
        {
            _rack = rack;
            if (_animator == null) _animator = GetComponent<RackPlacementAnimator>();
            if (_animator == null) _animator = gameObject.AddComponent<RackPlacementAnimator>();
            AutoCollectDisplaySlots();
            ValidateHighlightObject();
        }

        public bool TryPlaceOneUnit(ProductBox box)
        {
            if (!CanPlaceOneUnit(box, out string failureReason))
            {
                Debug.Log(failureReason);
                return false;
            }

            RackDisplaySlot freeSlot = GetNextFreeDisplaySlot();
            if (freeSlot == null)
            {
                return false;
            }

            if (!box.TryTakeOneUnit(out GameObject movingModel,
                    out Vector3 startPosition,
                    out Quaternion startRotation,
                    out Vector3 startScale))
            {
                return false;
            }

            LockToProduct(box);
            freeSlot.Reserve();
            _rack.NotifyStockChanged();
            _animator.PlaceExistingUnit(movingModel, freeSlot, startPosition, startRotation, startScale, _rack.NotifyStockChanged);
            return true;
        }

        public bool CanPlaceOneUnit(ProductBox box)
        {
            return CanPlaceOneUnit(box, out _);
        }

        public bool CanPlaceOneUnit(ProductBox box, out string failureReason)
        {
            if (_rack == null)
            {
                failureReason = "[RackStockSlot] No rack assigned.";
                return false;
            }

            if (box == null || box.IsEmpty || !box.HasValidProduct)
            {
                failureReason = "[RackStockSlot] Box is empty or has no product assigned.";
                return false;
            }

            if (!CanAcceptProduct(box.ProductKey))
            {
                failureReason = "[RackStockSlot] This shelf layer already stocks a different product.";
                return false;
            }

            if (GetNextFreeDisplaySlot() == null)
            {
                failureReason = "[RackStockSlot] This shelf layer is full.";
                return false;
            }

            failureReason = string.Empty;
            return true;
        }

        public bool CanAcceptProduct(object productKey)
        {
            return _productKey == null || Equals(_productKey, productKey);
        }

        public RackDisplaySlot GetNextFreeDisplaySlot()
        {
            AutoCollectDisplaySlots();
            foreach (RackDisplaySlot slot in _displaySlots)
            {
                if (slot != null && slot.IsAvailable)
                {
                    return slot;
                }
            }

            return null;
        }

        public bool TryTakeForCustomer(CustomerCart cart)
        {
            if (cart == null || !HasStock)
            {
                return false;
            }

            int quantity = Mathf.Clamp(GetRandomBuyQty(), 1, StockCount);
            float sellPrice = SellPrice;

            if (!TryRemoveFromInventory(quantity))
            {
                ClearInvalidStock();
                return false;
            }

            for (int i = 0; i < quantity; i++)
            {
                RackDisplaySlot occupiedSlot = GetFirstOccupiedSlot();
                if (occupiedSlot == null)
                {
                    break;
                }

                occupiedSlot.Clear();
            }

            cart.AddItem(DisplayName, sellPrice, quantity);
            UnlockIfEmpty();
            _rack.NotifyStockChanged();
            Debug.Log($"[RackStockSlot] Customer took {quantity}x {DisplayName} at ${sellPrice:F2}");
            return true;
        }

        public void SetHighlight(bool on)
        {
            SetHighlight(on, true);
        }

        public void SetHighlight(bool on, bool canInteract)
        {
            InteractionHighlight highlight = GetOrCreateInteractionHighlight();
            if (highlight == null)
            {
                return;
            }

            highlight.SetHighlighted(on, canInteract);
        }

        private void ValidateHighlightObject()
        {
            if (_highlightObject == null || IsHighlightObjectSafe())
            {
                if (_highlightObject != null)
                {
                    GetOrCreateInteractionHighlight()?.UseHighlightObject(_highlightObject);
                }

                return;
            }

            Debug.LogWarning(
                "[RackStockSlot] Highlight Object cannot be this shelf or one of its parents. " +
                "Assign a separate child used only for the highlight effect.",
                this);
            _highlightObject = null;
        }

        private bool IsHighlightObjectSafe()
        {
            return _highlightObject != null && !transform.IsChildOf(_highlightObject.transform);
        }

        private InteractionHighlight GetOrCreateInteractionHighlight()
        {
            if (_interactionHighlight != null)
            {
                return _interactionHighlight;
            }

            _interactionHighlight = GetComponent<InteractionHighlight>();
            if (_interactionHighlight == null)
            {
                _interactionHighlight = gameObject.AddComponent<InteractionHighlight>();
            }

            if (IsHighlightObjectSafe())
            {
                _interactionHighlight.UseHighlightObject(_highlightObject);
            }

            return _interactionHighlight;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_highlightOnBoxTrigger && other.GetComponentInParent<ProductBox>() != null) SetHighlight(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (_highlightOnBoxTrigger && other.GetComponentInParent<ProductBox>() != null) SetHighlight(false);
        }

        private void AutoCollectDisplaySlots()
        {
            _displaySlots.RemoveAll(slot => slot == null);

            RackDisplaySlot[] existingSlots = GetComponentsInChildren<RackDisplaySlot>(true);
            foreach (RackDisplaySlot slot in existingSlots)
            {
                if (!_displaySlots.Contains(slot))
                {
                    _displaySlots.Add(slot);
                }
            }

            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child == transform || !LooksLikePlacementPoint(child))
                {
                    continue;
                }

                RackDisplaySlot slot = child.GetComponent<RackDisplaySlot>();
                if (slot == null)
                {
                    slot = child.gameObject.AddComponent<RackDisplaySlot>();
                }

                if (!_displaySlots.Contains(slot))
                {
                    _displaySlots.Add(slot);
                }
            }

            _displaySlots.Sort((left, right) =>
            {
                if (left == null || right == null) return 0;
                int z = left.transform.localPosition.z.CompareTo(right.transform.localPosition.z);
                return z != 0 ? z : left.transform.localPosition.x.CompareTo(right.transform.localPosition.x);
            });
        }

        private static bool LooksLikePlacementPoint(Transform candidate)
        {
            string lowerName = candidate.name.ToLowerInvariant();
            return lowerName.Contains("placement") || candidate.GetComponent<RackDisplaySlot>() != null;
        }

        private void LockToProduct(ProductBox box)
        {
            if (_productKey != null)
            {
                return;
            }

            _productKey = box.ProductKey;
            _productType = box.boxType;
            _pack = box.pack;
            _stadium = box.stadium;
            _launcher = box.launcher;
        }

        private void UnlockIfEmpty()
        {
            if (HasStock)
            {
                return;
            }

            _productKey = null;
            _pack = null;
            _stadium = null;
            _launcher = null;
        }

        private RackDisplaySlot GetFirstOccupiedSlot()
        {
            foreach (RackDisplaySlot slot in _displaySlots)
            {
                if (slot != null && slot.IsOccupied)
                {
                    return slot;
                }
            }

            return null;
        }

        private void ClearInvalidStock()
        {
            foreach (RackDisplaySlot slot in _displaySlots)
            {
                slot?.Clear();
            }

            UnlockIfEmpty();
            _rack.NotifyStockChanged();
        }

        private int GetRandomBuyQty()
        {
            return _productType switch
            {
                ProductBoxType.Pack when _pack != null => _pack.GetRandomNPCBuyAmount(),
                ProductBoxType.Stadium when _stadium != null => Random.Range(_stadium.npcBuyAmountMin, _stadium.npcBuyAmountMax + 1),
                ProductBoxType.Launcher when _launcher != null => Random.Range(_launcher.npcBuyAmountMin, _launcher.npcBuyAmountMax + 1),
                _ => 1
            };
        }

        private string DisplayName => _productType switch
        {
            ProductBoxType.Pack => _pack != null ? _pack.productName : "Unknown",
            ProductBoxType.Stadium => _stadium != null ? _stadium.productName : "Unknown",
            ProductBoxType.Launcher => _launcher != null ? _launcher.productName : "Unknown",
            _ => "Unknown"
        };

        private float SellPrice => _productType switch
        {
            ProductBoxType.Pack => _pack != null ? _pack.GetRandomSellPrice() : 0f,
            ProductBoxType.Stadium => _stadium != null ? _stadium.GetRandomSellPrice() : 0f,
            ProductBoxType.Launcher => _launcher != null ? _launcher.GetRandomSellPrice() : 0f,
            _ => 0f
        };

        private bool TryRemoveFromInventory(int quantity)
        {
            return _productType switch
            {
                ProductBoxType.Pack when _pack != null => PlayerInventory.Instance != null && PlayerInventory.Instance.TryRemovePackStock(_pack, quantity),
                ProductBoxType.Stadium when _stadium != null => PlayerInventory.Instance != null && PlayerInventory.Instance.TryRemoveStadiumStock(_stadium, quantity),
                ProductBoxType.Launcher when _launcher != null => PlayerInventory.Instance != null && PlayerInventory.Instance.TryRemoveLauncherStock(_launcher, quantity),
                _ => false
            };
        }
    }
}
