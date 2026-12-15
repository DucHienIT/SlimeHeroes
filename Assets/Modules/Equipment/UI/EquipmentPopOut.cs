using System.Collections;
using UnityEngine;

namespace Imba.Equipment.UI
{
    /// <summary>Popup entrance animation (no DOTween dependency).
    /// inplace = scale bounce; otherwise slides up from below the screen with a small overshoot.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class EquipmentPopOut : MonoBehaviour
    {
        [SerializeField] private bool playEnable = false;
        public float delay;
        public bool inplace;
        public float threshold = 1.2f;
        public float height = 9f;

        private RectTransform _rect;
        private Vector2 _restPos;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _restPos = _rect.anchoredPosition;
            if (inplace) transform.localScale = Vector3.zero;
        }

        private void OnEnable()
        {
            if (playEnable) PlayShowAnim();
        }

        public void PlayShowAnim()
        {
            StopAllCoroutines();
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            if (inplace) transform.localScale = Vector3.zero;
            else _rect.anchoredPosition = new Vector2(_restPos.x, -Screen.height * 1.5f);

            if (delay > 0) yield return new WaitForSecondsRealtime(delay);

            if (inplace)
            {
                Vector3 peak = Vector3.one * threshold;
                yield return Tween(t => transform.localScale = Vector3.LerpUnclamped(Vector3.one / threshold, peak, t), 0.5f);
                yield return Tween(t => transform.localScale = Vector3.LerpUnclamped(peak, Vector3.one, t), 0.5f);
            }
            else
            {
                float startY = _rect.anchoredPosition.y;
                float overshootY = _restPos.y + Screen.height / height;
                yield return Tween(t => SetY(Mathf.LerpUnclamped(startY, overshootY, t)), 0.4f);
                yield return Tween(t => SetY(Mathf.LerpUnclamped(overshootY, _restPos.y, t)), 0.3f);
            }
        }

        private void SetY(float y) => _rect.anchoredPosition = new Vector2(_restPos.x, y);

        private static IEnumerator Tween(System.Action<float> apply, float duration)
        {
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = time / duration;
                apply(1f - (1f - t) * (1f - t)); // ease-out quad
                yield return null;
            }
            apply(1f);
        }
    }
}
