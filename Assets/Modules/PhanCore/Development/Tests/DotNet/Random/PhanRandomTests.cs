using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanRandomTests
    {
        private const int SAMPLE_COUNT = 10000;

        [Test]
        public void NextULong_SeedZero_MatchesSplitMix64()
        {
            PhanRandom random = new(0);

            Assert.That(random.NextULong(), Is.EqualTo(0xE220A8397B1DCDAFUL));
            Assert.That(random.NextULong(), Is.EqualTo(0x6E789E6AA1B965F4UL));
            Assert.That(random.NextULong(), Is.EqualTo(0x06C45D188009454FUL));
        }

        [Test]
        public void SameSeed_GivesSameSequence()
        {
            PhanRandom first = new(123);
            PhanRandom second = new(123);

            for (int i = 0; i < 100; i++) Assert.That(first.NextULong(), Is.EqualTo(second.NextULong()));
        }

        [Test]
        public void TextSeed_MatchesHashedSeed()
        {
            PhanRandom text = new("World");
            PhanRandom number = new(PhanRandomHash.Hash("World"));

            Assert.That(text.NextULong(), Is.EqualTo(number.NextULong()));
        }

        [Test]
        public void State_RoundTrip_ResumesSequence()
        {
            PhanRandom random = new(99);
            random.NextULong();

            ulong state = random.State;
            ulong expected = random.NextULong();

            random.State = state;

            Assert.That(random.NextULong(), Is.EqualTo(expected));
        }

        [Test]
        public void NextInt_IsInclusive()
        {
            PhanRandom random = new(1);
            HashSet<int> seen = new();

            for (int i = 0; i < SAMPLE_COUNT; i++)
            {
                int value = random.NextInt(-2, 2);

                Assert.That(value, Is.InRange(-2, 2));
                seen.Add(value);
            }

            Assert.That(seen, Is.EquivalentTo(new[] { -2, -1, 0, 1, 2 }));
        }

        [Test]
        public void NextInt_SwapsMinAndMax()
        {
            PhanRandom first = new(5);
            PhanRandom second = new(5);

            for (int i = 0; i < 100; i++) Assert.That(first.NextInt(10, 3), Is.EqualTo(second.NextInt(3, 10)));
        }

        [Test]
        public void NextInt_SameMinAndMax_ReturnsValue()
        {
            PhanRandom random = new(5);

            Assert.That(random.NextInt(7, 7), Is.EqualTo(7));
        }

        [Test]
        public void NextInt_FullRange_DoesNotThrow()
        {
            PhanRandom random = new(5);

            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < 100; i++) random.NextInt(int.MinValue, int.MaxValue);
            });
        }

        [Test]
        public void NextInt_EdgeRanges_StayInRange()
        {
            PhanRandom random = new(8);

            for (int i = 0; i < 100; i++)
            {
                Assert.That(random.NextInt(int.MaxValue - 1, int.MaxValue), Is.InRange(int.MaxValue - 1, int.MaxValue));
                Assert.That(random.NextInt(int.MinValue, int.MinValue + 1), Is.InRange(int.MinValue, int.MinValue + 1));
                Assert.That(random.NextInt(int.MinValue + 1, int.MaxValue), Is.GreaterThan(int.MinValue));
            }
        }

        [Test]
        public void NextFloat_StaysInZeroToOne()
        {
            PhanRandom random = new(2);

            for (int i = 0; i < SAMPLE_COUNT; i++) Assert.That(random.NextFloat(), Is.InRange(0f, 1f));
        }

        [Test]
        public void NextFloatRange_StaysInRange()
        {
            PhanRandom random = new(3);

            for (int i = 0; i < SAMPLE_COUNT; i++) Assert.That(random.NextFloat(-5f, 5f), Is.InRange(-5f, 5f));
        }

        [Test]
        public void NextBool_GivesBothValues()
        {
            PhanRandom random = new(4);
            int true_count = 0;

            for (int i = 0; i < SAMPLE_COUNT; i++) if (random.NextBool()) true_count++;

            Assert.That(true_count, Is.InRange(4500, 5500));
        }

        [Test]
        public void Chance_ZeroAndOne_AreFixed()
        {
            PhanRandom random = new(6);

            for (int i = 0; i < SAMPLE_COUNT; i++)
            {
                Assert.That(random.Chance(0f), Is.False);
                Assert.That(random.Chance(1f), Is.True);
            }
        }

        [Test]
        public void Chance_Quarter_IsRoughlyQuarter()
        {
            PhanRandom random = new(7);
            int hit_count = 0;

            for (int i = 0; i < SAMPLE_COUNT; i++) if (random.Chance(0.25f)) hit_count++;

            Assert.That(hit_count, Is.InRange(2200, 2800));
        }

        [Test]
        public void PickObject_ReturnsListItem()
        {
            PhanRandom random = new(9);
            string[] list = { "a", "b", "c" };
            HashSet<string> seen = new();

            for (int i = 0; i < 1000; i++) seen.Add(random.PickObject(list));

            Assert.That(seen, Is.EquivalentTo(list));
        }

        [Test]
        public void PickValue_ReturnsListItem()
        {
            PhanRandom random = new(9);
            int[] list = { 1, 2, 3 };
            HashSet<int> seen = new();

            for (int i = 0; i < 1000; i++) seen.Add(random.PickValue(list).Value);

            Assert.That(seen, Is.EquivalentTo(list));
        }

        [Test]
        public void Pick_EmptyList_ReturnsNullAndKeepsState()
        {
            PhanRandom random = new(9);

            Assert.That(random.PickObject(new List<string>()), Is.Null);
            Assert.That(random.PickValue(new List<int>()), Is.Null);
            Assert.That(random.State, Is.EqualTo(9UL));
        }

        [Test]
        public void Shuffle_KeepsEveryItem()
        {
            PhanRandom random = new(10);
            List<int> list = Enumerable.Range(0, 50).ToList();

            random.Shuffle(list);

            Assert.That(list, Is.EquivalentTo(Enumerable.Range(0, 50)));
            Assert.That(list, Is.Not.EqualTo(Enumerable.Range(0, 50)));
        }

        [Test]
        public void Shuffle_SameSeed_GivesSameOrder()
        {
            List<int> first = Enumerable.Range(0, 20).ToList();
            List<int> second = Enumerable.Range(0, 20).ToList();

            new PhanRandom(11).Shuffle(first);
            new PhanRandom(11).Shuffle(second);

            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void Shuffle_EmptyAndSingle_DoNotThrow()
        {
            PhanRandom random = new(12);

            Assert.DoesNotThrow(() => random.Shuffle(new List<int>()));
            Assert.DoesNotThrow(() => random.Shuffle(new List<int> { 1 }));
        }

        [Test]
        public void Fork_IsDeterministic()
        {
            PhanRandom first = new PhanRandom(13).Fork();
            PhanRandom second = new PhanRandom(13).Fork();

            Assert.That(first.NextULong(), Is.EqualTo(second.NextULong()));
        }

        [Test]
        public void Fork_DiffersFromParent()
        {
            PhanRandom parent = new(14);
            PhanRandom child = parent.Fork();

            Assert.That(child.NextULong(), Is.Not.EqualTo(parent.NextULong()));
        }

        [Test]
        public void Fork_AdvancesParent()
        {
            PhanRandom parent = new(15);
            ulong state = parent.State;

            parent.Fork();

            Assert.That(parent.State, Is.Not.EqualTo(state));
        }
    }
}
