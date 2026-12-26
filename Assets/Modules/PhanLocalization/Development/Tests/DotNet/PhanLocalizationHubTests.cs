using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net.Tests
{
    public class PhanLocalizationHubTests : LocaleTestBase
    {
        private const string Section = PhanLocalizationHub.CONFIG_SECTION;

        [SetUp]
        public void SetUp()
        {
            WriteFile("static/locale/en.yaml",
                "language.name: English\nmenu:\n  start: Start\n  quit: Quit\n  help: Help\n" +
                "apple:\n  one: apple\n  other: apples\nstored: \"{count} {apple:count}\"\nhello: \"{menu.start}!\"\n");
            WriteFile("static/locale/de.yaml",
                "language.name: Deutsch\nmenu:\n  start: Starten\n  quit: Beenden\napple:\n  one: Apfel\n  other: Äpfel\nstored: \"{count} {apple:count}\"\n");
            WriteFile("static/locale/de-AT.yaml", "menu.start: Los\nfruit: \"{apple:count}\"\n");
            Directory.CreateDirectory(Path.Combine(Root, "static/locale/xx"));

            PhanTextContextHub.Register<TestStorage>("storage").Add("count", "Stored items", item => item.Count);
            PhanTextContextHub.Register<TestPlayer>("player").Add("count", "Gold", item => item.Gold);
        }

        private void Load(string language, bool is_fallback = true, string fallback_language = "en")
        {
            WriteFile("static/config/localization.ini",
                $"[Localization]\nFolder=locale\nLanguage={language}\nFallback={(is_fallback ? "true" : "false")}\nFallbackLanguage={fallback_language}\n");

            PhanConfigHub.Load(Path.Combine(Root, "static"), Path.Combine(Root, "dynamic"));
            PhanLocalizationHub.Load();
        }

        private bool Mount(string id, string folder = "map") => PhanLocalizationHub.Mount(id, Path.Combine(Root, folder));

        private static void AssertText(string key, string expected, object context = null) => Assert.That(PhanLocalizationHub.Get(key, context), Is.EqualTo(expected));

        #region Language

        [Test]
        public void Get_BeforeLoad_ReturnsKey()
        {
            AssertText("menu.start", "menu.start");
            Assert.That(PhanLocalizationHub.LanguageList, Is.Empty);
            Assert.That(PhanLocalizationHub.Language, Is.Null);
        }

        [Test]
        public void Load_ReadsLanguageFromConfig()
        {
            Load("de");

            Assert.That(PhanLocalizationHub.Language, Is.EqualTo("de"));
            Assert.That(PhanLocalizationHub.LanguageList, Is.EqualTo(new[] { "de", "de-AT", "en", "xx" }));
            AssertText("menu.start", "Starten");
            AssertText("Menu.Start", "Starten");
            AssertNoLogs();
        }

        [Test]
        public void Load_UnknownLanguage_UsesFallbackLanguageAndLogs()
        {
            Load("fr");

            Assert.That(PhanLocalizationHub.Language, Is.EqualTo("en"));
            AssertLog(PhanLogLevel.ERROR, "Language(fr)", "Language(en)");
        }

        [Test]
        public void SetLanguage_ChangesTextsConfigAndBroadcasts()
        {
            List<PhanLanguageChanged> event_list = new();
            Load("en");
            PhanEventHub.Subscribe<PhanLanguageChanged>(event_list.Add);

            Assert.That(PhanLocalizationHub.SetLanguage("de"), Is.True);

            AssertText("menu.start", "Starten");
            Assert.That(PhanConfigHub.GetString(Section, PhanLocalizationHub.LANGUAGE_KEY), Is.EqualTo("de"));
            Assert.That(File.Exists(Path.Combine(Root, "dynamic/user.ini")), Is.False);
            Assert.That(event_list, Has.Count.EqualTo(1));
            Assert.That(event_list[0].Language, Is.EqualTo("de"));
            Assert.That(event_list[0].PreviousLanguage, Is.EqualTo("en"));
        }

        [Test]
        public void SetLanguage_SameLanguage_DoesNotBroadcast()
        {
            bool is_called = false;
            Load("en");
            PhanEventHub.Subscribe<PhanLanguageChanged>(item => is_called = true);

            Assert.That(PhanLocalizationHub.SetLanguage("EN"), Is.True);
            Assert.That(is_called, Is.False);
        }

        [TestCase("fr")]
        [TestCase(null)]
        public void SetLanguage_UnknownLanguage_KeepsCurrentAndLogs(string language)
        {
            Load("de");

            Assert.That(PhanLocalizationHub.SetLanguage(language), Is.False);
            Assert.That(PhanLocalizationHub.Language, Is.EqualTo("de"));
            AssertLog(PhanLogLevel.ERROR, "Language(de)");
        }

        [Test]
        public void GetLanguageName_ReturnsNameOrCode()
        {
            Load("en");

            Assert.That(PhanLocalizationHub.GetLanguageName("de"), Is.EqualTo("Deutsch"));
            Assert.That(PhanLocalizationHub.GetLanguageName("xx"), Is.EqualTo("xx"));
        }

        [Test]
        public void Clear_DropsLanguagesAndMounts()
        {
            WriteFile("map/locale/en.yaml", "$.name: Earth");
            Load("en");
            Mount("map.5");

            PhanLocalizationHub.Clear();

            Assert.That(PhanLocalizationHub.Language, Is.Null);
            Assert.That(PhanLocalizationHub.TryGet("menu.start", out _), Is.False);
            Assert.That(PhanLocalizationHub.TryGet("map.5.name", out _), Is.False);
        }

        #endregion

        #region Text

        [Test]
        public void Get_MissingText_FallsBackToBaseThenFallbackLanguage()
        {
            Load("de-AT");

            AssertText("menu.start", "Los");
            AssertText("menu.quit", "Beenden");
            AssertText("menu.help", "Help");
            AssertNoLogs();
        }

        [Test]
        public void Get_MissingEverywhere_ReturnsKeyAndLogsOnce()
        {
            Load("en");

            AssertText("No.Key", "No.Key");
            AssertText("No.Key", "No.Key");
            AssertLog(PhanLogLevel.WARNING, "Text(No.Key)", "Language(en)");
        }

        [Test]
        public void Get_FallbackOff_UsesOnlyTheCurrentLanguage()
        {
            Load("de-AT", false);

            AssertText("menu.start", "Los");
            AssertText("menu.quit", "menu.quit");
            AssertText("fruit", "{apple:count}", new TestStorage { Count = 1 });
        }

        [Test]
        public void Get_FallbackOffWithEmptyLanguage_ShowsEveryKey()
        {
            Load("xx", false);

            AssertText("menu.start", "menu.start");
            AssertText("menu.quit", "menu.quit");
        }

        [Test]
        public void TryGet_MissingText_ReturnsFalseWithoutLog()
        {
            Load("en");

            Assert.That(PhanLocalizationHub.TryGet("no.key", out string text), Is.False);
            Assert.That(text, Is.Null);
            AssertNoLogs();
        }

        [Test]
        public void Get_Words_ComeFromTheLanguageOfTheText()
        {
            Load("de-AT");

            AssertText("stored", "1 Apfel", new TestStorage { Count = 1 });
            AssertText("stored", "3 Äpfel", new TestStorage { Count = 3 });
            AssertText("fruit", "Apfel", new TestStorage { Count = 1 });
            AssertText("stored", "1,5 Äpfel", new TestPlayer { Gold = 1.5f });
            AssertNoLogs();
        }

        [Test]
        public void Get_MissingPluralForm_UsesOther()
        {
            WriteFile("static/locale/ru.yaml", "apple:\n  one: A\n  other: B\nstored: \"{apple:count}\"");
            Load("ru");

            AssertText("stored", "B", new TestStorage { Count = 2 });
        }

        [Test]
        public void Get_OtherText_IsInserted()
        {
            Load("en");

            AssertText("hello", "Start!");
        }

        [Test]
        public void Get_UnknownPlaceholders_StayVisibleAndAreLoggedOnce()
        {
            WriteFile("static/locale/en.yaml", "a: \"{cuont}\"\nb: \"{pear:count}\"\nc: \"{apple:cuont}\"");
            Load("en");

            foreach ((string key, string word) in new[] { ("a", "cuont"), ("b", "pear"), ("c", "apple:cuont") })
            {
                string text = PhanLocalizationHub.Get(key, new TestStorage());

                Assert.That(PhanLocalizationHub.Get(key, new TestStorage()), Is.EqualTo(text));
                Assert.That(text, Does.StartWith("{" + word));
                AssertLog(PhanLogLevel.WARNING, $"Text({key})", $"Placeholder({word})", "Language(en)");
            }
        }

        #endregion

        #region Content

        [Test]
        public void Mount_Content_ReplacesTheIdInItsKeys()
        {
            WriteFile("map/locale/en.yaml", "$:\n  name: Earth\n  city.4.name: Atlantis\n  info: \"{$.name}: {count} {$.tower:count} {apple:count}\"\n  tower:\n    one: tower\n    other: towers\n");
            Load("en");

            Assert.That(Mount("Map.5"), Is.True);

            AssertText("map.5.name", "Earth");
            AssertText("MAP.5.city.4.name", "Atlantis");
            AssertText("map.5.info", "Earth: 2 towers apples", new TestStorage { Count = 2 });
            Assert.That(PhanLocalizationHub.GetLanguageList("map.5"), Is.EqualTo(new[] { "en" }));
            AssertNoLogs();
        }

        [Test]
        public void Mount_TwoContents_StaySeparate()
        {
            WriteFile("map/locale/en.yaml", "$.name: Earth");
            WriteFile("mars/locale/en.yaml", "$.name: Mars");
            Load("en");
            Mount("map.5");
            Mount("map.6", "mars");

            AssertText("map.5.name", "Earth");
            AssertText("map.6.name", "Mars");
        }

        [Test]
        public void Mount_ShorterAndLongerId_LongestWins()
        {
            WriteFile("map/locale/en.yaml", "$.name: Long");
            WriteFile("short/locale/en.yaml", "$.5.name: Short\n$.6.name: Other");
            Load("en");
            Mount("map.5");
            Mount("map", "short");

            AssertText("map.5.name", "Long");
            AssertText("map.6.name", "Other");
        }

        [Test]
        public void Mount_ContentInOtherLanguage_UsesItsDefault()
        {
            WriteFile("map/locale/fr.default.yaml", "$.name: Terre");
            Load("de");
            Mount("map.5");

            AssertText("map.5.name", "Terre");

            Load("de", false);
            Mount("map.5");

            AssertText("map.5.name", "map.5.name");
        }

        [Test]
        public void Mount_CannotReplaceGameTexts()
        {
            WriteFile("static/locale/en.yaml", "map.5.name: Game");
            WriteFile("map/locale/en.yaml", "$.name: Content");
            Load("en");
            Mount("map.5");

            AssertText("map.5.name", "Game");
        }

        [Test]
        public void Mount_MissingFolder_FailsAndLogs()
        {
            Load("en");

            Assert.That(Mount("map.5", "none"), Is.False);
            AssertLog(PhanLogLevel.ERROR, "Content(map.5)");
        }

        [Test]
        public void Mount_SameId_ReplacesAndWarns()
        {
            WriteFile("map/locale/en.yaml", "$.name: Earth");
            WriteFile("mars/locale/en.yaml", "$.name: Mars");
            Load("en");
            Mount("map.5");

            Assert.That(Mount("map.5", "mars"), Is.True);
            AssertLog(PhanLogLevel.WARNING, "Content(map.5)");
            AssertText("map.5.name", "Mars");
        }

        [Test]
        public void Unmount_RemovesTheTexts()
        {
            WriteFile("map/locale/en.yaml", "$.name: Earth");
            Load("en");
            Mount("map.5");

            Assert.That(PhanLocalizationHub.Unmount("map.5"), Is.True);
            Assert.That(PhanLocalizationHub.Unmount("map.5"), Is.False);
            Assert.That(PhanLocalizationHub.TryGet("map.5.name", out _), Is.False);
        }

        [Test]
        public void SetAndSave_WriteContentThatCanBeMountedAgain()
        {
            Directory.CreateDirectory(Path.Combine(Root, "map"));
            Load("en");
            Mount("map.5");

            Assert.That(PhanLocalizationHub.Set("en", "Map.5.City.4.Name", "Atlantis \"new\"\nline"), Is.True);
            AssertText("map.5.city.4.name", "Atlantis \"new\"\nline");
            Assert.That(PhanLocalizationHub.Save("map.5"), Is.True);
            Assert.That(ReadFile("map/locale/en.default.yaml").Trim(), Is.EqualTo("$.city.4.name: \"Atlantis \\\"new\\\"\\nline\""));

            PhanLocalizationHub.Unmount("map.5");
            Mount("map.7");
            AssertText("map.7.city.4.name", "Atlantis \"new\"\nline");
        }

        [Test]
        public void Set_KeepsUnsavedTextsWhenLanguageChanges()
        {
            WriteFile("map/locale/en.yaml", "$.name: Earth");
            Load("en");
            Mount("map.5");
            PhanLocalizationHub.Set("en", "map.5.name", "New");

            PhanLocalizationHub.SetLanguage("de");
            PhanLocalizationHub.SetLanguage("en");

            AssertText("map.5.name", "New");
        }

        [Test]
        public void TryGetByLanguage_ReturnsRawTextOfThatLanguageOnly()
        {
            WriteFile("map/locale/en.yaml", "$.info: \"{$.name} {count}\"");
            Load("de");
            Mount("map.5");

            Assert.That(PhanLocalizationHub.TryGet("en", "map.5.info", out string text), Is.True);
            Assert.That(text, Is.EqualTo("{$.name} {count}"));
            Assert.That(PhanLocalizationHub.TryGet("de", "map.5.info", out _), Is.False);
            Assert.That(PhanLocalizationHub.TryGet("en", "menu.start", out _), Is.True);
        }

        [Test]
        public void SetNullOrRemove_DeletesTheText()
        {
            WriteFile("map/locale/en.yaml", "$.a: A\n$.b: B");
            Load("en");
            Mount("map.5");

            Assert.That(PhanLocalizationHub.Set("en", "map.5.a", null), Is.True);
            Assert.That(PhanLocalizationHub.Remove("en", "map.5.b"), Is.True);
            Assert.That(PhanLocalizationHub.TryGet("map.5.a", out _), Is.False);
            Assert.That(PhanLocalizationHub.TryGet("map.5.b", out _), Is.False);
        }

        [Test]
        public void RemoveAll_DeletesTheKeyAndEverythingBelowInAllLanguages()
        {
            WriteFile("map/locale/en.default.yaml", "$.city.1: City\n$.city.1.name: Atlantis\n$.city.10.name: Rome\n$.name: Earth\n");
            WriteFile("map/locale/fr.yaml", "$.city.1.name: Atlantide\n");
            Load("en");
            Mount("map.5");

            Assert.That(PhanLocalizationHub.RemoveAll("Map.5.City.1"), Is.True);
            Assert.That(PhanLocalizationHub.RemoveAll("map.5.city.1"), Is.False);
            Assert.That(PhanLocalizationHub.Save("map.5"), Is.True);
            Mount("map.5");
            AssertLog(PhanLogLevel.WARNING, "Content(map.5)");

            Assert.That(PhanLocalizationHub.TryGet("en", "map.5.city.1", out _), Is.False);
            Assert.That(PhanLocalizationHub.TryGet("en", "map.5.city.1.name", out _), Is.False);
            Assert.That(PhanLocalizationHub.TryGet("fr", "map.5.city.1.name", out _), Is.False);
            AssertText("map.5.city.10.name", "Rome");
            AssertText("map.5.name", "Earth");
            AssertNoLogs();
        }

        [Test]
        public void RemoveAll_GameText_FailsAndLogs()
        {
            Load("en");

            Assert.That(PhanLocalizationHub.RemoveAll("menu"), Is.False);

            AssertLog(PhanLogLevel.ERROR, "Text(menu)");
            AssertText("menu.start", "Start");
        }

        [Test]
        public void Set_GameText_FailsAndLogs()
        {
            Load("en");

            Assert.That(PhanLocalizationHub.Set("en", "menu.start", "No"), Is.False);
            AssertLog(PhanLogLevel.ERROR, "Text(menu.start)");
            AssertText("menu.start", "Start");
        }

        [Test]
        public void SaveAndGetLanguageList_UnknownId_FailAndLog()
        {
            Load("en");

            Assert.That(PhanLocalizationHub.Save("map.5"), Is.False);
            AssertLog(PhanLogLevel.ERROR, "Content(map.5)");
            Assert.That(PhanLocalizationHub.GetLanguageList("map.5"), Is.Empty);
            AssertLog(PhanLogLevel.ERROR, "Content(map.5)");
        }

        #endregion
    }
}
