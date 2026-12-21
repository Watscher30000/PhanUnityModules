using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanINIParserTests
    {
        private const string Source = "Config/Test.ini";

        private static readonly string NL = Environment.NewLine;

        private static Dictionary<string, PhanINISection> Read(string text) => PhanINIParser.Read(new StringReader(text), Source);

        private static string Write(params PhanINISection[] sections)
        {
            StringBuilder builder = new();
            PhanINIParser.Write(sections, builder);
            return builder.ToString();
        }

        private static string Value(PhanINISection section, string key) => section.GetEntry(key)?.Value;

        private static PhanINISection Section(string name, params (string Key, string Value)[] entries)
        {
            PhanINISection section = new(name);
            foreach ((string key, string value) in entries) section.SetEntry(new PhanINIEntry(key, value));
            return section;
        }

        [Test]
        public void Read_EmptyText_ReturnsNoSections()
        {
            Assert.That(Read(""), Is.Empty);
        }

        [Test]
        public void Read_OneSection_ReturnsItsEntries()
        {
            var result = Read("[Logging]\nLevel=Info\nFolder=Logs\n");

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "LOGGING" }));
            Assert.That(Value(result["LOGGING"], "level"), Is.EqualTo("Info"));
            Assert.That(Value(result["LOGGING"], "folder"), Is.EqualTo("Logs"));
        }

        [Test]
        public void Read_TwoSections_ReturnsBoth()
        {
            var result = Read("[A]\nX=1\n[B]\nY=2\n");

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "A", "B" }));
            Assert.That(Value(result["A"], "x"), Is.EqualTo("1"));
            Assert.That(Value(result["B"], "y"), Is.EqualTo("2"));
        }

        [Test]
        public void Read_LastLineWithoutNewline_IsRead()
        {
            var result = Read("[Logging]\nLevel=Info");

            Assert.That(Value(result["LOGGING"], "level"), Is.EqualTo("Info"));
        }

        [Test]
        public void Read_WindowsLineEndings_AreHandled()
        {
            var result = Read("[Logging]\r\nLevel=Info\r\n");

            Assert.That(Value(result["LOGGING"], "level"), Is.EqualTo("Info"));
        }

        [Test]
        public void Read_KeysAndValues_AreTrimmed()
        {
            var result = Read("[Logging]\n  Folder  =  Logs  \n");

            Assert.That(Value(result["LOGGING"], "folder"), Is.EqualTo("Logs"));
        }

        [Test]
        public void Read_ValueContainingEquals_SplitsAtFirstEquals()
        {
            var result = Read("[A]\nUrl=a=b=c\n");

            Assert.That(Value(result["A"], "url"), Is.EqualTo("a=b=c"));
        }

        [Test]
        public void Read_HashCommentLine_IsSkipped()
        {
            var result = Read("# top\n[A]\n# Key=1\nKey=2\n");

            Assert.That(result["A"].EntryDict.Count, Is.EqualTo(1));
            Assert.That(Value(result["A"], "key"), Is.EqualTo("2"));
        }

        [Test]
        public void Read_IndentedCommentLine_IsSkipped()
        {
            var result = Read("[A]\n   # Key=1\nOther=2\n");

            Assert.That(result["A"].ContainsEntry("key"), Is.False);
            Assert.That(result["A"].EntryDict.Count, Is.EqualTo(1));
        }

        [Test]
        public void Read_ValueStartingWithHash_IsKept()
        {
            var result = Read("[A]\nColor=#FF0000\n");

            Assert.That(Value(result["A"], "color"), Is.EqualTo("#FF0000"));
        }

        [Test]
        public void Read_SemicolonLine_IsReadAsEntry()
        {
            var result = Read("[A]\n; Key=1\nKey=2\n");

            Assert.That(result["A"].EntryDict.Count, Is.EqualTo(2));
            Assert.That(Value(result["A"], "; key"), Is.EqualTo("1"));
            Assert.That(Value(result["A"], "key"), Is.EqualTo("2"));
        }

        [Test]
        public void Read_BlankLines_AreIgnored()
        {
            var result = Read("\n[A]\n\nX=1\n\n[B]\n\nY=2\n\n");

            Assert.That(Value(result["A"], "x"), Is.EqualTo("1"));
            Assert.That(Value(result["B"], "y"), Is.EqualTo("2"));
        }

        [Test]
        public void Read_EntryOutsideSection_IsSkipped()
        {
            var result = Read("Key=0\n[A]\nKey=1\n");

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "A" }));
            Assert.That(Value(result["A"], "key"), Is.EqualTo("1"));
        }

        [Test]
        public void Read_LineWithoutEquals_IsSkipped()
        {
            var result = Read("[A]\noops\nKey=1\n");

            Assert.That(result["A"].EntryDict.Count, Is.EqualTo(1));
            Assert.That(Value(result["A"], "key"), Is.EqualTo("1"));
        }

        [Test]
        public void Read_InvalidSectionHeader_SkipsItsEntries()
        {
            var result = Read("[A]\nX=1\n[]\nLost=2\n[B]\nY=3\n");

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "A", "B" }));
            Assert.That(result["A"].ContainsEntry("lost"), Is.False);
            Assert.That(Value(result["B"], "y"), Is.EqualTo("3"));
        }

        [Test]
        public void Read_Entry_KeepsFileAndLine()
        {
            var result = Read("# comment\n[A]\n\nKey=1\n");
            PhanINIEntry entry = result["A"].GetEntry("key").Value;

            Assert.That(entry.FileName, Is.EqualTo(Source));
            Assert.That(entry.LineNumber, Is.EqualTo(4u));
            Assert.That(result["A"].LineNumber, Is.EqualTo(2u));
        }

        [Test]
        public void Read_BlankKey_IsSkipped()
        {
            var result = Read("[A]\n  = 1\nKey=2\n");

            Assert.That(result["A"].EntryDict.Keys, Is.EquivalentTo(new[] { "key" }));
        }

        [Test]
        public void Read_BlankSectionName_SkipsItsEntries()
        {
            var result = Read("[   ]\nLost=1\n[A]\nKey=2\n");

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "A" }));
        }

        [Test]
        public void Read_SectionNameWithSpaces_IsTrimmed()
        {
            var result = Read("[ Logging ]\nLevel=Info\n");

            Assert.That(result.ContainsKey("LOGGING"), Is.True);
        }

        [Test]
        public void Read_SameSectionTwice_MergesEntries()
        {
            var result = Read("[A]\nX=1\n[B]\nY=2\n[A]\nZ=3\n");

            Assert.That(Value(result["A"], "x"), Is.EqualTo("1"));
            Assert.That(Value(result["A"], "z"), Is.EqualTo("3"));
        }

        [Test]
        public void Read_SameKeyTwice_LastValueWins()
        {
            var result = Read("[A]\nKey=1\nKey=2\n");

            Assert.That(Value(result["A"], "key"), Is.EqualTo("2"));
        }

        [Test]
        public void Read_SectionNamesUppercased_KeysLowercased()
        {
            var result = Read("[Logging]\nLevel=Info\n");

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "LOGGING" }));
            Assert.That(result["LOGGING"].EntryDict.Keys, Is.EquivalentTo(new[] { "level" }));
            Assert.That(Value(result["LOGGING"], "level"), Is.EqualTo("Info"));
        }

        [Test]
        public void Read_EmptyValue_IsKeptAsNull()
        {
            var result = Read("[A]\nKey=\n");

            Assert.That(result["A"].ContainsEntry("key"), Is.True);
            Assert.That(Value(result["A"], "key"), Is.Null);
        }

        [Test]
        public void Write_SectionWithEntries_WritesHeaderEntriesAndBlankLine()
        {
            string text = Write(Section("Logging", ("Level", "Info"), ("Folder", "Logs")));

            Assert.That(text, Is.EqualTo("[LOGGING]" + NL + "level = Info" + NL + "folder = Logs" + NL + NL));
        }

        [Test]
        public void Write_SectionWithoutName_IsSkipped()
        {
            string text = Write(Section("", ("Lost", "1")), Section("A", ("Key", "1")));

            Assert.That(text, Is.EqualTo("[A]" + NL + "key = 1" + NL + NL));
        }

        [Test]
        public void Write_SectionWithoutValues_IsSkipped()
        {
            string text = Write(Section("Empty", ("Lost", null), ("Gone", "")), Section("None"), Section("A", ("Key", "1")));

            Assert.That(text, Is.EqualTo("[A]" + NL + "key = 1" + NL + NL));
        }

        [Test]
        public void Write_EntryWithoutValue_IsSkipped()
        {
            StringBuilder builder = new();

            PhanINIParser.Write(new[] { Section("A", ("Lost", null), ("Key", "1"), ("Gone", "")) }, builder, true);
            string text = builder.ToString();

            Assert.That(text, Does.Contain("key = 1"));
            Assert.That(text, Does.Not.Contain("lost"));
            Assert.That(text, Does.Not.Contain("gone"));
            Assert.That(text.Split('#'), Has.Length.EqualTo(4));
        }

        [Test]
        public void Write_ThenRead_ReturnsSameSectionsAndValues()
        {
            string text = Write(
                Section("Logging", ("Level", "Info"), ("Folder", "Logs")),
                Section("Paths", ("Data", "Data/Main"), ("Url", "a=b")));

            var result = Read(text);

            Assert.That(result.Keys, Is.EquivalentTo(new[] { "LOGGING", "PATHS" }));
            Assert.That(Value(result["LOGGING"], "level"), Is.EqualTo("Info"));
            Assert.That(Value(result["LOGGING"], "folder"), Is.EqualTo("Logs"));
            Assert.That(Value(result["PATHS"], "data"), Is.EqualTo("Data/Main"));
            Assert.That(Value(result["PATHS"], "url"), Is.EqualTo("a=b"));
        }

        [Test]
        public void ExtractStringBetweenCharacters_ReturnsInnerText()
        {
            Assert.That(PhanINIParser.ExtractStringBetweenCharacters("[Logging]", '[', ']'), Is.EqualTo("Logging"));
        }

        [Test]
        public void ExtractStringBetweenCharacters_MissingEnd_ReturnsEmpty()
        {
            Assert.That(PhanINIParser.ExtractStringBetweenCharacters("[Logging", '[', ']'), Is.Empty);
        }
    }
}
