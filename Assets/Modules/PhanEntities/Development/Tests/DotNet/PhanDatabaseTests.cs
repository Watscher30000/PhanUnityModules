using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net.Tests
{
    public class PhanDatabaseTests : EntitiesTestBase
    {
        #region Data

        [Test]
        public void Set_StoresEntryWithDatabaseAndLocKey()
        {
            TestCity city = AddCity();

            Assert.That(city.ID, Is.EqualTo(PhanData.FIRST_ID));
            Assert.That(city.Database, Is.SameAs(Cities));
            Assert.That(city.LocKey, Is.EqualTo("city.1"));
            Assert.That(Cities.Get(1), Is.SameAs(city));
            Assert.That(Cities.Contains(1), Is.True);
            AssertNoLogs();
        }

        [Test]
        public void Set_InContent_AddsContentToLocKey()
        {
            PhanEntityDatabase<TestCity, TestCityTemplate> database = CreateCities("map.5");
            TestCity city = new(Templates.Template);

            database.Set(city);

            Assert.That(city.LocKey, Is.EqualTo("map.5.city.1"));
        }

        [Test]
        public void Set_Null_ReturnsFalse()
        {
            Assert.That(Cities.Set(null), Is.False);
            Assert.That(Cities.DataDict, Is.Empty);
        }

        [Test]
        public void Set_UsedID_ReplacesAndWarns()
        {
            AddCity();
            TestCity city = AddCity(1);

            Assert.That(Cities.Get(1), Is.SameAs(city));
            Assert.That(Cities.DataDict, Has.Count.EqualTo(1));
            AssertLog(PhanLogLevel.WARNING, "Entry(city.1)");
        }

        [Test]
        public void Get_Missing_ReturnsNullAndLogs()
        {
            Assert.That(Cities.Get(5), Is.Null);
            AssertLog(PhanLogLevel.ERROR, "Entry(city.5)");
        }

        [Test]
        public void TryGet_Missing_ReturnsFalseWithoutLog()
        {
            Assert.That(Cities.TryGet(5, out TestCity city), Is.False);
            Assert.That(city, Is.Null);
            AssertNoLogs();
        }

        [Test]
        public void Delete_RemovesEntry()
        {
            AddCity();

            Assert.That(Cities.Delete(1), Is.True);
            Assert.That(Cities.Contains(1), Is.False);
            Assert.That(Cities.Delete(1), Is.False);
        }

        [Test]
        public void Clear_RemovesEverythingAndStartsAgain()
        {
            AddCities(3);
            Cities.Delete(2);

            Cities.Clear();

            Assert.That(Cities.DataDict, Is.Empty);
            Assert.That(AddCity().ID, Is.EqualTo(1));
            Assert.That(AddCity().ID, Is.EqualTo(2));
        }

        #endregion

        #region ID

        [Test]
        public void Set_AfterDelete_ReusesSmallestID()
        {
            AddCities(5);
            Cities.Delete(4);
            Cities.Delete(2);

            Assert.That(AddCity().ID, Is.EqualTo(2));
            Assert.That(AddCity().ID, Is.EqualTo(4));
            Assert.That(AddCity().ID, Is.EqualTo(6));
        }

        [Test]
        public void Set_DeletedEntryAgain_KeepsItsID()
        {
            AddCities(3);
            TestCity city = Cities.Get(2);
            Cities.Delete(2);

            Cities.Set(city);

            Assert.That(city.ID, Is.EqualTo(2));
            Assert.That(AddCity().ID, Is.EqualTo(4));
            Assert.That(Cities.Get(2), Is.SameAs(city));
            AssertNoLogs();
        }

        [Test]
        public void Set_FixedID_FillsTheGapBelow()
        {
            AddCity(3);

            Assert.That(AddCity().ID, Is.EqualTo(1));
            Assert.That(AddCity().ID, Is.EqualTo(2));
            Assert.That(AddCity().ID, Is.EqualTo(4));
            AssertNoLogs();
        }

        [Test]
        public void Delete_FixedIDAboveTheCounter_IsReusedInOrder()
        {
            AddCity(3);
            Cities.Delete(3);

            Assert.That(AddCity().ID, Is.EqualTo(1));
            Assert.That(AddCity().ID, Is.EqualTo(2));
            Assert.That(AddCity().ID, Is.EqualTo(3));
            Assert.That(AddCity().ID, Is.EqualTo(4));
        }

        [Test]
        public void Set_RandomSteps_AlwaysUsesTheSmallestFreeID()
        {
            Random random = new(1);
            HashSet<uint> used_set = new();

            for (int i = 0; i < 20000; i++)
            {
                int step = random.Next(100);
                uint id = (uint)random.Next(1, 100);

                if (step < 45)
                {
                    uint expected = PhanData.FIRST_ID;
                    while (used_set.Contains(expected)) expected++;

                    if (AddCity().ID != expected) Assert.Fail($"Step {i}: ID {expected} expected");
                    used_set.Add(expected);
                }
                else if (step < 53)
                {
                    if (used_set.Add(id)) AddCity(id);
                }
                else if (step < 99) Assert.That(Cities.Delete(id), Is.EqualTo(used_set.Remove(id)));
                else ReloadCities();
            }

            Assert.That(Cities.DataDict.Keys, Is.EquivalentTo(used_set));
            AssertNoLogs();
        }

        #endregion

        #region Read and Write

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(5)]
        public void WriteRead_KeepsEveryEntry(int count)
        {
            for (int i = 0; i < count; i++) AddCity().Population = i;

            ReloadCities();

            Assert.That(Cities.DataDict, Has.Count.EqualTo(count));
            for (int i = 0; i < count; i++) Assert.That(Cities.Get((uint)i + 1).Population, Is.EqualTo(i));
            Assert.That(AddCity().ID, Is.EqualTo(count + 1));
            AssertNoLogs();
        }

        [Test]
        public void WriteRead_KeepsFreeIDs()
        {
            AddCities(6);
            Cities.Delete(6);
            Cities.Delete(2);
            Cities.Delete(4);

            ReloadCities();

            Assert.That(AddCity().ID, Is.EqualTo(2));
            Assert.That(AddCity().ID, Is.EqualTo(4));
            Assert.That(AddCity().ID, Is.EqualTo(6));
            Assert.That(AddCity().ID, Is.EqualTo(7));
        }

        [Test]
        public void Read_FilledDatabase_ReplacesItsContent()
        {
            AddCities(2);
            using MemoryStream stream = Save(Cities);
            AddCities(3);

            Assert.That(Cities.Read(stream), Is.True);

            Assert.That(Cities.DataDict.Keys, Is.EquivalentTo(new uint[] { 1, 2 }));
            Assert.That(AddCity().ID, Is.EqualTo(3));
            AssertNoLogs();
        }

        [Test]
        public void Read_OtherDatabase_KeepsContentAndLogs()
        {
            TestCity city = AddCity();
            using MemoryStream stream = Save(Templates);

            Assert.That(Cities.Read(stream), Is.False);

            Assert.That(Cities.DataDict, Has.Count.EqualTo(1));
            Assert.That(Cities.Get(1), Is.SameAs(city));
            AssertLog(PhanLogLevel.ERROR, "Database(city)", "Database(city.template)");
        }

        [Test]
        public void Read_CutFile_ReturnsFalseAndLogs()
        {
            AddCities(3);
            using MemoryStream stream = Save(Cities);
            stream.SetLength(stream.Length / 2);

            Assert.That(Cities.Read(stream), Is.False);
            AssertLog(PhanLogLevel.ERROR, "Database(city)");
        }

        [Test]
        public void Write_ReadOnlyStream_ReturnsFalseAndLogs()
        {
            using MemoryStream stream = new(new byte[0], false);

            Assert.That(Cities.Write(stream), Is.False);
            AssertLog(PhanLogLevel.ERROR, "Database(city)");
        }

        [Test]
        public void WriteRead_TwoDatabasesInOneStream()
        {
            using MemoryStream stream = new();
            AddCities(2);

            Templates.Write(stream);
            Cities.Write(stream);
            stream.Position = 0;

            PhanTemplateDatabase<TestCityTemplate> templates = new(Name);
            PhanEntityDatabase<TestCity, TestCityTemplate> cities = new(templates, Name);

            Assert.That(templates.Read(stream), Is.True);
            Assert.That(cities.Read(stream), Is.True);
            Assert.That(stream.Position, Is.EqualTo(stream.Length));
            Assert.That(templates.DataDict, Has.Count.EqualTo(2));
            Assert.That(cities.DataDict, Has.Count.EqualTo(2));
        }

        #endregion
    }
}
