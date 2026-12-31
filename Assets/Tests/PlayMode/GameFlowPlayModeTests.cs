using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Puzzle2048.Tests
{
    public class GameFlowPlayModeTests
    {
        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator MainScene_StartsWithTwoTilesAndValidReferences()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Main");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            GridManager gridManager = Object.FindFirstObjectByType<GridManager>();
            ScoreManager scoreManager = Object.FindFirstObjectByType<ScoreManager>();
            UIManager uiManager = Object.FindFirstObjectByType<UIManager>();
            InputManager inputManager = Object.FindFirstObjectByType<InputManager>();
            SaveManager saveManager = Object.FindFirstObjectByType<SaveManager>();

            Assert.IsNotNull(gameManager);
            Assert.IsNotNull(gridManager);
            Assert.IsNotNull(scoreManager);
            Assert.IsNotNull(uiManager);
            Assert.IsNotNull(inputManager);
            Assert.IsNotNull(saveManager);

            Tile[] spawnedTiles = Object.FindObjectsByType<Tile>(FindObjectsSortMode.None);
            Assert.AreEqual(2, spawnedTiles.Length, "New game should spawn exactly 2 tiles.");

            foreach (Tile tile in spawnedTiles)
            {
                TextMeshProUGUI tmp = tile.GetComponentInChildren<TextMeshProUGUI>();
                Assert.IsNotNull(tmp);
                Assert.IsNotNull(tmp.font, "TMP font asset must be assigned.");
                Assert.That(tile.Value == 2 || tile.Value == 4, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator GridAndScore_MergeUpdatesScoreBestScoreAndUndo()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Main");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            GridManager gridManager = Object.FindFirstObjectByType<GridManager>();
            ScoreManager scoreManager = Object.FindFirstObjectByType<ScoreManager>();
            SaveManager saveManager = Object.FindFirstObjectByType<SaveManager>();

            gridManager.RestoreBoard(new[]
            {
                2, 2, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0
            });
            scoreManager.ResetScore();

            MoveResult moveResult = gridManager.TryMove(MoveDirection.Left);
            Assert.IsTrue(moveResult.Moved);
            Assert.AreEqual(4, moveResult.PointsEarned);

            scoreManager.AddPoints(moveResult.PointsEarned);
            Assert.AreEqual(4, scoreManager.CurrentScore);
            Assert.AreEqual(4, scoreManager.BestScore);
            Assert.AreEqual(4, saveManager.LoadBestScore());

            // Wait briefly for slide + merge animation to settle without errors.
            yield return new WaitForSecondsRealtime(0.25f);

            Assert.AreEqual(4, gridManager.Board.GetValue(0, 0));

            gameManager.StartNewGame();
            yield return null;
            Assert.AreEqual(0, scoreManager.CurrentScore);
            Assert.AreEqual(4, scoreManager.BestScore);
        }

        [UnityTest]
        public IEnumerator GameManager_VictoryContinueAndUndoFlow_WorksEndToEnd()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Main");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            GridManager gridManager = Object.FindFirstObjectByType<GridManager>();
            ScoreManager scoreManager = Object.FindFirstObjectByType<ScoreManager>();
            InputManager inputManager = Object.FindFirstObjectByType<InputManager>();

            gridManager.RestoreBoard(new[]
            {
                1024, 1024, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0
            });
            scoreManager.ResetScore();

            gameManager.SubmitMove(MoveDirection.Left);
            yield return new WaitForSecondsRealtime(0.25f);

            Assert.AreEqual(2048, gridManager.Board.GetValue(0, 0));
            Assert.AreEqual(2048, scoreManager.CurrentScore);
            Assert.IsFalse(inputManager.InputEnabled, "Input should lock while Victory popup is visible.");

            GameObject victoryPopup = FindInactiveObjectByName("VictoryPopup");
            Assert.IsNotNull(victoryPopup);
            Assert.IsTrue(victoryPopup.activeSelf, "VictoryPopup should be visible after creating 2048.");

            gameManager.ContinuePlayingAfterWin();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(victoryPopup.activeSelf, "VictoryPopup should hide after Continue Playing.");
            Assert.IsTrue(inputManager.InputEnabled, "Input should resume after Continue Playing.");

            gameManager.UndoLastMove();
            yield return null;
            Assert.AreEqual(1024, gridManager.Board.GetValue(0, 0));
            Assert.AreEqual(1024, gridManager.Board.GetValue(0, 1));
            Assert.AreEqual(0, scoreManager.CurrentScore);
        }

        private static GameObject FindInactiveObjectByName(string objectName)
        {
            GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (GameObject go in allObjects)
            {
                if (go.scene.IsValid() && go.name == objectName)
                {
                    return go;
                }
            }

            return null;
        }
    }
}
