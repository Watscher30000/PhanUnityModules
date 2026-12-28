using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Phan.PhanTileMaps.Net.Tests
{
    [TestFixture(PhanTileShape.SQUARE)]
    [TestFixture(PhanTileShape.HEXAGON_POINTED)]
    [TestFixture(PhanTileShape.HEXAGON_FLAT)]
    public class PhanTileMathTests
    {
        private readonly PhanTileShape _shape;

        public PhanTileMathTests(PhanTileShape shape)
        {
            _shape = shape;
        }

        private (double x, double y) GetCenter((int x, int y) cell)
        {
            double row = System.Math.Sqrt(3) / 2;

            return _shape switch
            {
                PhanTileShape.HEXAGON_POINTED => (cell.x + ((cell.y & 1) == 0 ? 0 : 0.5), cell.y * row),
                PhanTileShape.HEXAGON_FLAT => (cell.x * row, cell.y + ((cell.x & 1) == 0 ? 0 : 0.5)),
                _ => (cell.x, cell.y)
            };
        }

        private Dictionary<(int x, int y), int> Walk((int x, int y) start, int range, bool diagonal)
        {
            Dictionary<(int x, int y), int> distances = new() { [start] = 0 };
            Queue<(int x, int y)> queue = new();

            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                (int x, int y) cell = queue.Dequeue();

                if (distances[cell] == range) continue;

                for (int i = 0; i < PhanTileMath.GetNeighbourCount(_shape, diagonal); i++)
                {
                    (int x, int y) next = PhanTileMath.GetNeighbour(_shape, cell, i);

                    if (distances.TryAdd(next, distances[cell] + 1)) queue.Enqueue(next);
                }
            }

            return distances;
        }

        private static IEnumerable<(int x, int y)> GetCells()
        {
            for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++) yield return (x, y);
        }

        [Test]
        public void GetNeighbourCount_DependsOnTheShape()
        {
            bool is_square = (_shape == PhanTileShape.SQUARE);

            Assert.That(PhanTileMath.GetNeighbourCount(_shape), Is.EqualTo(is_square ? 4 : 6));
            Assert.That(PhanTileMath.GetNeighbourCount(_shape, true), Is.EqualTo(is_square ? 8 : 6));
        }

        [Test]
        public void GetNeighbour_StraightDirections_AreOneTileAway()
        {
            foreach (var cell in GetCells())
            {
                (double x, double y) center = GetCenter(cell);

                for (int i = 0; i < PhanTileMath.GetNeighbourCount(_shape); i++)
                {
                    (double x, double y) next = GetCenter(PhanTileMath.GetNeighbour(_shape, cell, i));
                    double distance = System.Math.Sqrt(System.Math.Pow(next.x - center.x, 2) + System.Math.Pow(next.y - center.y, 2));

                    Assert.That(distance, Is.EqualTo(1).Within(0.0001), $"{cell} direction {i}");
                }
            }
        }

        [Test]
        public void GetNeighbour_StraightDirections_RunClockwiseFromTheTop()
        {
            int count = PhanTileMath.GetNeighbourCount(_shape);
            double first = (_shape == PhanTileShape.HEXAGON_POINTED ? 30 : 0);

            foreach (var cell in GetCells())
            {
                (double x, double y) center = GetCenter(cell);

                for (int i = 0; i < count; i++)
                {
                    (double x, double y) next = GetCenter(PhanTileMath.GetNeighbour(_shape, cell, i));
                    double angle = (System.Math.Atan2(next.x - center.x, next.y - center.y) * 180 / System.Math.PI + 360) % 360;

                    Assert.That(angle, Is.EqualTo(first + i * 360.0 / count).Within(0.0001), $"{cell} direction {i}");
                }
            }
        }

        [Test]
        public void GetDistance_CountsTheSteps([Values] bool diagonal)
        {
            foreach (var start in new[] { (3, -5), (4, 4) })
                foreach (var item in Walk(start, 6, diagonal))
                    Assert.That(PhanTileMath.GetDistance(_shape, start, item.Key, diagonal), Is.EqualTo(item.Value), $"{start} to {item.Key}");
        }

        [Test]
        public void GetRange_ReturnsAllCellsWithinTheDistance([Values] bool diagonal)
        {
            Assert.That(PhanTileMath.GetRange(_shape, (3, -5), 5, diagonal), Is.EquivalentTo(Walk((3, -5), 5, diagonal).Keys));
            Assert.That(PhanTileMath.GetRange(_shape, (3, -5), 0, diagonal), Is.EqualTo(new[] { (3, -5) }));
        }

        [Test]
        public void GetLine_ConnectsBothCellsWithoutGaps()
        {
            foreach (var target in Walk((1, 2), 7, true).Keys)
            {
                List<(int x, int y)> line = PhanTileMath.GetLine(_shape, (1, 2), target);

                Assert.That(line.First(), Is.EqualTo((1, 2)));
                Assert.That(line.Last(), Is.EqualTo(target));
                Assert.That(line, Has.Count.EqualTo(PhanTileMath.GetDistance(_shape, (1, 2), target, true) + 1));

                for (int i = 1; i < line.Count; i++)
                    Assert.That(PhanTileMath.GetDistance(_shape, line[i - 1], line[i], true), Is.EqualTo(1), $"to {target}, cell {i}");
            }
        }
    }
}
