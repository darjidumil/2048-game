using System;
using NUnit.Framework;

namespace Puzzle2048.Tests
{
    public class BoardModelTests
    {
        [Test]
        public void SpawnRandomTile_PlacesTwoOrFourInEmptyCell()
        {
            var board = new BoardModel(4, new Random(42));
            GridCoord? coord = board.SpawnRandomTile(out int value);

            Assert.IsTrue(coord.HasValue);
            Assert.That(value == 2 || value == 4, Is.True);
            Assert.AreEqual(value, board.GetValue(coord.Value.Row, coord.Value.Col));
        }

        [Test]
        public void MoveLeft_SlidesAndMergesIdenticalAdjacentTiles()
        {
            var board = new BoardModel(4, new Random(1));
            board.LoadFlat(new[]
            {
                0, 2, 0, 2,
                4, 0, 0, 4,
                0, 0, 0, 0,
                8, 2, 0, 0
            });

            MoveResult result = board.Move(MoveDirection.Left);

            Assert.IsTrue(result.Moved);
            Assert.AreEqual(4 + 8, result.PointsEarned);
            Assert.AreEqual(new[]
            {
                4, 0, 0, 0,
                8, 0, 0, 0,
                0, 0, 0, 0,
                8, 2, 0, 0
            }, board.ToFlatArray());
        }

        [Test]
        public void Move_PreventsDoubleMergeInSingleTurn()
        {
            var board = new BoardModel(4, new Random(1));
            board.LoadFlat(new[]
            {
                2, 2, 2, 2,
                4, 2, 2, 0,
                2, 2, 4, 0,
                0, 0, 0, 0
            });

            MoveResult result = board.Move(MoveDirection.Left);

            Assert.IsTrue(result.Moved);
            Assert.AreEqual(4 + 4 + 4 + 4, result.PointsEarned);
            Assert.AreEqual(new[]
            {
                4, 4, 0, 0,
                4, 4, 0, 0,
                4, 4, 0, 0,
                0, 0, 0, 0
            }, board.ToFlatArray());
        }

        [Test]
        public void MoveRightAndDown_MovesTilesCorrectly()
        {
            var board = new BoardModel(4, new Random(1));
            board.LoadFlat(new[]
            {
                2, 0, 2, 0,
                0, 0, 0, 0,
                2, 0, 0, 0,
                0, 0, 0, 0
            });

            MoveResult rightResult = board.Move(MoveDirection.Right);
            Assert.IsTrue(rightResult.Moved);
            Assert.AreEqual(4, rightResult.PointsEarned);
            Assert.AreEqual(4, board.GetValue(0, 3));
            Assert.AreEqual(2, board.GetValue(2, 3));

            MoveResult downResult = board.Move(MoveDirection.Down);
            Assert.IsTrue(downResult.Moved);
            Assert.AreEqual(0, downResult.PointsEarned);
            Assert.AreEqual(4, board.GetValue(2, 3));
            Assert.AreEqual(2, board.GetValue(3, 3));
        }

        [Test]
        public void MoveUp_MergesColumnTiles()
        {
            var board = new BoardModel(4, new Random(1));
            board.LoadFlat(new[]
            {
                0, 0, 0, 0,
                4, 0, 0, 0,
                0, 0, 0, 0,
                4, 0, 0, 0
            });

            MoveResult result = board.Move(MoveDirection.Up);

            Assert.IsTrue(result.Moved);
            Assert.AreEqual(8, result.PointsEarned);
            Assert.AreEqual(8, board.GetValue(0, 0));
            Assert.AreEqual(0, board.GetValue(1, 0));
            Assert.AreEqual(0, board.GetValue(3, 0));
        }

        [Test]
        public void Move_WhenNoTileCanSlideOrMerge_ReturnsMovedFalse()
        {
            var board = new BoardModel(4, new Random(1));
            int[] initial =
            {
                2, 4, 8, 16,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0
            };
            board.LoadFlat(initial);

            MoveResult result = board.Move(MoveDirection.Left);

            Assert.IsFalse(result.Moved);
            Assert.AreEqual(0, result.PointsEarned);
            Assert.AreEqual(initial, board.ToFlatArray());
        }

        [Test]
        public void Move_Creating2048_FlagsVictory()
        {
            var board = new BoardModel(4, new Random(1));
            board.LoadFlat(new[]
            {
                1024, 1024, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0
            });

            MoveResult result = board.Move(MoveDirection.Left);

            Assert.IsTrue(result.Moved);
            Assert.IsTrue(result.ReachedTargetTile);
            Assert.AreEqual(2048, board.GetValue(0, 0));
            Assert.IsTrue(board.ContainsValue(2048));
        }

        [Test]
        public void CanMove_DetectsGameOverAndValidFullBoardMoves()
        {
            var board = new BoardModel(4, new Random(1));
            board.LoadFlat(new[]
            {
                2, 4, 8, 16,
                16, 8, 4, 2,
                2, 4, 8, 16,
                16, 8, 4, 2
            });

            Assert.IsFalse(board.CanMove());

            // One vertical merge available at (2, 3) and (3, 3).
            board.SetValue(3, 3, 16);
            Assert.IsTrue(board.CanMove());
        }
    }
}
