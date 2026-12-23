namespace Phan.PhanLocalization.Net.Tests
{
    internal class TestEntity
    {
        public string Name;
    }

    internal class TestPlayer : TestEntity
    {
        public float Gold;
    }

    internal class TestCity : TestEntity
    {
        public int Population;
        public TestPlayer Owner;
    }

    internal class TestCapital : TestCity { }

    internal struct TestStorage
    {
        public int Count;
        public TestCity City;
    }
}
