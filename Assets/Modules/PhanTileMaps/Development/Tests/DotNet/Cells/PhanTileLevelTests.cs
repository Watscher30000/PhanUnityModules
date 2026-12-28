using NUnit.Framework;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTileLevelTests : TileMapsTestBase
    {
        private PhanTileLevel _level;

        [SetUp]
        public void SetUp()
        {
            _level = CreateGrid().Levels[0];
        }

        [Test]
        public void Constructor_RoundsChunksUp()
        {
            Assert.That(_level.ChunkCountX, Is.EqualTo(3));
            Assert.That(_level.ChunkCountY, Is.EqualTo(2));
            Assert.That(CreateGrid(32, 64).Levels[0].ChunkCountX, Is.EqualTo(1));
            Assert.That(CreateGrid(32, 64).Levels[0].ChunkCountY, Is.EqualTo(2));
        }

        [TestCase(0, 0, true)]
        [TestCase(69, 44, true)]
        [TestCase(70, 44, false)]
        [TestCase(69, 45, false)]
        [TestCase(-1, 0, false)]
        [TestCase(0, -1, false)]
        public void Contains_ChecksTheLevelSize(int x, int y, bool expected)
            => Assert.That(_level.Contains(x, y), Is.EqualTo(expected));

        [Test]
        public void GetChunkAndCell_CountRowByRow()
        {
            Assert.That(_level.GetChunk(31, 31), Is.EqualTo(0));
            Assert.That(_level.GetChunk(32, 31), Is.EqualTo(1));
            Assert.That(_level.GetChunk(31, 32), Is.EqualTo(3));
            Assert.That(PhanTileLevel.GetCell(20, 20), Is.EqualTo(660));
            Assert.That(PhanTileLevel.GetCell(33, 34), Is.EqualTo(65));
        }

        [Test]
        public void SetAndGet_EveryCellIsItsOwn()
        {
            for (int y = 0; y < _level.SizeY; y++)
                for (int x = 0; x < _level.SizeX; x++) _level.SetTile(1, x, y, (uint)(y * _level.SizeX + x));

            for (int y = 0; y < _level.SizeY; y++)
                for (int x = 0; x < _level.SizeX; x++) Assert.That(_level.GetTile(1, x, y), Is.EqualTo(y * _level.SizeX + x));

            Assert.That(_level.GetTile(0, 5, 5), Is.EqualTo(0));
        }

        [Test]
        public void SetAndGet_AllKindsOfLayers()
        {
            _level.SetGround(40, 3, 200);
            _level.SetLiquid(40, 3, Water, 210);
            _level.SetData(0, 40, 3, 90);

            Assert.That(_level.GetGround(40, 3), Is.EqualTo(200));
            Assert.That(_level.GetLiquid(40, 3), Is.EqualTo(Water));
            Assert.That(_level.GetSurface(40, 3), Is.EqualTo(210));
            Assert.That(_level.GetData(0, 40, 3), Is.EqualTo(90));
        }

        [Test]
        public void GetHeight_StacksTilesOnTheGround()
        {
            _level.SetGround(1, 1, 1);
            _level.SetTile(0, 1, 1, Floor);
            _level.SetTile(1, 1, 1, Wall);

            Assert.That(_level.GetHeight(1, 1), Is.EqualTo(1 + WallHeight));
            Assert.That(_level.GetHeight(2, 2), Is.EqualTo(0));
            AssertNoLogs();
        }

        [Test]
        public void GetHeight_TileOnLiquid_StartsAtTheSurface()
        {
            _level.SetGround(1, 1, 3);
            _level.SetLiquid(1, 1, Water, 9);
            Assert.That(_level.GetHeight(1, 1), Is.EqualTo(3));

            _level.SetTile(1, 1, 1, Bridge);
            Assert.That(_level.GetHeight(1, 1), Is.EqualTo(10));

            _level.SetLiquid(1, 1, 0, 0);
            Assert.That(_level.GetHeight(1, 1), Is.EqualTo(4));
        }

        [Test]
        public void GetDepth_IsSurfaceMinusGround()
        {
            _level.SetGround(1, 1, 3);
            Assert.That(_level.GetDepth(1, 1), Is.EqualTo(0));

            _level.SetLiquid(1, 1, Water, 9);
            Assert.That(_level.GetDepth(1, 1), Is.EqualTo(6));

            _level.SetLiquid(1, 1, Water, 2);
            Assert.That(_level.GetDepth(1, 1), Is.EqualTo(0));
        }

        [Test]
        public void BlocksSight_ChecksEveryLayer()
        {
            _level.SetTile(0, 1, 1, Wall);
            _level.SetTile(1, 1, 1, Floor);
            _level.SetTile(0, 2, 1, Floor);

            Assert.That(_level.BlocksSight(1, 1), Is.True);
            Assert.That(_level.BlocksSight(2, 1), Is.False);
            Assert.That(_level.BlocksSight(3, 1), Is.False);
        }

        [Test]
        public void GetStepCost_TopTileCountsAndNegativeBlocks()
        {
            Tiles.Get(Floor).StepCost = 3;
            Tiles.Get(Wall).StepCost = -1;
            Tiles.Get(Bridge).StepCost = 2;

            _level.SetTile(0, 1, 1, Floor);
            _level.SetTile(0, 2, 1, Floor);
            _level.SetTile(1, 2, 1, Bridge);
            _level.SetTile(0, 3, 1, Wall);
            _level.SetTile(1, 3, 1, Bridge);

            Assert.That(_level.GetStepCost(0, 0), Is.EqualTo(-1));
            Assert.That(_level.GetStepCost(1, 1), Is.EqualTo(3));
            Assert.That(_level.GetStepCost(2, 1), Is.EqualTo(2));
            Assert.That(_level.GetStepCost(3, 1), Is.EqualTo(-1));
        }

        [Test]
        public void GetStepCost_LiquidCountsUnlessATileLiesOnIt()
        {
            Tiles.Get(Water).StepCost = -1;

            for (int x = 0; x < 3; x++) _level.SetTile(0, x, 0, Floor);

            _level.SetLiquid(0, 0, Water, 4);
            _level.SetLiquid(1, 0, Water, 4);
            _level.SetTile(1, 1, 0, Bridge);
            _level.SetGround(2, 0, 4);
            _level.SetLiquid(2, 0, Water, 4);

            Assert.That(_level.GetStepCost(0, 0), Is.EqualTo(-1));
            Assert.That(_level.GetStepCost(1, 0), Is.EqualTo(1));
            Assert.That(_level.GetStepCost(2, 0), Is.EqualTo(1));
        }

        private void DigValley()
        {
            for (int y = 0; y < _level.SizeY; y++)
                for (int x = 0; x < _level.SizeX; x++) _level.SetGround(x, y, 9);

            for (int y = 1; y < 8; y++)
                for (int x = 1; x < 40; x++) _level.SetGround(x, y, 2);

            for (int y = 0; y < 9; y++) _level.SetTile(0, 35, y, Wall);

            _level.SetTile(1, 5, 5, Bridge);
        }

        [Test]
        public void Fill_StopsAtWallsAndHigherGround()
        {
            DigValley();
            _level.Fill(3, 3, Water, 6);

            Assert.That(_level.GetDepth(1, 1), Is.EqualTo(4));
            Assert.That(_level.GetDepth(34, 7), Is.EqualTo(4));
            Assert.That(_level.GetLiquid(0, 3), Is.EqualTo(0));
            Assert.That(_level.GetLiquid(35, 3), Is.EqualTo(0));
            Assert.That(_level.GetLiquid(36, 3), Is.EqualTo(0));
        }

        [Test]
        public void Fill_HigherThanTheWall_FloodsIt()
        {
            DigValley();
            _level.Fill(3, 3, Water, 8);

            Assert.That(_level.GetLiquid(35, 3), Is.EqualTo(Water));
            Assert.That(_level.GetLiquid(39, 3), Is.EqualTo(Water));
            Assert.That(_level.GetLiquid(40, 3), Is.EqualTo(0));
        }

        [Test]
        public void Fill_RunsBelowBridgesAndLiftsThem()
        {
            DigValley();
            _level.Fill(3, 3, Water, 4);
            _level.Fill(3, 3, Water, 4);
            _level.Fill(3, 3, Water, 6);

            Assert.That(_level.GetSurface(5, 5), Is.EqualTo(6));
            Assert.That(_level.GetHeight(5, 5), Is.EqualTo(7));
        }

        [Test]
        public void Fill_BlockedStart_ChangesNothing()
        {
            DigValley();
            uint version = _level.GetMeshVersion(0);

            _level.Fill(0, 0, Water, 6);

            Assert.That(_level.GetMeshVersion(0), Is.EqualTo(version));
        }

        [Test]
        public void Fill_WithoutLiquid_DrainsTheArea()
        {
            DigValley();
            _level.Fill(3, 3, Water, 6);
            _level.Fill(3, 3, 0, 6);

            Assert.That(_level.GetLiquid(3, 3), Is.EqualTo(0));
            Assert.That(_level.GetSurface(3, 3), Is.EqualTo(0));
            Assert.That(_level.GetHeight(5, 5), Is.EqualTo(3));
        }

        [Test]
        public void Versions_CountOnlyRealChanges()
        {
            _level.SetGround(5, 5, 1);
            _level.SetGround(5, 5, 1);
            _level.SetTile(0, 5, 5, 0);
            _level.SetData(0, 5, 5, 90);
            _level.SetData(0, 5, 5, 90);

            Assert.That(_level.GetMeshVersion(0), Is.EqualTo(1));
            Assert.That(_level.GetDataVersion(0), Is.EqualTo(1));
        }

        [TestCase(5, 5, new[] { 0 })]
        [TestCase(31, 5, new[] { 0, 1 })]
        [TestCase(32, 5, new[] { 0, 1 })]
        [TestCase(5, 32, new[] { 0, 3 })]
        [TestCase(31, 31, new[] { 0, 1, 3, 4 })]
        [TestCase(69, 44, new[] { 5 })]
        public void MeshVersion_ChangeAtTheEdge_MarksTheNeighbours(int x, int y, int[] chunks)
        {
            _level.SetGround(x, y, 1);

            for (int i = 0; i < 6; i++)
                Assert.That(_level.GetMeshVersion(i), Is.EqualTo(System.Array.IndexOf(chunks, i) >= 0 ? 1 : 0), $"chunk {i}");
        }

        [Test]
        public void Versions_IncludeTheStepBefore()
        {
            PhanTileLevel next = CreateNext(_level.Grid).Levels[0];

            _level.SetGround(5, 5, 1);
            _level.SetData(0, 5, 5, 1);
            next.SetGround(6, 6, 1);

            Assert.That(next.GetMeshVersion(0), Is.EqualTo(2));
            Assert.That(next.GetDataVersion(0), Is.EqualTo(1));
            Assert.That(_level.GetMeshVersion(0), Is.EqualTo(1));
        }

        [Test]
        public void Clear_RaisesEveryVersion()
        {
            _level.SetGround(5, 5, 1);
            _level.Clear();

            Assert.That(_level.GetGround(5, 5), Is.EqualTo(0));
            Assert.That(_level.GetMeshVersion(0), Is.EqualTo(2));
            Assert.That(_level.GetMeshVersion(5), Is.EqualTo(1));
            Assert.That(_level.GetDataVersion(5), Is.EqualTo(1));
        }
    }
}
