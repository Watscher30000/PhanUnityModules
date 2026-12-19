using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanRandomHashTests
    {
        [Test]
        public void Mix_KnownValue()
        {
            Assert.That(PhanRandomHash.Mix(PhanRandomHash.GOLDEN_GAMMA), Is.EqualTo(0xE220A8397B1DCDAFUL));
        }

        [Test]
        public void HashText_IsDeterministic()
        {
            Assert.That(PhanRandomHash.Hash("World"), Is.EqualTo(PhanRandomHash.Hash("World")));
        }

        [Test]
        public void HashText_DiffersPerText()
        {
            Assert.That(PhanRandomHash.Hash("World"), Is.Not.EqualTo(PhanRandomHash.Hash("world")));
            Assert.That(PhanRandomHash.Hash(""), Is.Not.EqualTo(PhanRandomHash.Hash("a")));
        }

        [Test]
        public void HashCoordinates_IsDeterministic()
        {
            Assert.That(PhanRandomHash.Hash(42, 1, 2, 3), Is.EqualTo(PhanRandomHash.Hash(42, 1, 2, 3)));
        }

        [Test]
        public void HashCoordinates_OrderMatters()
        {
            Assert.That(PhanRandomHash.Hash(42, 1, 2), Is.Not.EqualTo(PhanRandomHash.Hash(42, 2, 1)));
        }

        [Test]
        public void HashCoordinates_DiffersPerSeed()
        {
            Assert.That(PhanRandomHash.Hash(1, 5), Is.Not.EqualTo(PhanRandomHash.Hash(2, 5)));
        }

        [Test]
        public void HashCoordinates_NegativeValuesWork()
        {
            Assert.That(PhanRandomHash.Hash(42, -1), Is.Not.EqualTo(PhanRandomHash.Hash(42, 1)));
        }

        [Test]
        public void ToFloat_CoversZeroToOne()
        {
            Assert.That(PhanRandomHash.ToFloat(0UL), Is.EqualTo(0f));
            Assert.That(PhanRandomHash.ToFloat(ulong.MaxValue), Is.EqualTo(1f));
        }

        [Test]
        public void HashFloat_StaysInRange()
        {
            for (int x = -500; x < 500; x++)
            {
                float value = PhanRandomHash.HashFloat(7, x, x * 3);

                Assert.That(value, Is.InRange(0f, 1f));
            }
        }
    }
}
