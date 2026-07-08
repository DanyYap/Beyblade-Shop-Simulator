using UnityEngine;
using UnityEngine.UI;

namespace BeybladeShop
{
    public enum CrosshairFeedbackState
    {
        Normal,
        Interactable,
        Blocked
    }

    public class CrosshairFeedback : MonoBehaviour
    {
        [SerializeField] private Graphic _crosshairGraphic;
        [SerializeField] private bool _useCurrentGraphicColorAsNormal = true;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _interactableColor = new(0.2f, 1f, 0.55f, 1f);
        [SerializeField] private Color _blockedColor = new(1f, 0.25f, 0.18f, 1f);
        [SerializeField] private float _interactableScale = 1.25f;
        [SerializeField] private float _blockedScale = 1.15f;

        private RectTransform _rectTransform;
        private Vector3 _normalScale = Vector3.one;
        private CrosshairFeedbackState _currentState = CrosshairFeedbackState.Normal;

        private void Awake()
        {
            ResolveReferences();
            CaptureDefaults();
            SetState(CrosshairFeedbackState.Normal, true);
        }

        public void SetState(CrosshairFeedbackState state)
        {
            SetState(state, false);
        }

        private void SetState(CrosshairFeedbackState state, bool force)
        {
            ResolveReferences();
            if (!force && _currentState == state)
            {
                return;
            }

            _currentState = state;

            if (_crosshairGraphic != null)
            {
                _crosshairGraphic.color = state switch
                {
                    CrosshairFeedbackState.Interactable => _interactableColor,
                    CrosshairFeedbackState.Blocked => _blockedColor,
                    _ => _normalColor
                };
            }

            if (_rectTransform != null)
            {
                float scale = state switch
                {
                    CrosshairFeedbackState.Interactable => _interactableScale,
                    CrosshairFeedbackState.Blocked => _blockedScale,
                    _ => 1f
                };

                _rectTransform.localScale = _normalScale * scale;
            }
        }

        public static CrosshairFeedback FindOrCreateInScene()
        {
            CrosshairFeedback[] existingFeedbacks = FindObjectsByType<CrosshairFeedback>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (existingFeedbacks.Length > 0)
            {
                return existingFeedbacks[0];
            }

            Graphic[] graphics = FindObjectsByType<Graphic>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (Graphic graphic in graphics)
            {
                if (graphic == null || !IsLikelyCrosshairName(graphic.name))
                {
                    continue;
                }

                CrosshairFeedback feedback = graphic.GetComponent<CrosshairFeedback>();
                if (feedback == null)
                {
                    feedback = graphic.gameObject.AddComponent<CrosshairFeedback>();
                }

                feedback._crosshairGraphic = graphic;
                return feedback;
            }

            return null;
        }

        private void ResolveReferences()
        {
            if (_crosshairGraphic == null)
            {
                _crosshairGraphic = GetComponent<Graphic>();
            }

            if (_crosshairGraphic == null)
            {
                _crosshairGraphic = GetComponentInChildren<Graphic>(true);
            }

            if (_rectTransform == null)
            {
                _rectTransform = _crosshairGraphic != null
                    ? _crosshairGraphic.rectTransform
                    : transform as RectTransform;
            }
        }

        private void CaptureDefaults()
        {
            if (_crosshairGraphic != null && _useCurrentGraphicColorAsNormal)
            {
                _normalColor = _crosshairGraphic.color;
            }

            if (_rectTransform != null)
            {
                _normalScale = _rectTransform.localScale;
            }
        }

        private static bool IsLikelyCrosshairName(string objectName)
        {
            string lowerName = objectName.ToLowerInvariant();
            return lowerName.Contains("crosshair") ||
                   lowerName.Contains("cross hair") ||
                   lowerName.Contains("reticle") ||
                   lowerName.Contains("center dot") ||
                   lowerName == "dot";
        }
    }
}
