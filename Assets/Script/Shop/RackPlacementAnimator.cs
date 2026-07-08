// RackPlacementAnimator.cs
// Plays a simple rise-and-settle animation for one unit landing in a rack slot.
// The box itself is untouched.

using System.Collections;
using UnityEngine;

namespace BeybladeShop
{
    public class RackPlacementAnimator : MonoBehaviour
    {
        [Header("Animation Timing")]
        [SerializeField] private float _placeDuration = 0.35f;
        [SerializeField] private float _arcHeight = 0.25f;
        [SerializeField] private AnimationCurve _slideCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        public void PlaceOneUnit(GameObject modelPrefab, RackDisplaySlot targetSlot,
                                 System.Action onComplete = null)
        {
            if (modelPrefab == null || targetSlot == null)
            {
                return;
            }

            GameObject model = Instantiate(modelPrefab);
            StartCoroutine(AnimateRoutine(model, targetSlot, model.transform.position, model.transform.rotation, model.transform.lossyScale, onComplete));
        }

        public void PlaceOneUnit(ProductBox sourceBox, RackDisplaySlot targetSlot,
                                 System.Action onComplete = null)
        {
            if (sourceBox == null || targetSlot == null)
            {
                return;
            }

            if (!sourceBox.TryTakeOneUnit(out GameObject model,
                    out Vector3 startPosition,
                    out Quaternion startRotation,
                    out Vector3 startScale))
            {
                return;
            }

            StartCoroutine(AnimateRoutine(model, targetSlot, startPosition, startRotation, startScale, onComplete));
        }

        public void PlaceExistingUnit(GameObject model, RackDisplaySlot targetSlot,
                                      Vector3 startPosition, Quaternion startRotation, Vector3 startScale,
                                      System.Action onComplete = null)
        {
            if (model == null || targetSlot == null)
            {
                return;
            }

            StartCoroutine(AnimateRoutine(model, targetSlot, startPosition, startRotation, startScale, onComplete));
        }

        private IEnumerator AnimateRoutine(GameObject model, RackDisplaySlot targetSlot,
                                           Vector3 startPosition, Quaternion startRotation, Vector3 startScale,
                                           System.Action onComplete)
        {
            Vector3 finalPos = targetSlot.transform.position;
            Quaternion finalRot = targetSlot.transform.rotation;
            Vector3 targetScale = startScale;

            model.transform.SetParent(null, true);
            model.transform.SetPositionAndRotation(startPosition, startRotation);
            SetWorldScale(model.transform, startScale);

            float t = 0f;

            while (t < _placeDuration)
            {
                t += Time.deltaTime;
                float p = _slideCurve.Evaluate(Mathf.Clamp01(t / _placeDuration));

                Vector3 arcOffset = Vector3.up * (Mathf.Sin(p * Mathf.PI) * _arcHeight);
                model.transform.position = Vector3.Lerp(startPosition, finalPos, p) + arcOffset;
                model.transform.rotation = Quaternion.Slerp(startRotation, finalRot, p);
                SetWorldScale(model.transform, Vector3.Lerp(startScale, targetScale, p));
                yield return null;
            }

            // Keep the display in world space. Rack models use non-uniform scale,
            // which can shear or resize a rotated child even after scale compensation.
            model.transform.SetParent(null, true);
            model.transform.SetPositionAndRotation(finalPos, finalRot);
            SetWorldScale(model.transform, targetScale);

            targetSlot.SetOccupied(model);
            onComplete?.Invoke();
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
