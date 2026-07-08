using UnityEngine;
using UnityEngine.Rendering;

namespace BeybladeShop
{
    public class InteractionHighlight : MonoBehaviour
    {
        [SerializeField] private GameObject _highlightObject;
        [SerializeField] private bool _autoCreateHighlightObject = true;
        [SerializeField] private Color _validColor = new(0.2f, 1f, 0.55f, 0.28f);
        [SerializeField] private Color _blockedColor = new(1f, 0.25f, 0.18f, 0.28f);
        [SerializeField] private Vector3 _padding = new(0.06f, 0.06f, 0.06f);

        private Renderer[] _renderers;
        private Material _runtimeMaterial;
        private bool _isHighlighted;
        private bool _lastCanInteract = true;

        private void Awake()
        {
            if (_highlightObject != null)
            {
                CacheRenderers();
                _highlightObject.SetActive(false);
            }
        }

        public void UseHighlightObject(GameObject highlightObject)
        {
            if (highlightObject == null)
            {
                return;
            }

            _highlightObject = highlightObject;
            CacheRenderers();
            _highlightObject.SetActive(false);
        }

        public void SetHighlighted(bool highlighted, bool canInteract = true)
        {
            EnsureHighlightObject();
            if (_highlightObject == null)
            {
                return;
            }

            if (_isHighlighted == highlighted && (!highlighted || _lastCanInteract == canInteract))
            {
                return;
            }

            _isHighlighted = highlighted;
            _lastCanInteract = canInteract;

            if (highlighted)
            {
                ApplyColor(canInteract ? _validColor : _blockedColor);
            }

            _highlightObject.SetActive(highlighted);
        }

        private void EnsureHighlightObject()
        {
            if (_highlightObject != null || !_autoCreateHighlightObject)
            {
                return;
            }

            GameObject highlight = GameObject.CreatePrimitive(PrimitiveType.Cube);
            highlight.name = "Runtime Interaction Highlight";
            highlight.transform.SetParent(transform, false);
            SetLayerRecursively(highlight, LayerMask.NameToLayer("Ignore Raycast"));

            Collider highlightCollider = highlight.GetComponent<Collider>();
            if (highlightCollider != null)
            {
                Destroy(highlightCollider);
            }

            PositionHighlightFromCollider(highlight.transform);

            Renderer rendererComponent = highlight.GetComponent<Renderer>();
            if (rendererComponent != null)
            {
                _runtimeMaterial = CreateTransparentMaterial(_validColor);
                rendererComponent.sharedMaterial = _runtimeMaterial;
            }

            _highlightObject = highlight;
            CacheRenderers();
            _highlightObject.SetActive(false);
        }

        private void PositionHighlightFromCollider(Transform highlightTransform)
        {
            Collider sourceCollider = GetComponent<Collider>();
            if (sourceCollider is BoxCollider boxCollider)
            {
                highlightTransform.localPosition = boxCollider.center;
                highlightTransform.localRotation = Quaternion.identity;
                highlightTransform.localScale = Vector3.Max(boxCollider.size + _padding, Vector3.one * 0.01f);
                return;
            }

            if (sourceCollider != null)
            {
                Bounds bounds = sourceCollider.bounds;
                Vector3 parentScale = transform.lossyScale;
                highlightTransform.localPosition = transform.InverseTransformPoint(bounds.center);
                highlightTransform.localRotation = Quaternion.identity;
                highlightTransform.localScale = new Vector3(
                    parentScale.x == 0f ? bounds.size.x : bounds.size.x / parentScale.x,
                    parentScale.y == 0f ? bounds.size.y : bounds.size.y / parentScale.y,
                    parentScale.z == 0f ? bounds.size.z : bounds.size.z / parentScale.z) + _padding;
                return;
            }

            highlightTransform.localPosition = Vector3.zero;
            highlightTransform.localRotation = Quaternion.identity;
            highlightTransform.localScale = Vector3.one * 0.35f;
        }

        private void CacheRenderers()
        {
            _renderers = _highlightObject != null
                ? _highlightObject.GetComponentsInChildren<Renderer>(true)
                : System.Array.Empty<Renderer>();
        }

        private void ApplyColor(Color color)
        {
            if (_runtimeMaterial != null)
            {
                SetMaterialColor(_runtimeMaterial, color);
            }

            if (_renderers == null)
            {
                CacheRenderers();
            }

            foreach (Renderer rendererComponent in _renderers)
            {
                if (rendererComponent == null)
                {
                    continue;
                }

                foreach (Material material in rendererComponent.materials)
                {
                    SetMaterialColor(material, color);
                    ConfigureTransparent(material);
                }
            }
        }

        private static Material CreateTransparentMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ??
                            Shader.Find("Unlit/Color") ??
                            Shader.Find("Sprites/Default") ??
                            Shader.Find("Standard");

            Material material = new(shader);
            SetMaterialColor(material, color);
            ConfigureTransparent(material);
            return material;
        }

        private static void SetMaterialColor(Material material, Color color)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        private static void ConfigureTransparent(Material material)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 0f);
            }

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            if (target == null || layer < 0)
            {
                return;
            }

            target.layer = layer;
            foreach (Transform child in target.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }
}
