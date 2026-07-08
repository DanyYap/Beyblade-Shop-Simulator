// ProductBox.cs
// Holds a depleting stack of one product. Each placement removes 1 unit.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public enum ProductBoxType { Pack, Stadium, Launcher }

    public class ProductBox : MonoBehaviour
    {
        [Header("What's inside this box")]
        public ProductBoxType boxType;

        [Header("Assign ONE depending on boxType")]
        public BeybladePackData pack;
        public StadiumData stadium;
        public LauncherData launcher;

        [Header("Visual model placed on rack per unit")]
        public GameObject displayModelPrefab;
        [SerializeField] private Transform _displayModelSource;
        [SerializeField] private bool _useFirstChildModelAsFallback = true;

        [Header("Quantity remaining inside this box")]
        public int quantity = 5;

        [Header("Visible contents inside this box")]
        [SerializeField] private List<Transform> _boxedVisualUnits = new();
        [SerializeField] private bool _autoCollectBoxedVisualUnits = true;
        [SerializeField] private bool _matchVisibleUnitsToQuantity = true;
        [SerializeField] private bool _autoCreateMissingVisualUnits = true;
        [SerializeField] private int _autoVisualColumns = 3;
        [SerializeField] private Vector3 _autoVisualSpacing = new(0.18f, 0.03f, 0.18f);

        [Header("Interaction Highlight")]
        [SerializeField] private GameObject _highlightObject;
        [SerializeField] private InteractionHighlight _interactionHighlight;

        private bool _visualsInitialized;

        public bool IsEmpty => quantity <= 0;

        public string DisplayName => boxType switch
        {
            ProductBoxType.Pack => pack?.productName,
            ProductBoxType.Stadium => stadium?.productName,
            ProductBoxType.Launcher => launcher?.productName,
            _ => "Unknown"
        };

        // Used by rack layers to check "is this the same product already stocked?"
        public object ProductKey => boxType switch
        {
            ProductBoxType.Pack => pack,
            ProductBoxType.Stadium => stadium,
            ProductBoxType.Launcher => launcher,
            _ => null
        };

        public bool HasValidProduct => ProductKey != null;

        private void Awake()
        {
            InitializeBoxVisuals();
            ValidateHighlightObject();
        }

        private void OnValidate()
        {
            quantity = Mathf.Max(0, quantity);
            _autoVisualColumns = Mathf.Max(1, _autoVisualColumns);
        }

        /// <summary>
        /// Removes exactly ONE unit from the box and registers it as sellable shelf stock.
        /// Returns false if the box was already empty.
        /// </summary>
        public bool TryTakeOneUnit()
        {
            if (!TryConsumeOneUnit())
            {
                return false;
            }

            HideOneBoxVisual();
            return true;
        }

        public bool TryTakeOneUnit(out GameObject modelPrefab)
        {
            modelPrefab = displayModelPrefab;
            return TryTakeOneUnit();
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

        public bool TryTakeOneUnit(out GameObject movingModel,
                                   out Vector3 startPosition,
                                   out Quaternion startRotation,
                                   out Vector3 startScale)
        {
            movingModel = null;
            CaptureDisplaySourcePose(out startPosition, out startRotation, out startScale);

            if (!TryConsumeOneUnit())
            {
                return false;
            }

            if (TryExtractVisibleUnit(out movingModel, out startPosition, out startRotation, out startScale))
            {
                return true;
            }

            movingModel = CreateDisplayModelInstance();
            if (movingModel != null)
            {
                movingModel.transform.SetPositionAndRotation(startPosition, startRotation);
                SetWorldScale(movingModel.transform, startScale);
            }

            RefreshBoxVisuals();
            return movingModel != null;
        }

        private bool TryConsumeOneUnit()
        {
            if (IsEmpty) return false;

            switch (boxType)
            {
                case ProductBoxType.Pack:
                    if (pack == null) return false;
                    PlayerInventory.Instance?.AddPackStock(pack, 1);
                    break;

                case ProductBoxType.Stadium:
                    if (stadium == null) return false;
                    PlayerInventory.Instance?.AddStadiumStock(stadium, 1);
                    break;

                case ProductBoxType.Launcher:
                    if (launcher == null) return false;
                    PlayerInventory.Instance?.AddLauncherStock(launcher, 1);
                    break;
            }

            quantity--;
            Debug.Log($"[ProductBox] Took 1x {DisplayName}, {quantity} remaining in box.");
            return true;
        }

        public void CaptureDisplaySourcePose(out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            Transform source = ResolveDisplaySource();
            if (source != null)
            {
                position = source.position;
                rotation = source.rotation;
                scale = source.lossyScale;
                return;
            }

            position = transform.position;
            rotation = transform.rotation;
            scale = transform.lossyScale * 0.35f;
        }

        public GameObject CreateDisplayModelInstance()
        {
            Transform source = ResolveDisplaySource();
            GameObject model = null;

            if (displayModelPrefab != null)
            {
                model = Instantiate(displayModelPrefab);
                model.SetActive(true);
            }
            else if (source != null)
            {
                model = Instantiate(source.gameObject);
                model.SetActive(true);
            }
            else
            {
                model = GameObject.CreatePrimitive(PrimitiveType.Cube);
                model.name = $"{DisplayName} Display Model";
                model.transform.localScale = new Vector3(0.22f, 0.08f, 0.28f);
            }

            PrepareDisplayModel(model);
            return model;
        }

        private void InitializeBoxVisuals()
        {
            if (_visualsInitialized)
            {
                CleanBoxVisualList();
                return;
            }

            _visualsInitialized = true;

            if (_autoCollectBoxedVisualUnits)
            {
                AutoCollectBoxVisuals();
            }

            CleanBoxVisualList();
            CreateMissingBoxVisuals();
            RefreshBoxVisuals();
        }

        private void AutoCollectBoxVisuals()
        {
            foreach (Transform child in transform)
            {
                if (child == null || _boxedVisualUnits.Contains(child))
                {
                    continue;
                }

                if (child.GetComponentInChildren<Renderer>(true) == null)
                {
                    continue;
                }

                _boxedVisualUnits.Add(child);
            }

            _boxedVisualUnits.Sort((left, right) =>
            {
                if (left == null || right == null) return 0;

                int y = right.localPosition.y.CompareTo(left.localPosition.y);
                if (y != 0) return y;

                int z = right.localPosition.z.CompareTo(left.localPosition.z);
                return z != 0 ? z : right.localPosition.x.CompareTo(left.localPosition.x);
            });
        }

        private void CreateMissingBoxVisuals()
        {
            if (!_autoCreateMissingVisualUnits || displayModelPrefab == null)
            {
                return;
            }

            int targetCount = Mathf.Max(0, quantity);
            while (_boxedVisualUnits.Count < targetCount)
            {
                GameObject visual = Instantiate(displayModelPrefab, transform);
                visual.name = $"{DisplayName} Box Visual {_boxedVisualUnits.Count + 1}";
                visual.SetActive(true);

                Transform visualTransform = visual.transform;
                visualTransform.localPosition = GetAutoVisualLocalPosition(_boxedVisualUnits.Count);
                visualTransform.localRotation = displayModelPrefab.transform.localRotation;
                visualTransform.localScale = displayModelPrefab.transform.localScale;

                PrepareBoxVisual(visual);
                _boxedVisualUnits.Add(visualTransform);
            }
        }

        private Vector3 GetAutoVisualLocalPosition(int index)
        {
            int columns = Mathf.Max(1, _autoVisualColumns);
            int row = index / columns;
            int column = index % columns;
            int layer = index / (columns * columns);

            Vector3 anchor = Vector3.up * 0.25f;
            if (TryGetComponent(out BoxCollider boxCollider))
            {
                anchor = boxCollider.center;
                anchor.y += boxCollider.size.y * 0.5f;
            }

            float centeredColumn = column - (columns - 1) * 0.5f;
            float centeredRow = row % columns - (columns - 1) * 0.5f;
            return anchor + new Vector3(
                centeredColumn * _autoVisualSpacing.x,
                -layer * _autoVisualSpacing.y,
                centeredRow * _autoVisualSpacing.z);
        }

        private bool TryExtractVisibleUnit(out GameObject movingModel,
                                           out Vector3 startPosition,
                                           out Quaternion startRotation,
                                           out Vector3 startScale)
        {
            InitializeBoxVisuals();

            movingModel = null;
            startPosition = transform.position;
            startRotation = transform.rotation;
            startScale = transform.lossyScale;

            for (int i = _boxedVisualUnits.Count - 1; i >= 0; i--)
            {
                Transform unit = _boxedVisualUnits[i];
                if (unit == null)
                {
                    _boxedVisualUnits.RemoveAt(i);
                    continue;
                }

                if (!unit.gameObject.activeSelf)
                {
                    continue;
                }

                startPosition = unit.position;
                startRotation = unit.rotation;
                startScale = unit.lossyScale;
                movingModel = unit.gameObject;

                _boxedVisualUnits.RemoveAt(i);
                movingModel.transform.SetParent(null, true);
                movingModel.SetActive(true);
                PrepareDisplayModel(movingModel);
                RefreshBoxVisuals();
                return true;
            }

            return false;
        }

        private void HideOneBoxVisual()
        {
            InitializeBoxVisuals();

            for (int i = _boxedVisualUnits.Count - 1; i >= 0; i--)
            {
                Transform unit = _boxedVisualUnits[i];
                if (unit == null)
                {
                    _boxedVisualUnits.RemoveAt(i);
                    continue;
                }

                if (unit.gameObject.activeSelf)
                {
                    unit.gameObject.SetActive(false);
                    return;
                }
            }
        }

        private void RefreshBoxVisuals()
        {
            if (!_matchVisibleUnitsToQuantity)
            {
                return;
            }

            CleanBoxVisualList();

            int visibleCount = Mathf.Max(0, quantity);
            for (int i = 0; i < _boxedVisualUnits.Count; i++)
            {
                Transform unit = _boxedVisualUnits[i];
                if (unit == null)
                {
                    continue;
                }

                unit.gameObject.SetActive(i < visibleCount);
            }
        }

        private void CleanBoxVisualList()
        {
            _boxedVisualUnits.RemoveAll(unit => unit == null || !unit.IsChildOf(transform));
        }

        private Transform GetActiveBoxVisual()
        {
            InitializeBoxVisuals();
            foreach (Transform unit in _boxedVisualUnits)
            {
                if (unit != null && unit.gameObject.activeSelf)
                {
                    return unit;
                }
            }

            return null;
        }

        private Transform ResolveDisplaySource()
        {
            Transform activeBoxVisual = GetActiveBoxVisual();
            if (activeBoxVisual != null)
            {
                return activeBoxVisual;
            }

            if (_displayModelSource != null)
            {
                return _displayModelSource;
            }

            // The assigned rack display is the authoritative source for its
            // visible world pose and size, even when child fallback is disabled.
            if (displayModelPrefab != null)
            {
                return displayModelPrefab.transform;
            }

            if (!_useFirstChildModelAsFallback)
            {
                return null;
            }

            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            foreach (Renderer rendererComponent in renderers)
            {
                if (rendererComponent.transform == transform)
                {
                    continue;
                }

                if (!rendererComponent.gameObject.activeInHierarchy)
                {
                    continue;
                }

                return rendererComponent.transform;
            }

            return null;
        }

        private static void PrepareBoxVisual(GameObject model)
        {
            if (model == null)
            {
                return;
            }

            Rigidbody[] rigidbodies = model.GetComponentsInChildren<Rigidbody>(true);
            foreach (Rigidbody rigidbody in rigidbodies)
            {
                Destroy(rigidbody);
            }

            Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
            foreach (Collider colliderComponent in colliders)
            {
                colliderComponent.enabled = false;
            }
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
                "[ProductBox] Highlight Object cannot be the product box itself or one of its parents. " +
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

        private static void PrepareDisplayModel(GameObject model)
        {
            if (model == null)
            {
                return;
            }

            model.name = $"{model.name} (Rack Display)";

            Rigidbody[] rigidbodies = model.GetComponentsInChildren<Rigidbody>(true);
            foreach (Rigidbody rigidbody in rigidbodies)
            {
                Destroy(rigidbody);
            }

            Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
            foreach (Collider colliderComponent in colliders)
            {
                colliderComponent.enabled = false;
            }
        }

        private static void SetWorldScale(Transform target, Vector3 worldScale)
        {
            Transform parent = target.parent;
            if (parent == null)
            {
                target.localScale = worldScale;
                return;
            }

            Vector3 parentScale = parent.lossyScale;
            target.localScale = new Vector3(
                parentScale.x == 0f ? worldScale.x : worldScale.x / parentScale.x,
                parentScale.y == 0f ? worldScale.y : worldScale.y / parentScale.y,
                parentScale.z == 0f ? worldScale.z : worldScale.z / parentScale.z);
        }
    }
}
