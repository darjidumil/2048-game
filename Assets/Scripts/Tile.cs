using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Puzzle2048
{
    /// <summary>
    /// Controls an individual visual tile on the UI board, including styling and smooth animations.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class Tile : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image shadowImage;
        [SerializeField] private TextMeshProUGUI valueText;

        [Header("Animation Durations")]
        [SerializeField] private float moveDuration = 0.10f;
        [SerializeField] private float spawnDuration = 0.12f;
        [SerializeField] private float mergeDuration = 0.14f;
        [SerializeField] private float mergePeakScale = 1.16f;

        private RectTransform _rectTransform;
        private Coroutine _activeCoroutine;
        private Vector2 _targetAnchoredPosition;
        private int _pendingMergeValue;
        private bool _destroyOnComplete;

        public int Value { get; private set; }
        public GridCoord Coordinate { get; private set; }
        public bool IsAnimating => _activeCoroutine != null;

        private RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = GetComponent<RectTransform>();
                }

                return _rectTransform;
            }
        }

        private void Awake()
        {
            CacheReferencesIfNeeded();
        }

        public void Initialize(int value, GridCoord coord, Vector2 anchoredPosition, float size)
        {
            CacheReferencesIfNeeded();
            StopActiveAnimation();

            Coordinate = coord;
            _targetAnchoredPosition = anchoredPosition;

            RectTransform.sizeDelta = new Vector2(size, size);
            RectTransform.anchoredPosition = anchoredPosition;
            RectTransform.localScale = Vector3.one;

            ApplyValue(value);
        }

        public void SetValue(int value)
        {
            CacheReferencesIfNeeded();
            ApplyValue(value);
        }

        public void PlaySpawnAnimation()
        {
            StopActiveAnimation();
            RectTransform.localScale = Vector3.zero;
            _activeCoroutine = StartCoroutine(AnimateScaleRoutine(0f, 1f, spawnDuration));
        }

        /// <summary>
        /// Smoothly slides the tile to its destination cell, optionally triggering a merge pop or consuming it.
        /// </summary>
        public void MoveTo(
            GridCoord destination,
            Vector2 targetPosition,
            bool isMergedSurvivor,
            int mergedValue,
            bool destroyAfterMove)
        {
            StopActiveAnimation();

            Coordinate = destination;
            _targetAnchoredPosition = targetPosition;
            _pendingMergeValue = isMergedSurvivor ? mergedValue : 0;
            _destroyOnComplete = destroyAfterMove;

            if (destroyAfterMove)
            {
                // Consumed tiles render beneath the surviving tile during slide overlap.
                transform.SetAsFirstSibling();
            }
            else if (isMergedSurvivor)
            {
                transform.SetAsLastSibling();
            }

            _activeCoroutine = StartCoroutine(
                AnimateMoveRoutine(RectTransform.anchoredPosition, targetPosition, isMergedSurvivor, mergedValue, destroyAfterMove));
        }

        // Immediately finishes any running tween so rapid keystrokes stay in sync with the grid.
        public void CompleteAnimationImmediately()
        {
            if (_activeCoroutine == null)
            {
                return;
            }

            StopCoroutine(_activeCoroutine);
            _activeCoroutine = null;

            if (_destroyOnComplete)
            {
                Destroy(gameObject);
                return;
            }

            RectTransform.anchoredPosition = _targetAnchoredPosition;
            RectTransform.localScale = Vector3.one;

            if (_pendingMergeValue > 0)
            {
                ApplyValue(_pendingMergeValue);
                _pendingMergeValue = 0;
            }
        }

        private void ApplyValue(int value)
        {
            Value = value;
            TileStyle style = TileStylePalette.GetStyle(value);

            if (backgroundImage != null)
            {
                backgroundImage.color = style.BackgroundColor;
            }

            if (shadowImage != null)
            {
                shadowImage.color = new Color(0f, 0f, 0f, value >= 2048 ? 0.22f : 0.12f);
            }

            if (valueText != null)
            {
                valueText.text = value.ToString();
                valueText.color = style.TextColor;
                valueText.fontSize = style.FontSize;
            }
        }

        private IEnumerator AnimateMoveRoutine(
            Vector2 startPos,
            Vector2 endPos,
            bool isMergedSurvivor,
            int mergedValue,
            bool destroyAfterMove)
        {
            float elapsed = 0f;
            while (elapsed < moveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / moveDuration);
                float eased = EaseOutCubic(t);
                RectTransform.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, eased);
                yield return null;
            }

            RectTransform.anchoredPosition = endPos;

            if (destroyAfterMove)
            {
                _activeCoroutine = null;
                Destroy(gameObject);
                yield break;
            }

            if (isMergedSurvivor)
            {
                ApplyValue(mergedValue);
                _pendingMergeValue = 0;

                float halfDuration = mergeDuration * 0.5f;
                yield return AnimateScaleSegment(1f, mergePeakScale, halfDuration);
                yield return AnimateScaleSegment(mergePeakScale, 1f, halfDuration);
            }

            RectTransform.localScale = Vector3.one;
            _activeCoroutine = null;
        }

        private IEnumerator AnimateScaleRoutine(float fromScale, float toScale, float duration)
        {
            yield return AnimateScaleSegment(fromScale, toScale, duration);
            RectTransform.localScale = Vector3.one * toScale;
            _activeCoroutine = null;
        }

        private IEnumerator AnimateScaleSegment(float fromScale, float toScale, float duration)
        {
            if (duration <= 0f)
            {
                RectTransform.localScale = Vector3.one * toScale;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.LerpUnclamped(fromScale, toScale, EaseOutCubic(t));
                RectTransform.localScale = Vector3.one * scale;
                yield return null;
            }
        }

        private void StopActiveAnimation()
        {
            if (_activeCoroutine != null)
            {
                StopCoroutine(_activeCoroutine);
                _activeCoroutine = null;
            }
        }

        private void CacheReferencesIfNeeded()
        {
            if (backgroundImage == null)
            {
                backgroundImage = GetComponent<Image>();
            }

            if (valueText == null)
            {
                valueText = GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - (inv * inv * inv);
        }
    }
}
