using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Phan.PhanTileMaps.Net.Tests
{
    [TestFixture(PhanTileShape.SQUARE)]
    [TestFixture(PhanTileShape.HEXAGON_POINTED)]
    [TestFixture(PhanTileShape.HEXAGON_FLAT)]
    public class PhanTileSearchTests : TileMapsTestBase
    {
        private static readonly string[] House =
        {
            "#######################",
            "#......#......#.......#",
            "#......#......#.......#",
            "#......#......o.......#",
            "#......#......#.......#",
            "#......D......#.......#",
            "#......#......#.......#",
            "####D#####D####.......#",
            "#.............#.......#",
            "#.....hhhh....#.......#",
            "#.............#.......#",
            "#######################"
        };

        private readonly PhanTileShape _shape;

        private PhanTileLevel _house;
        private uint _door;
        private uint _hole;
        private uint _half_wall;
        private uint _grass;

        public PhanTileSearchTests(PhanTileShape shape)
        {
            _shape = shape;
        }

        [SetUp]
        public void SetUp()
        {
            Tiles.Get(Wall).StepCost = -1;

            _door = AddTile(5, 2, PhanTileFlags.BLOCKS_SIGHT);
            _hole = AddTile(5, -1, PhanTileFlags.NONE);
            _half_wall = AddTile(2, -1, PhanTileFlags.NONE);
            _grass = AddTile(0, 3, PhanTileFlags.NONE);

            _house = CreateFloor(House[0].Length, House.Length);

            for (int y = 0; y < _house.SizeY; y++)
                for (int x = 0; x < _house.SizeX; x++)
                    _house.SetTile(1, x, y, House[y][x] switch { '#' => Wall, 'D' => _door, 'o' => _hole, 'h' => _half_wall, _ => 0 });
        }

        private uint AddTile(byte height, float step_cost, PhanTileFlags flags)
        {
            TestTile tile = new() { Height = height, StepCost = step_cost, Flags = flags };

            Tiles.Set(tile);

            return tile.ID;
        }

        private PhanTileLevel CreateFloor(int size_x, int size_y)
        {
            PhanTileGrid grid = CreateGrid(size_x, size_y);

            grid.SetShape(_shape);

            for (int y = 0; y < size_y; y++)
                for (int x = 0; x < size_x; x++) grid.Levels[0].SetTile(0, x, y, Floor);

            return grid.Levels[0];
        }

        private PhanTileLevel CreateRandom(System.Random random, int size_x, int size_y, int tiles)
        {
            PhanTileLevel level = CreateFloor(size_x, size_y);

            for (int i = 0; i < tiles; i++) level.SetTile(1, random.Next(size_x), random.Next(size_y), (random.Next(2) == 0 ? Wall : _grass));

            return level;
        }

        #region Path

        private float GetCost(PhanTileLevel level, (int x, int y) from, (int x, int y) to)
        {
            bool is_diagonal = (_shape == PhanTileShape.SQUARE && from.x != to.x && from.y != to.y);

            if (is_diagonal && (level.GetStepCost(to.x, from.y) < 0 || level.GetStepCost(from.x, to.y) < 0)) return -1;

            return level.GetStepCost(to.x, to.y) * (is_diagonal ? PhanTileSearch.DIAGONAL_COST : 1);
        }

        private Dictionary<(int x, int y), float> GetAllCosts(PhanTileLevel level, (int x, int y) start, bool diagonal)
        {
            Dictionary<(int x, int y), float> costs = new() { [start] = 0 };
            bool changed = true;

            while (changed)
            {
                changed = false;

                foreach (var cell in costs.Keys.ToArray())
                {
                    for (int i = 0; i < PhanTileMath.GetNeighbourCount(_shape, diagonal); i++)
                    {
                        (int x, int y) next = PhanTileMath.GetNeighbour(_shape, cell, i);

                        if (!level.Contains(next.x, next.y)) continue;

                        float cost = GetCost(level, cell, next);

                        if (cost < 0) continue;

                        cost += costs[cell];

                        if (costs.TryGetValue(next, out float known) && cost >= known - 0.0001f) continue;

                        costs[next] = cost;
                        changed = true;
                    }
                }
            }

            return costs;
        }

        [Test]
        public void FindPath_IsAlwaysTheCheapest([Values] bool diagonal)
        {
            System.Random random = new(5);
            (int x, int y) target = (13, 13);
            int found = 0;

            for (int i = 0; i < 25; i++)
            {
                PhanTileLevel level = CreateRandom(random, 14, 14, 65);

                level.SetTile(1, target.x, target.y, 0);

                Dictionary<(int x, int y), float> costs = GetAllCosts(level, (0, 0), diagonal);
                List<(int x, int y)> path = PhanTileSearch.FindPath(level, (0, 0), target, null, diagonal);

                Assert.That(path != null, Is.EqualTo(costs.ContainsKey(target)));

                if (path == null) continue;

                (int x, int y) last = (0, 0);
                float sum = 0;

                foreach (var cell in path)
                {
                    Assert.That(PhanTileMath.GetDistance(_shape, last, cell, diagonal), Is.EqualTo(1));
                    Assert.That(GetCost(level, last, cell), Is.GreaterThanOrEqualTo(0));

                    sum += GetCost(level, last, cell);
                    last = cell;
                }

                Assert.That(last, Is.EqualTo(target));
                Assert.That(sum, Is.EqualTo(costs[target]).Within(0.01));
                Assert.That(PhanTileSearch.FindPath(level, (0, 0), target, null, diagonal, costs[target] - 0.5f), Is.Null);
                found++;
            }

            Assert.That(found, Is.GreaterThan(5));
        }

        [Test]
        public void FindPath_LeadsThroughTheDoor()
        {
            List<(int x, int y)> path = PhanTileSearch.FindPath(_house, (3, 3), (10, 3));

            Assert.That(path, Has.Member((7, 5)));
            Assert.That(path, Has.No.Member((3, 3)));
            Assert.That(path.Last(), Is.EqualTo((10, 3)));
        }

        [Test]
        public void FindPath_SameCell_ReturnsEmptyPath()
        {
            Assert.That(PhanTileSearch.FindPath(_house, (3, 3), (3, 3)), Is.Empty);
        }

        [Test]
        public void FindPath_UnreachableTarget_ReturnsNull()
        {
            Assert.That(PhanTileSearch.FindPath(_house, (3, 3), (18, 3)), Is.Null);
            Assert.That(PhanTileSearch.FindPath(_house, (3, 3), (0, 0)), Is.Null);
        }

        [Test]
        public void FindPath_UsesTheCostOfTheProject()
        {
            Assert.That(PhanTileSearch.FindPath(_house, (3, 3), (10, 3), (_, to) => (to == (7, 5) || to == (4, 7) ? -1 : _house.GetStepCost(to.x, to.y))), Is.Null);
            Assert.That(PhanTileSearch.FindPath(_house, (3, 3), (18, 3), (_, _) => 1), Is.Not.Null);
        }

        #endregion

        #region Connected

        [Test]
        public void GetConnected_ReturnsTheRoomWithItsWalls()
        {
            List<(int x, int y)> room = PhanTileSearch.GetConnected(_house, (3, 3), _house.BlocksSight);
            List<(int x, int y)> floor = PhanTileSearch.GetConnected(_house, (3, 3), _house.BlocksSight, false);

            Assert.That(floor, Has.Count.EqualTo(36));
            Assert.That(floor, Has.All.Matches<(int x, int y)>(cell => House[cell.y][cell.x] == '.'));
            Assert.That(room, Is.Unique);
            Assert.That(room, Has.Member((7, 5)));
            Assert.That(room, Has.No.Member((8, 5)));

            if (_shape == PhanTileShape.SQUARE) Assert.That(room, Has.Count.EqualTo(8 * 8));
        }

        [Test]
        public void GetConnected_BlockedStart_ReturnsOnlyTheStart()
        {
            Assert.That(PhanTileSearch.GetConnected(_house, (0, 0), _house.BlocksSight), Is.EqualTo(new[] { (0, 0) }));
            Assert.That(PhanTileSearch.GetConnected(_house, (0, 0), _house.BlocksSight, false), Is.Empty);
        }

        [Test]
        public void GetConnected_HoleInTheWall_DependsOnTheRule()
        {
            Assert.That(PhanTileSearch.GetConnected(_house, (10, 3), _house.BlocksSight), Has.Member((18, 3)));
            Assert.That(PhanTileSearch.GetConnected(_house, (10, 3), (x, y) => _house.GetStepCost(x, y) < 0), Has.No.Member((18, 3)));
        }

        #endregion

        #region Visible

        [Test]
        public void GetVisible_ClosedRoom_ShowsAllOfItAndNothingElse()
        {
            Assert.That(PhanTileSearch.GetVisible(_house, (3, 3), 20, _house.BlocksSight),
                Is.EquivalentTo(PhanTileSearch.GetConnected(_house, (3, 3), _house.BlocksSight)));
        }

        [Test]
        public void GetVisible_HalfWall_IsSeenOver()
        {
            Assert.That(PhanTileSearch.GetVisible(_house, (7, 10), 20, _house.BlocksSight), Has.Member((8, 8)));
        }

        [Test]
        public void GetVisible_Hole_ShowsMoreFromNearby()
        {
            int CountBehind((int x, int y) start) => PhanTileSearch.GetVisible(_house, start, 20, _house.BlocksSight).Count(cell => cell.x > 14);

            Assert.That(PhanTileSearch.GetVisible(_house, (11, 3), 20, _house.BlocksSight), Has.Member((18, 3)));
            Assert.That(CountBehind((13, 3)), Is.GreaterThan(CountBehind((11, 3))));
            Assert.That(CountBehind((9, 1)), Is.LessThan(CountBehind((11, 3))));
        }

        [Test]
        public void GetVisible_StopsAtTheRange()
        {
            PhanTileLevel level = CreateFloor(30, 30);
            List<(int x, int y)> visible = PhanTileSearch.GetVisible(level, (15, 15), 5, level.BlocksSight);

            Assert.That(visible, Has.Member((20, 15)));
            Assert.That(visible, Has.No.Member((21, 15)));

            if (_shape != PhanTileShape.SQUARE) Assert.That(visible, Is.EquivalentTo(PhanTileMath.GetRange(_shape, (15, 15), 5)));
        }

        [Test]
        public void GetVisible_OpenLevel_ShowsEveryCellFromEverywhere()
        {
            PhanTileLevel level = CreateFloor(9, 8);

            for (int y = 0; y < level.SizeY; y++)
                for (int x = 0; x < level.SizeX; x++)
                    Assert.That(PhanTileSearch.GetVisible(level, (x, y), 20, level.BlocksSight), Has.Count.EqualTo(9 * 8), $"from {x}, {y}");
        }

        [Test]
        public void AllSearches_WorkAtTheEdgesOfAnyLevel()
        {
            System.Random random = new(9);

            for (int i = 0; i < 150; i++)
            {
                int size_x = random.Next(1, 20);
                int size_y = random.Next(1, 20);
                PhanTileLevel level = CreateRandom(random, size_x, size_y, size_x * size_y / 4);
                (int x, int y) start = (random.Next(size_x), random.Next(size_y));

                List<(int x, int y)> visible = PhanTileSearch.GetVisible(level, start, random.Next(25), level.BlocksSight);

                Assert.That(visible, Has.Member(start));
                Assert.That(visible.Distinct().Count(), Is.EqualTo(visible.Count));
                Assert.That(visible.All(cell => level.Contains(cell.x, cell.y)), Is.True);

                Assert.That(PhanTileSearch.GetConnected(level, start, level.BlocksSight), Has.Member(start));
                Assert.DoesNotThrow(() => PhanTileSearch.FindPath(level, start, (random.Next(size_x), random.Next(size_y)), null, true));
            }
        }

        #endregion
    }
}
