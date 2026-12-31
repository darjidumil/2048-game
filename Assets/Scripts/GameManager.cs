using System.Collections.Generic;
using UnityEngine;

namespace Puzzle2048
{
    /// <summary>
    /// Orchestrates overall game flow, connecting Grid, Input, Score, UI, and Save subsystems.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        private const int MaxUndoHistory = 20;

        [Header("Core Managers")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private InputManager inputManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private SaveManager saveManager;

        [Header("Session Options")]
        [SerializeField] private bool restoreSavedSessionOnStart = true;

        private readonly List<BoardSnapshot> _undoHistory = new List<BoardSnapshot>();
        private bool _hasWon;
        private bool _continueAfterWin;
        private bool _isGameOver;

        private void Awake()
        {
            ResolveMissingManagers();
        }

        private void OnEnable()
        {
            if (inputManager != null)
            {
                inputManager.OnMoveInput += HandleMoveInput;
                inputManager.OnUndoInput += UndoLastMove;
            }

            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged += HandleScoreChanged;
                scoreManager.OnBestScoreChanged += HandleBestScoreChanged;
            }

            if (uiManager != null)
            {
                uiManager.OnNewGameClicked += StartNewGame;
                uiManager.OnUndoClicked += UndoLastMove;
                uiManager.OnContinueAfterWinClicked += ContinuePlayingAfterWin;
            }
        }

        private void OnDisable()
        {
            if (inputManager != null)
            {
                inputManager.OnMoveInput -= HandleMoveInput;
                inputManager.OnUndoInput -= UndoLastMove;
            }

            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged -= HandleScoreChanged;
                scoreManager.OnBestScoreChanged -= HandleBestScoreChanged;
            }

            if (uiManager != null)
            {
                uiManager.OnNewGameClicked -= StartNewGame;
                uiManager.OnUndoClicked -= UndoLastMove;
                uiManager.OnContinueAfterWinClicked -= ContinuePlayingAfterWin;
            }
        }

        private void Start()
        {
            scoreManager.Initialize();

            int expectedCells = gridManager.GridSize * gridManager.GridSize;
            if (restoreSavedSessionOnStart &&
                saveManager != null &&
                saveManager.TryLoadSession(expectedCells, out BoardSnapshot saved))
            {
                RestoreFromSnapshot(saved);
            }
            else
            {
                StartNewGame();
            }
        }

        public void StartNewGame()
        {
            _undoHistory.Clear();
            _hasWon = false;
            _continueAfterWin = false;
            _isGameOver = false;

            scoreManager.ResetScore();
            gridManager.StartNewGame();
            uiManager.HideAllPopups();
            uiManager.SetUndoInteractable(false);

            if (inputManager != null)
            {
                inputManager.InputEnabled = true;
            }

            PersistCurrentSession();
        }

        public void UndoLastMove()
        {
            if (_undoHistory.Count == 0)
            {
                return;
            }

            // Allow undoing even if a Game Over or Victory popup was just shown.
            int lastIndex = _undoHistory.Count - 1;
            BoardSnapshot previous = _undoHistory[lastIndex];
            _undoHistory.RemoveAt(lastIndex);

            RestoreFromSnapshot(previous);
        }

        public void ContinuePlayingAfterWin()
        {
            _continueAfterWin = true;
            uiManager.HideAllPopups();

            if (!gridManager.CanMove())
            {
                _isGameOver = true;
                if (inputManager != null)
                {
                    inputManager.InputEnabled = false;
                }

                uiManager.ShowGameOver(scoreManager.CurrentScore);
                PersistCurrentSession();
                return;
            }

            if (inputManager != null)
            {
                inputManager.InputEnabled = true;
            }

            PersistCurrentSession();
        }

        public void SubmitMove(MoveDirection direction)
        {
            HandleMoveInput(direction);
        }

        private void HandleMoveInput(MoveDirection direction)
        {
            if (_isGameOver)
            {
                return;
            }

            // Capture board state before attempting a move so valid moves can be undone.
            BoardSnapshot preMoveSnapshot = CreateSnapshot();
            MoveResult result = gridManager.TryMove(direction);

            if (!result.Moved)
            {
                return;
            }

            PushUndoSnapshot(preMoveSnapshot);
            scoreManager.AddPoints(result.PointsEarned);
            uiManager.SetUndoInteractable(_undoHistory.Count > 0);

            if (!_hasWon && !_continueAfterWin && (result.ReachedTargetTile || gridManager.HasReachedTarget()))
            {
                _hasWon = true;
                if (inputManager != null)
                {
                    inputManager.InputEnabled = false;
                }

                uiManager.ShowVictory(scoreManager.CurrentScore);
                PersistCurrentSession();
                return;
            }

            if (!gridManager.CanMove())
            {
                _isGameOver = true;
                if (inputManager != null)
                {
                    inputManager.InputEnabled = false;
                }

                uiManager.ShowGameOver(scoreManager.CurrentScore);
            }

            PersistCurrentSession();
        }

        private void RestoreFromSnapshot(BoardSnapshot snapshot)
        {
            _hasWon = snapshot.HasWon;
            _continueAfterWin = snapshot.ContinueAfterWin;
            _isGameOver = false;

            gridManager.RestoreBoard(snapshot.Cells);
            scoreManager.SetScore(snapshot.Score);
            uiManager.HideAllPopups();
            uiManager.SetUndoInteractable(_undoHistory.Count > 0);

            if (!gridManager.CanMove())
            {
                _isGameOver = true;
                if (inputManager != null)
                {
                    inputManager.InputEnabled = false;
                }

                uiManager.ShowGameOver(scoreManager.CurrentScore);
            }
            else if (inputManager != null)
            {
                inputManager.InputEnabled = true;
            }

            PersistCurrentSession();
        }

        private BoardSnapshot CreateSnapshot()
        {
            return new BoardSnapshot
            {
                Cells = gridManager.ExportBoardCells(),
                Score = scoreManager.CurrentScore,
                HasWon = _hasWon,
                ContinueAfterWin = _continueAfterWin
            };
        }

        private void PushUndoSnapshot(BoardSnapshot snapshot)
        {
            if (_undoHistory.Count >= MaxUndoHistory)
            {
                _undoHistory.RemoveAt(0);
            }

            _undoHistory.Add(snapshot);
        }

        private void PersistCurrentSession()
        {
            if (saveManager != null)
            {
                saveManager.SaveSession(CreateSnapshot());
            }
        }

        private void HandleScoreChanged(int score)
        {
            uiManager.UpdateScore(score);
        }

        private void HandleBestScoreChanged(int bestScore)
        {
            uiManager.UpdateBestScore(bestScore);
        }

        private void ResolveMissingManagers()
        {
            if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();
            if (inputManager == null) inputManager = FindFirstObjectByType<InputManager>();
            if (scoreManager == null) scoreManager = FindFirstObjectByType<ScoreManager>();
            if (uiManager == null) uiManager = FindFirstObjectByType<UIManager>();
            if (saveManager == null) saveManager = FindFirstObjectByType<SaveManager>();
        }
    }
}
