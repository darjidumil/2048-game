using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Puzzle2048
{
    /// <summary>
    /// Manages all HUD elements, buttons, score updates, and modal popups (Game Over / Victory).
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        [Header("HUD Displays")]
        [SerializeField] private TextMeshProUGUI scoreValueText;
        [SerializeField] private TextMeshProUGUI bestScoreValueText;
        [SerializeField] private RectTransform scoreCardTransform;

        [Header("Toolbar Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button undoButton;

        [Header("Game Over Popup")]
        [SerializeField] private CanvasGroup gameOverPopup;
        [SerializeField] private RectTransform gameOverPanel;
        [SerializeField] private TextMeshProUGUI gameOverScoreText;
        [SerializeField] private Button gameOverRestartButton;
        [SerializeField] private Button gameOverUndoButton;

        [Header("Victory Popup")]
        [SerializeField] private CanvasGroup victoryPopup;
        [SerializeField] private RectTransform victoryPanel;
        [SerializeField] private TextMeshProUGUI victoryScoreText;
        [SerializeField] private Button victoryContinueButton;
        [SerializeField] private Button victoryRestartButton;

        [Header("Animation")]
        [SerializeField] private float popupFadeDuration = 0.22f;

        private Coroutine _scorePulseRoutine;
        private Coroutine _gameOverFadeRoutine;
        private Coroutine _victoryFadeRoutine;

        public event Action OnNewGameClicked;
        public event Action OnUndoClicked;
        public event Action OnContinueAfterWinClicked;

        private void Awake()
        {
            BindButtons();
            HideAllPopupsImmediate();
        }

        private void OnDestroy()
        {
            UnbindButtons();
        }

        public void UpdateScore(int score)
        {
            if (scoreValueText != null)
            {
                scoreValueText.text = score.ToString();
            }

            if (score > 0 && scoreCardTransform != null && gameObject.activeInHierarchy)
            {
                if (_scorePulseRoutine != null)
                {
                    StopCoroutine(_scorePulseRoutine);
                }

                _scorePulseRoutine = StartCoroutine(PulseTransformRoutine(scoreCardTransform, 1.08f, 0.14f));
            }
        }

        public void UpdateBestScore(int bestScore)
        {
            if (bestScoreValueText != null)
            {
                bestScoreValueText.text = bestScore.ToString();
            }
        }

        public void SetUndoInteractable(bool canUndo)
        {
            if (undoButton != null)
            {
                undoButton.interactable = canUndo;
            }

            if (gameOverUndoButton != null)
            {
                gameOverUndoButton.interactable = canUndo;
            }
        }

        public void ShowGameOver(int finalScore)
        {
            if (gameOverScoreText != null)
            {
                gameOverScoreText.text = $"Final Score: {finalScore}";
            }

            SetPopupVisible(gameOverPopup, gameOverPanel, true, ref _gameOverFadeRoutine);
        }

        public void ShowVictory(int currentScore)
        {
            if (victoryScoreText != null)
            {
                victoryScoreText.text = $"Score: {currentScore}";
            }

            SetPopupVisible(victoryPopup, victoryPanel, true, ref _victoryFadeRoutine);
        }

        public void HideAllPopups()
        {
            SetPopupVisible(gameOverPopup, gameOverPanel, false, ref _gameOverFadeRoutine);
            SetPopupVisible(victoryPopup, victoryPanel, false, ref _victoryFadeRoutine);
        }

        public void HideAllPopupsImmediate()
        {
            SetPopupImmediate(gameOverPopup, false);
            SetPopupImmediate(victoryPopup, false);
        }

        private void BindButtons()
        {
            if (newGameButton != null) newGameButton.onClick.AddListener(HandleNewGame);
            if (undoButton != null) undoButton.onClick.AddListener(HandleUndo);
            if (gameOverRestartButton != null) gameOverRestartButton.onClick.AddListener(HandleNewGame);
            if (gameOverUndoButton != null) gameOverUndoButton.onClick.AddListener(HandleUndo);
            if (victoryContinueButton != null) victoryContinueButton.onClick.AddListener(HandleContinueAfterWin);
            if (victoryRestartButton != null) victoryRestartButton.onClick.AddListener(HandleNewGame);
        }

        private void UnbindButtons()
        {
            if (newGameButton != null) newGameButton.onClick.RemoveListener(HandleNewGame);
            if (undoButton != null) undoButton.onClick.RemoveListener(HandleUndo);
            if (gameOverRestartButton != null) gameOverRestartButton.onClick.RemoveListener(HandleNewGame);
            if (gameOverUndoButton != null) gameOverUndoButton.onClick.RemoveListener(HandleUndo);
            if (victoryContinueButton != null) victoryContinueButton.onClick.RemoveListener(HandleContinueAfterWin);
            if (victoryRestartButton != null) victoryRestartButton.onClick.RemoveListener(HandleNewGame);
        }

        private void HandleNewGame() => OnNewGameClicked?.Invoke();
        private void HandleUndo() => OnUndoClicked?.Invoke();
        private void HandleContinueAfterWin() => OnContinueAfterWinClicked?.Invoke();

        private void SetPopupVisible(
            CanvasGroup group,
            RectTransform panel,
            bool visible,
            ref Coroutine activeRoutine)
        {
            if (group == null)
            {
                return;
            }

            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            if (!gameObject.activeInHierarchy)
            {
                SetPopupImmediate(group, visible);
                return;
            }

            if (visible)
            {
                group.gameObject.SetActive(true);
            }
            else if (!group.gameObject.activeSelf)
            {
                return;
            }

            activeRoutine = StartCoroutine(AnimatePopupRoutine(group, panel, visible));
        }

        private static void SetPopupImmediate(CanvasGroup group, bool visible)
        {
            if (group == null)
            {
                return;
            }

            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.gameObject.SetActive(visible);
        }

        private IEnumerator AnimatePopupRoutine(CanvasGroup group, RectTransform panel, bool show)
        {
            group.interactable = show;
            group.blocksRaycasts = show;

            float startAlpha = group.alpha;
            float targetAlpha = show ? 1f : 0f;
            Vector3 startScale = show ? Vector3.one * 0.92f : Vector3.one;
            Vector3 targetScale = show ? Vector3.one : Vector3.one * 0.95f;

            float elapsed = 0f;
            while (elapsed < popupFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popupFadeDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, eased);
                if (panel != null)
                {
                    panel.localScale = Vector3.Lerp(startScale, targetScale, eased);
                }

                yield return null;
            }

            group.alpha = targetAlpha;
            if (panel != null)
            {
                panel.localScale = Vector3.one;
            }

            if (!show)
            {
                group.gameObject.SetActive(false);
            }
        }

        private IEnumerator PulseTransformRoutine(RectTransform target, float peakScale, float duration)
        {
            float half = duration * 0.5f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                target.localScale = Vector3.Lerp(Vector3.one, Vector3.one * peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                target.localScale = Vector3.Lerp(Vector3.one * peakScale, Vector3.one, t);
                yield return null;
            }

            target.localScale = Vector3.one;
            _scorePulseRoutine = null;
        }
    }
}
