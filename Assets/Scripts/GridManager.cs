using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Puzzle2048
{
    /// <summary>
    /// Owns the 4x4 grid model, background cells, and active Tile instances.
    /// Synchronizes pure board transitions with smooth UI animations.
    /// </summary>
    public sealed class GridManager : MonoBehaviour
    {
        [Header("Grid Layout")]
        [SerializeField] private int gridSize = BoardModel.DefaultSize;
        [SerializeField] private float cellSize = 148f;
        [SerializeField] private float cellSpacing = 16f;
        [SerializeField] private float boardPadding = 16f;

        [Header("Prefabs & Containers")]
        [SerializeField] private RectTransform boardRect;
        [SerializeField] private RectTransform cellsContainer;
        [SerializeField] private RectTransform tilesContainer;
        [SerializeField] private Tile tilePrefab;
        [SerializeField] private Sprite roundedSquareSprite;

        private BoardModel _board;
        private Tile[,] _visualGrid;
        private readonly List<Tile> _allVisualTiles = new List<Tile>();
        private bool _backgroundBuilt;

        public BoardModel Board => _board;
        public int GridSize => gridSize;

        private void Awake()
        {
            EnsureInitialized();
        }

        // Clears the grid and spawns two starting tiles.
        public void StartNewGame()
        {
            EnsureInitialized();
            ClearVisualTiles();
            _board.Clear();

            SpawnTileAnimated();
            SpawnTileAnimated();
        }

        /// <summary>
        /// Restores a previously saved or undone board layout without animations.
        /// </summary>
        public void RestoreBoard(int[] flatCells)
        {
            EnsureInitialized();
            ClearVisualTiles();
            _board.LoadFlat(flatCells);

            for (int r = 0; r < gridSize; r++)
            {
                for (int c = 0; c < gridSize; c++)
                {
                    int val = _board.GetValue(r, c);
                    if (val > 0)
                    {
                        CreateVisualTile(val, new GridCoord(r, c), animateSpawn: false);
                    }
                }
            }
        }

        /// <summary>
        /// Attempts a slide-and-merge move in the requested direction.
        /// Spawns one new tile if the board state changed.
        /// </summary>
        public MoveResult TryMove(MoveDirection direction)
        {
            EnsureInitialized();

            // Snap any in-progress animation before reading/moving so rapid keystrokes never desync.
            CompleteAllTileAnimations();

            MoveResult result = _board.Move(direction);
            if (!result.Moved)
            {
                return result;
            }

            ApplyTransitionsToVisualGrid(result.Transitions);
            SpawnTileAnimated();
            return result;
        }

        public bool CanMove()
        {
            EnsureInitialized();
            return _board.CanMove();
        }

        public bool HasReachedTarget(int targetValue = BoardModel.WinValue)
        {
            EnsureInitialized();
            return _board.ContainsValue(targetValue);
        }

        public int[] ExportBoardCells()
        {
            EnsureInitialized();
            return _board.ToFlatArray();
        }

        /// <summary>
        /// Computes the centered UI anchored position for a given (row, col) coordinate.
        /// </summary>
        public Vector2 GetCellAnchoredPosition(GridCoord coord)
        {
            float step = cellSize + cellSpacing;
            float halfSpan = (gridSize - 1) * 0.5f;
            float x = (coord.Col - halfSpan) * step;
            float y = (halfSpan - coord.Row) * step;
            return new Vector2(x, y);
        }

        private void EnsureInitialized()
        {
            if (_board == null)
            {
                _board = new BoardModel(gridSize);
                _visualGrid = new Tile[gridSize, gridSize];
            }

            if (!_backgroundBuilt)
            {
                BuildBoardBackgroundCells();
            }
        }

        private void BuildBoardBackgroundCells()
        {
            _backgroundBuilt = true;

            if (boardRect != null)
            {
                float totalBoardSize = gridSize * cellSize + (gridSize - 1) * cellSpacing + boardPadding * 2f;
                boardRect.sizeDelta = new Vector2(totalBoardSize, totalBoardSize);
            }

            if (cellsContainer == null)
            {
                return;
            }

            // Keep pre-placed cells if the scene already has them.
            if (cellsContainer.childCount == gridSize * gridSize)
            {
                return;
            }

            for (int i = cellsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(cellsContainer.GetChild(i).gameObject);
            }

            for (int r = 0; r < gridSize; r++)
            {
                for (int c = 0; c < gridSize; c++)
                {
                    var cellGo = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image));
                    cellGo.transform.SetParent(cellsContainer, false);

                    RectTransform cellRt = cellGo.GetComponent<RectTransform>();
                    cellRt.anchorMin = new Vector2(0.5f, 0.5f);
                    cellRt.anchorMax = new Vector2(0.5f, 0.5f);
                    cellRt.pivot = new Vector2(0.5f, 0.5f);
                    cellRt.sizeDelta = new Vector2(cellSize, cellSize);
                    cellRt.anchoredPosition = GetCellAnchoredPosition(new GridCoord(r, c));

                    Image cellImg = cellGo.GetComponent<Image>();
                    cellImg.sprite = roundedSquareSprite;
                    cellImg.type = roundedSquareSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                    cellImg.color = TileStylePalette.EmptyCellBackground;
                    cellImg.raycastTarget = false;
                }
            }
        }

        private void ApplyTransitionsToVisualGrid(List<TileTransition> transitions)
        {
            var nextVisualGrid = new Tile[gridSize, gridSize];

            foreach (TileTransition transition in transitions)
            {
                Tile tile = _visualGrid[transition.From.Row, transition.From.Col];
                if (tile == null)
                {
                    tile = CreateVisualTile(transition.SourceValue, transition.From, animateSpawn: false);
                }

                Vector2 targetPos = GetCellAnchoredPosition(transition.To);
                tile.MoveTo(
                    transition.To,
                    targetPos,
                    transition.IsMergedSurvivor,
                    transition.ResultingValue,
                    transition.IsMergedConsumed);

                if (transition.IsMergedConsumed)
                {
                    _allVisualTiles.Remove(tile);
                }
                else
                {
                    nextVisualGrid[transition.To.Row, transition.To.Col] = tile;
                }
            }

            _visualGrid = nextVisualGrid;
        }

        private void SpawnTileAnimated()
        {
            GridCoord? coord = _board.SpawnRandomTile(out int value);
            if (coord.HasValue)
            {
                CreateVisualTile(value, coord.Value, animateSpawn: true);
            }
        }

        private Tile CreateVisualTile(int value, GridCoord coord, bool animateSpawn)
        {
            if (tilePrefab == null || tilesContainer == null)
            {
                return null;
            }

            Tile tile = Instantiate(tilePrefab, tilesContainer);
            tile.name = $"Tile_{value}_{coord.Row}_{coord.Col}";
            tile.Initialize(value, coord, GetCellAnchoredPosition(coord), cellSize);

            if (animateSpawn)
            {
                tile.PlaySpawnAnimation();
            }

            _visualGrid[coord.Row, coord.Col] = tile;
            _allVisualTiles.Add(tile);
            return tile;
        }

        private void CompleteAllTileAnimations()
        {
            for (int i = _allVisualTiles.Count - 1; i >= 0; i--)
            {
                Tile tile = _allVisualTiles[i];
                if (tile == null)
                {
                    _allVisualTiles.RemoveAt(i);
                    continue;
                }

                tile.CompleteAnimationImmediately();
            }
        }

        private void ClearVisualTiles()
        {
            for (int i = _allVisualTiles.Count - 1; i >= 0; i--)
            {
                if (_allVisualTiles[i] != null)
                {
                    Destroy(_allVisualTiles[i].gameObject);
                }
            }

            _allVisualTiles.Clear();

            if (_visualGrid != null)
            {
                System.Array.Clear(_visualGrid, 0, _visualGrid.Length);
            }
        }
    }
}
