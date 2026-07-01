// Dustbin.cs
// Attach to a trash can / dustbin GameObject with a trigger collider.
// Player walks up holding an empty box, presses E, box is destroyed.

using UnityEngine;

namespace BeybladeShop
{
    [RequireComponent(typeof(Collider))]
    public class Dustbin : MonoBehaviour
    {
        [SerializeField] private GameObject _highlightObject;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            ValidateHighlightObject();
        }

        /// <summary>Returns true if the box was discarded (must be empty).</summary>
        public bool TryDiscard(ProductBox box)
        {
            if (box == null) return false;

            if (!box.IsEmpty)
            {
                Debug.Log("[Dustbin] Box still has items in it — can't throw it away yet.");
                return false;
            }

            Debug.Log($"[Dustbin] Discarded empty box ({box.DisplayName}).");
            Destroy(box.gameObject);
            return true;
        }

        public void SetHighlight(bool on)
        {
            if (!IsHighlightObjectSafe())
            {
                return;
            }

            _highlightObject.SetActive(on);
        }

        private void ValidateHighlightObject()
        {
            if (_highlightObject == null || IsHighlightObjectSafe())
            {
                return;
            }

            Debug.LogWarning(
                "[Dustbin] Highlight Object cannot be the dustbin itself or one of its parents. " +
                "Assign a separate child used only for the highlight effect.",
                this);
            _highlightObject = null;
        }

        private bool IsHighlightObjectSafe()
        {
            return _highlightObject != null && !transform.IsChildOf(_highlightObject.transform);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<ProductBox>(out _)) SetHighlight(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<ProductBox>(out _)) SetHighlight(false);
        }
    }
}
