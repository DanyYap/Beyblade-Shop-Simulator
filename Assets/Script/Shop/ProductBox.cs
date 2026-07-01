// ProductBox.cs
// Holds a depleting stack of one product. Each placement removes 1 unit.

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

        /// <summary>
        /// Removes exactly ONE unit from the box and registers it as sellable shelf stock.
        /// Returns false if the box was already empty.
        /// </summary>
        public bool TryTakeOneUnit()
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

        public bool TryTakeOneUnit(out GameObject modelPrefab)
        {
            modelPrefab = displayModelPrefab;
            return TryTakeOneUnit();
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
            }
            else if (source != null)
            {
                model = Instantiate(source.gameObject);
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

        private Transform ResolveDisplaySource()
        {
            if (_displayModelSource != null)
            {
                return _displayModelSource;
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
    }
}
