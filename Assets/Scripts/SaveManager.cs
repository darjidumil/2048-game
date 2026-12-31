using System;
using UnityEngine;

namespace Puzzle2048
{
    /// <summary>
    /// Handles persistent storage for best score and active session state using PlayerPrefs.
    /// </summary>
    public sealed class SaveManager : MonoBehaviour
    {
        private const string BestScoreKey = "Puzzle2048_BestScore";
        private const string BoardStateKey = "Puzzle2048_BoardState";

        public int LoadBestScore()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(BestScoreKey, 0));
        }

        public void SaveBestScore(int bestScore)
        {
            PlayerPrefs.SetInt(BestScoreKey, Mathf.Max(0, bestScore));
            PlayerPrefs.Save();
        }

        public void SaveSession(BoardSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Cells == null)
            {
                return;
            }

            string json = JsonUtility.ToJson(snapshot);
            PlayerPrefs.SetString(BoardStateKey, json);
            PlayerPrefs.Save();
        }

        public bool TryLoadSession(int expectedCellCount, out BoardSnapshot snapshot)
        {
            snapshot = null;
            if (!PlayerPrefs.HasKey(BoardStateKey))
            {
                return false;
            }

            string json = PlayerPrefs.GetString(BoardStateKey, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            try
            {
                BoardSnapshot loaded = JsonUtility.FromJson<BoardSnapshot>(json);
                if (loaded == null || loaded.Cells == null || loaded.Cells.Length != expectedCellCount)
                {
                    return false;
                }

                // Ensure at least one tile exists so an empty snapshot is never loaded.
                bool hasTile = false;
                for (int i = 0; i < loaded.Cells.Length; i++)
                {
                    if (loaded.Cells[i] > 0)
                    {
                        hasTile = true;
                        break;
                    }
                }

                if (!hasTile)
                {
                    return false;
                }

                snapshot = loaded;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to parse saved 2048 session: {ex.Message}");
                return false;
            }
        }

        public void ClearSession()
        {
            if (PlayerPrefs.HasKey(BoardStateKey))
            {
                PlayerPrefs.DeleteKey(BoardStateKey);
                PlayerPrefs.Save();
            }
        }
    }
}
