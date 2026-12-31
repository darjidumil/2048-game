using System;
using UnityEngine;

namespace Puzzle2048
{
    /// <summary>
    /// Tracks current run score and persistent best score.
    /// </summary>
    public sealed class ScoreManager : MonoBehaviour
    {
        [SerializeField] private SaveManager saveManager;

        public int CurrentScore { get; private set; }
        public int BestScore { get; private set; }

        public event Action<int> OnScoreChanged;
        public event Action<int> OnBestScoreChanged;

        public void Initialize()
        {
            if (saveManager == null)
            {
                saveManager = GetComponent<SaveManager>();
            }

            BestScore = saveManager != null ? saveManager.LoadBestScore() : 0;
            CurrentScore = 0;

            OnScoreChanged?.Invoke(CurrentScore);
            OnBestScoreChanged?.Invoke(BestScore);
        }

        public void ResetScore()
        {
            SetScore(0);
        }

        public void AddPoints(int points)
        {
            if (points <= 0)
            {
                return;
            }

            SetScore(CurrentScore + points);
        }

        public void SetScore(int score)
        {
            CurrentScore = Mathf.Max(0, score);
            OnScoreChanged?.Invoke(CurrentScore);

            if (CurrentScore > BestScore)
            {
                BestScore = CurrentScore;
                if (saveManager != null)
                {
                    saveManager.SaveBestScore(BestScore);
                }

                OnBestScoreChanged?.Invoke(BestScore);
            }
        }
    }
}
