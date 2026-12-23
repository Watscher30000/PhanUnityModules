using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net.Tests
{
    public class PhanLocaleTests : LocaleTestBase
    {
        private PhanLocale Open(bool is_content = false) => new(Path.Combine(Root, "locale"), is_content);

        private static void AssertText(PhanLocale locale, string language, string key, string expected)
        {
            Assert.That(locale.TryGet(language, key, out string text), Is.True, key);
            Assert.That(text, Is.EqualTo(expected));
        }

        [Test]
        public void Open_MissingFolder_HasNoLanguages()
        {
            Assert.That(Open().LanguageList, Is.Empty);
            Assert.That(new PhanLocale(null, false).LanguageList, Is.Empty);
            AssertNoLogs();
        }

        [Test]
        public void Open_FilesAndFolders_AreLanguages()
        {
            WriteFile("locale/en.yaml", "");
            WriteFile("locale/de/menu.yaml", "");
            WriteFile("locale/fr.default.yaml", "");
            WriteFile("locale/readme.txt", "");
            WriteFile("locale/es.yml", "");
            Directory.CreateDirectory(Path.Combine(Root, "locale/xx"));

            PhanLocale locale = Open();

            Assert.That(locale.LanguageList, Is.EqualTo(new[] { "de", "en", "fr", "xx" }));
            Assert.That(locale.DefaultLanguage, Is.EqualTo("fr"));
            Assert.That(locale.HasLanguage("EN"), Is.True);
            Assert.That(locale.HasLanguage(null), Is.False);
            AssertNoLogs();
        }

        [Test]
        public void Open_NoDefaultFile_HasNoDefaultLanguage()
        {
            WriteFile("locale/en.yaml", "a: A");

            Assert.That(Open().DefaultLanguage, Is.Null);
        }

        [Test]
        public void Open_TwoDefaultFiles_UsesFirstAndWarns()
        {
            WriteFile("locale/it.default.yaml", "");
            WriteFile("locale/es.default.yaml", "");

            Assert.That(Open().DefaultLanguage, Is.EqualTo("es"));
            AssertLog(PhanLogLevel.WARNING, "it.default.yaml", "Language(es)");
        }

        [Test]
        public void TryGet_FileAndFolder_AreBothRead()
        {
            WriteFile("locale/en.yaml", "a: File");
            WriteFile("locale/en/b.yaml", "b: Folder");
            WriteFile("locale/en/sub/c.yaml", "c: Sub");

            PhanLocale locale = Open();

            AssertText(locale, "en", "a", "File");
            AssertText(locale, "EN", "b", "Folder");
            AssertText(locale, "en", "c", "Sub");
            AssertNoLogs();
        }

        [Test]
        public void TryGet_UnknownLanguageOrKey_IsNotFound()
        {
            WriteFile("locale/en.yaml", "a: A");

            PhanLocale locale = Open();

            Assert.That(locale.TryGet("de", "a", out _), Is.False);
            Assert.That(locale.TryGet(null, "a", out _), Is.False);
            Assert.That(locale.TryGet("en", "b", out string text), Is.False);
            Assert.That(text, Is.Null);
        }

        [Test]
        public void TryGet_SameKeyInTwoFiles_LastFileWinsAndWarns()
        {
            WriteFile("locale/en.yaml", "a: File");
            WriteFile("locale/en/x.yaml", "a: Folder");

            AssertText(Open(), "en", "a", "Folder");
            AssertLog(PhanLogLevel.WARNING, "Text(a)", "x.yaml", "en.yaml");
        }

        [Test]
        public void TryGet_ContentKeyWithoutPrefix_IsSkippedAndWarns()
        {
            WriteFile("locale/en.yaml", "$.a: A\nmenu.start: Hack");

            PhanLocale locale = Open(true);

            AssertText(locale, "en", "$.a", "A");
            Assert.That(locale.TryGet("en", "menu.start", out _), Is.False);
            AssertLog(PhanLogLevel.WARNING, "Text(menu.start)", "en.yaml");
        }

        [Test]
        public void TryGet_LockedFile_IsSkippedAndLogged()
        {
            string path = WriteFile("locale/en.yaml", "a: A");
            WriteFile("locale/en/b.yaml", "b: B");

            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.None);
            PhanLocale locale = Open();

            AssertText(locale, "en", "b", "B");
            Assert.That(locale.TryGet("en", "a", out _), Is.False);
            AssertLog(PhanLogLevel.ERROR, "could not be read");
        }

        [Test]
        public void Save_NewContent_CreatesDefaultFileForFirstLanguage()
        {
            PhanLocale locale = Open(true);

            locale.Set("de", "$.name", "Erde");
            locale.Set("en", "$.name", "Earth");

            Assert.That(locale.DefaultLanguage, Is.EqualTo("de"));
            Assert.That(locale.Save(), Is.True);
            Assert.That(ListFiles("locale"), Is.EquivalentTo(new[] { "de.default.yaml", "en.yaml" }));
            AssertText(Open(true), "en", "$.name", "Earth");
            Assert.That(Open(true).DefaultLanguage, Is.EqualTo("de"));
        }

        [Test]
        public void Save_ChangedText_GoesBackToItsFileAndKeepsBackup()
        {
            WriteFile("locale/en.yaml", "$.a: A");
            WriteFile("locale/en/b.yaml", "# note\n$.b: B");

            PhanLocale locale = Open(true);
            locale.Set("en", "$.b", "New");

            Assert.That(locale.Save(), Is.True);
            Assert.That(ReadFile("locale/en/b.yaml").Trim(), Is.EqualTo("$.b: \"New\""));
            Assert.That(ReadFile("locale/en/b.yaml.bak"), Is.EqualTo("# note\n$.b: B"));
            Assert.That(ReadFile("locale/en.yaml"), Is.EqualTo("$.a: A"));
            Assert.That(ListFiles("locale"), Is.EquivalentTo(new[] { "en.yaml", "en/b.yaml", "en/b.yaml.bak" }));
        }

        [Test]
        public void Save_NewText_GoesToTheMainFile()
        {
            WriteFile("locale/en/b.yaml", "$.b: B");
            WriteFile("locale/fr.default.yaml", "$.a: A");

            PhanLocale locale = Open(true);
            locale.Set("en", "$.c", "C");
            locale.Set("fr", "$.c", "C");
            locale.Save();

            Assert.That(ReadFile("locale/en.yaml").Trim(), Is.EqualTo("$.c: \"C\""));
            Assert.That(ReadFile("locale/fr.default.yaml"), Does.Contain("$.a: \"A\"").And.Contain("$.c: \"C\""));
        }

        [Test]
        public void Save_Twice_WritesOnlyOnce()
        {
            PhanLocale locale = Open(true);
            locale.Set("en", "$.a", "A");
            locale.Save();
            WriteFile("locale/en.default.yaml", "changed outside");

            Assert.That(locale.Save(), Is.True);
            Assert.That(ReadFile("locale/en.default.yaml"), Is.EqualTo("changed outside"));
        }

        [Test]
        public void Save_LockedFile_FailsAndWorksLater()
        {
            string path = WriteFile("locale/en.yaml", "$.a: A");
            PhanLocale locale = Open(true);
            locale.Set("en", "$.a", "New");

            using (FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.None)) Assert.That(locale.Save(), Is.False);

            AssertLog(PhanLogLevel.ERROR, "could not be written");
            Assert.That(ReadFile("locale/en.yaml"), Is.EqualTo("$.a: A"));
            Assert.That(locale.Save(), Is.True);
            Assert.That(ReadFile("locale/en.yaml").Trim(), Is.EqualTo("$.a: \"New\""));
            Assert.That(ListFiles("locale"), Is.EquivalentTo(new[] { "en.yaml", "en.yaml.bak" }));
        }

        [Test]
        public void Remove_Text_IsGoneAfterSave()
        {
            WriteFile("locale/en.yaml", "$.a: A\n$.b: B");
            PhanLocale locale = Open(true);

            Assert.That(locale.Remove("en", "$.a"), Is.True);
            Assert.That(locale.Remove("en", "$.a"), Is.False);
            Assert.That(locale.Remove("de", "$.a"), Is.False);
            Assert.That(locale.Save(), Is.True);
            Assert.That(ReadFile("locale/en.yaml").Trim(), Is.EqualTo("$.b: \"B\""));
        }
    }
}
