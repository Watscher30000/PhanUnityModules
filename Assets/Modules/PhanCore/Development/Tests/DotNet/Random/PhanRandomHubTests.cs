using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanRandomHubTests
    {
        [Test]
        public void SetSeed_StoresSeedAndMasterState()
        {
            PhanRandomHub.SetSeed(42);

            Assert.That(PhanRandomHub.Seed, Is.EqualTo(42UL));
            Assert.That(PhanRandomHub.Master.State, Is.EqualTo(42UL));
        }

        [Test]
        public void SetSeed_KeepsMasterInstance()
        {
            PhanRandom master = PhanRandomHub.Master;

            PhanRandomHub.SetSeed(1);
            PhanRandomHub.SetSeed(2);

            Assert.That(PhanRandomHub.Master, Is.SameAs(master));
        }

        [Test]
        public void SetSeed_RestartsMasterSequence()
        {
            PhanRandomHub.SetSeed(7);
            ulong expected = PhanRandomHub.Master.NextULong();

            PhanRandomHub.SetSeed(7);

            Assert.That(PhanRandomHub.Master.NextULong(), Is.EqualTo(expected));
        }

        [Test]
        public void SetSeedText_UsesHash()
        {
            PhanRandomHub.SetSeed("World");

            Assert.That(PhanRandomHub.Seed, Is.EqualTo(PhanRandomHash.Hash("World")));
        }

        [Test]
        public void CreateInstance_IsDeterministicAfterSetSeed()
        {
            PhanRandomHub.SetSeed(99);
            ulong first = PhanRandomHub.CreateInstance().NextULong();

            PhanRandomHub.SetSeed(99);
            ulong second = PhanRandomHub.CreateInstance().NextULong();

            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void CreateInstance_GivesDifferentInstances()
        {
            PhanRandomHub.SetSeed(99);

            PhanRandom first = PhanRandomHub.CreateInstance();
            PhanRandom second = PhanRandomHub.CreateInstance();

            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(first.NextULong(), Is.Not.EqualTo(second.NextULong()));
        }

        [Test]
        public void CreateInstance_DoesNotShareState()
        {
            PhanRandomHub.SetSeed(5);
            PhanRandom instance = PhanRandomHub.CreateInstance();
            ulong master_state = PhanRandomHub.Master.State;

            instance.NextULong();

            Assert.That(PhanRandomHub.Master.State, Is.EqualTo(master_state));
        }

        [Test]
        public void Reset_ReplacesFixedSeed()
        {
            PhanRandomHub.SetSeed(42);

            PhanRandomHub.Reset();

            Assert.That(PhanRandomHub.Seed, Is.Not.EqualTo(42UL));
            Assert.That(PhanRandomHub.Master.State, Is.EqualTo(PhanRandomHub.Seed));
        }

        [Test]
        public void Reset_UsesCurrentTimestamp()
        {
            ulong before = (ulong)System.DateTime.UtcNow.Ticks;

            PhanRandomHub.Reset();

            ulong after = (ulong)System.DateTime.UtcNow.Ticks;

            Assert.That(PhanRandomHub.Seed, Is.InRange(before, after));
        }

        [Test]
        public void Reset_KeepsMasterInstance()
        {
            PhanRandom master = PhanRandomHub.Master;

            PhanRandomHub.Reset();

            Assert.That(PhanRandomHub.Master, Is.SameAs(master));
        }
    }
}
