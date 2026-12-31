using System;
using System.Collections.Generic;

namespace Puzzle2048
{
    /// <summary>
    /// Cardinal slide directions on the 4x4 board.
    /// </summary>
    public enum MoveDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>
    /// Grid coordinate using row-major indexing where (0, 0) is top-left.
    /// </summary>
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public int Row { get; }
        public int Col { get; }

        public GridCoord(int row, int col)
        {
            Row = row;
            Col = col;
        }

        public bool Equals(GridCoord other) => Row == other.Row && Col == other.Col;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => (Row * 397) ^ Col;
        public static bool operator ==(GridCoord left, GridCoord right) => left.Equals(right);
        public static bool operator !=(GridCoord left, GridCoord right) => !left.Equals(right);
        public override string ToString() => $"({Row}, {Col})";
    }

    /// <summary>
    /// Describes a single visual tile transition produced by a board move.
    /// </summary>
    public readonly struct TileTransition
    {
        public GridCoord From { get; }
        public GridCoord To { get; }
        public int SourceValue { get; }
        public int ResultingValue { get; }
        public bool IsMergedSurvivor { get; }
        public bool IsMergedConsumed { get; }

        public TileTransition(
            GridCoord from,
            GridCoord to,
            int sourceValue,
            int resultingValue,
            bool isMergedSurvivor,
            bool isMergedConsumed)
        {
            From = from;
            To = to;
            SourceValue = sourceValue;
            ResultingValue = resultingValue;
            IsMergedSurvivor = isMergedSurvivor;
            IsMergedConsumed = isMergedConsumed;
        }
    }

    /// <summary>
    /// Outcome of executing a move on <see cref="BoardModel"/>.
    /// </summary>
    public sealed class MoveResult
    {
        public bool Moved { get; set; }
        public int PointsEarned { get; set; }
        public bool ReachedTargetTile { get; set; }
        public List<TileTransition> Transitions { get; } = new List<TileTransition>();
    }

    /// <summary>
    /// Immutable snapshot used for undo history and session serialization.
    /// </summary>
    [Serializable]
    public sealed class BoardSnapshot
    {
        public int[] Cells;
        public int Score;
        public bool HasWon;
        public bool ContinueAfterWin;

        public BoardSnapshot Clone()
        {
            int[] copy = Cells != null ? (int[])Cells.Clone() : Array.Empty<int>();
            return new BoardSnapshot
            {
                Cells = copy,
                Score = Score,
                HasWon = HasWon,
                ContinueAfterWin = ContinueAfterWin
            };
        }
    }

    /// <summary>
    /// Pure C# representation of the 4x4 2048 game board and rules.
    /// Keeps all movement, merging, win detection, and game-over checks deterministic and testable.
    /// </summary>
    public sealed class BoardModel
    {
        public const int DefaultSize = 4;
        public const int WinValue = 2048;

        private readonly int[,] _grid;
        private readonly Random _rng;

        public int Size { get; }

        public BoardModel(int size = DefaultSize, Random rng = null)
        {
            if (size < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "Grid size must be at least 2.");
            }

            Size = size;
            _grid = new int[size, size];
            _rng = rng ?? new Random();
        }

        public int GetValue(int row, int col)
        {
            ValidateBounds(row, col);
            return _grid[row, col];
        }

        public void SetValue(int row, int col, int value)
        {
            ValidateBounds(row, col);
            _grid[row, col] = value;
        }

        public void Clear()
        {
            Array.Clear(_grid, 0, _grid.Length);
        }

        /// <summary>
        /// Loads a flat row-major array of length Size * Size into the board.
        /// </summary>
        public void LoadFlat(int[] cells)
        {
            if (cells == null || cells.Length != Size * Size)
            {
                throw new ArgumentException($"Expected {Size * Size} cells.", nameof(cells));
            }

            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _grid[r, c] = cells[r * Size + c];
                }
            }
        }

        public int[] ToFlatArray()
        {
            int[] flat = new int[Size * Size];
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    flat[r * Size + c] = _grid[r, c];
                }
            }

            return flat;
        }

        /// <summary>
        /// Spawns a new tile (90% chance of 2, 10% chance of 4) in a random empty cell.
        /// Returns null if the board is full.
        /// </summary>
        public GridCoord? SpawnRandomTile(out int spawnedValue)
        {
            List<GridCoord> emptyCells = GetEmptyCells();
            if (emptyCells.Count == 0)
            {
                spawnedValue = 0;
                return null;
            }

            GridCoord chosen = emptyCells[_rng.Next(emptyCells.Count)];
            spawnedValue = _rng.NextDouble() < 0.9 ? 2 : 4;
            _grid[chosen.Row, chosen.Col] = spawnedValue;
            return chosen;
        }

        public List<GridCoord> GetEmptyCells()
        {
            var empty = new List<GridCoord>(Size * Size);
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_grid[r, c] == 0)
                    {
                        empty.Add(new GridCoord(r, c));
                    }
                }
            }

            return empty;
        }

        /// <summary>
        /// Executes a slide-and-merge move in the given direction.
        /// Guarantees each tile can merge at most once per turn.
        /// </summary>
        public MoveResult Move(MoveDirection direction)
        {
            var result = new MoveResult();
            var lineCoords = new GridCoord[Size];

            for (int lineIndex = 0; lineIndex < Size; lineIndex++)
            {
                BuildLineCoordinates(direction, lineIndex, lineCoords);
                ProcessLine(lineCoords, result);
            }

            return result;
        }

        /// <summary>
        /// Returns true if at least one empty cell exists or any adjacent tiles share the same value.
        /// </summary>
        public bool CanMove()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    int current = _grid[r, c];
                    if (current == 0)
                    {
                        return true;
                    }

                    if (r + 1 < Size && _grid[r + 1, c] == current)
                    {
                        return true;
                    }

                    if (c + 1 < Size && _grid[r, c + 1] == current)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool ContainsValue(int targetValue)
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_grid[r, c] >= targetValue)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Orders cell coordinates along a single row or column starting from the destination edge.
        /// </summary>
        private void BuildLineCoordinates(MoveDirection direction, int lineIndex, GridCoord[] buffer)
        {
            for (int step = 0; step < Size; step++)
            {
                buffer[step] = direction switch
                {
                    MoveDirection.Left => new GridCoord(lineIndex, step),
                    MoveDirection.Right => new GridCoord(lineIndex, Size - 1 - step),
                    MoveDirection.Up => new GridCoord(step, lineIndex),
                    MoveDirection.Down => new GridCoord(Size - 1 - step, lineIndex),
                    _ => throw new ArgumentOutOfRangeException(nameof(direction))
                };
            }
        }

        private void ProcessLine(GridCoord[] lineCoords, MoveResult result)
        {
            // Collect non-zero tiles in scan order along the line.
            int[] values = new int[Size];
            GridCoord[] origins = new GridCoord[Size];
            int count = 0;

            for (int i = 0; i < Size; i++)
            {
                GridCoord coord = lineCoords[i];
                int val = _grid[coord.Row, coord.Col];
                if (val != 0)
                {
                    values[count] = val;
                    origins[count] = coord;
                    count++;
                }

                // Clear line before writing resolved values back.
                _grid[coord.Row, coord.Col] = 0;
            }

            int writeIndex = 0;
            int readIndex = 0;

            while (readIndex < count)
            {
                int currentVal = values[readIndex];
                GridCoord firstOrigin = origins[readIndex];
                GridCoord destCoord = lineCoords[writeIndex];

                // Merge adjacent identical tiles once; skip the consumed tile so it cannot chain-merge.
                if (readIndex + 1 < count && values[readIndex + 1] == currentVal)
                {
                    int mergedVal = currentVal * 2;
                    GridCoord secondOrigin = origins[readIndex + 1];

                    _grid[destCoord.Row, destCoord.Col] = mergedVal;
                    result.Moved = true;
                    result.PointsEarned += mergedVal;

                    if (mergedVal >= WinValue)
                    {
                        result.ReachedTargetTile = true;
                    }

                    result.Transitions.Add(new TileTransition(
                        firstOrigin,
                        destCoord,
                        currentVal,
                        mergedVal,
                        isMergedSurvivor: true,
                        isMergedConsumed: false));

                    result.Transitions.Add(new TileTransition(
                        secondOrigin,
                        destCoord,
                        currentVal,
                        mergedVal,
                        isMergedSurvivor: false,
                        isMergedConsumed: true));

                    readIndex += 2;
                    writeIndex++;
                }
                else
                {
                    _grid[destCoord.Row, destCoord.Col] = currentVal;

                    if (firstOrigin != destCoord)
                    {
                        result.Moved = true;
                    }

                    result.Transitions.Add(new TileTransition(
                        firstOrigin,
                        destCoord,
                        currentVal,
                        currentVal,
                        isMergedSurvivor: false,
                        isMergedConsumed: false));

                    readIndex += 1;
                    writeIndex++;
                }
            }
        }

        private void ValidateBounds(int row, int col)
        {
            if (row < 0 || row >= Size || col < 0 || col >= Size)
            {
                throw new ArgumentOutOfRangeException(
                    $"Cell ({row}, {col}) is outside {Size}x{Size} grid.");
            }
        }
    }
}
