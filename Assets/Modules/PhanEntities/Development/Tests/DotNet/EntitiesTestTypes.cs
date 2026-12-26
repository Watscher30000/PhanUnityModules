using System.IO;

namespace Phan.PhanEntities.Net.Tests
{
    public class TestCityTemplate : PhanTemplate
    {
        public int Population;

        public override void Read(BinaryReader reader)
        {
            base.Read(reader);

            Population = reader.ReadInt32();
        }

        public override void Write(BinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(Population);
        }

        protected override void Copy<T>(T data)
        {
            base.Copy(data);

            if (data is TestCityTemplate template) template.Population = Population;
        }
    }

    public class TestCity : PhanEntity<TestCityTemplate>
    {
        public int Population;
        public PhanValueReference<TestCity> Neighbour;

        public TestCity() { }
        public TestCity(TestCityTemplate template) : base(template)
        {
            Population = template.Population;
        }

        public override void Read(BinaryReader reader)
        {
            base.Read(reader);

            Population = reader.ReadInt32();
            Neighbour.Read(reader);
        }

        public override void Write(BinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(Population);
            Neighbour.Write(writer);
        }

        protected override void Copy<T>(T data)
        {
            base.Copy(data);

            if (data is TestCity city)
            {
                city.Population = Population;
                city.Neighbour = Neighbour;
            }
        }
    }
}
