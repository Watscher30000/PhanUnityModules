using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net.Tests
{
    public class PhanYAMLParserTests
    {
        private const string Source = "locale/en.yaml";

        private static readonly string NL = Environment.NewLine;

        private List<KeyValuePair<PhanLogLevel, string>> _lines;

        [SetUp]
        public void SetUp()
        {
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanConfigHub.Clear();

            _lines = new();
            PhanLogHub.LogEvent += OnLog;
            PhanLogHub.BootUp();
            _lines.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
        }

        private void OnLog(PhanLogLevel level, string line) => _lines.Add(new(level, line));

        private static Dictionary<string, string> Read(string text) => PhanYAMLParser.Read(new StringReader(text), Source);

        private static string Write(params (string Key, string Text)[] texts)
        {
            List<KeyValuePair<string, string>> text_list = new();
            StringBuilder builder = new();

            foreach ((string key, string text) in texts) text_list.Add(new(key, text));
            PhanYAMLParser.Write(text_list, builder);

            return builder.ToString();
        }

        private void AssertTexts(string yaml, params (string Key, string Text)[] texts)
        {
            Dictionary<string, string> expected = new();
            foreach ((string key, string text) in texts) expected.Add(key, text);

            Assert.That(Read(yaml), Is.EquivalentTo(expected));
        }

        private void AssertNoLogs() => Assert.That(_lines, Is.Empty);

        private void AssertLog(PhanLogLevel level, string message, int line_number, params object[] parameters)
        {
            Assert.That(_lines, Has.Count.EqualTo(1));
            Assert.That(_lines[0].Key, Is.EqualTo(level));
            Assert.That(_lines[0].Value, Does.Contain(string.Format(message, parameters)));
            Assert.That(_lines[0].Value, Does.Contain($"({Source}:{line_number})"));
        }

        [TestCase("")]
        [TestCase("\n\n")]
        [TestCase("# only a comment\n   # and another\n")]
        public void Read_NoTexts_ReturnsEmpty(string yaml)
        {
            Assert.That(Read(yaml), Is.Empty);
            AssertNoLogs();
        }

        [Test]
        public void Read_FlatKeys_ReturnsTexts()
        {
            AssertTexts("menu.start: Start game\nmenu.quit: Quit\n", ("menu.start", "Start game"), ("menu.quit", "Quit"));
            AssertNoLogs();
        }

        [Test]
        public void Read_NestedKeys_AreJoinedWithDots()
        {
            AssertTexts(
                "$:\n  name: Earth\n  city:\n    4:\n      name: Atlantis\n    5:\n      name: Avalon\nmenu:\n    start: Start\n",
                ("$.name", "Earth"), ("$.city.4.name", "Atlantis"), ("$.city.5.name", "Avalon"), ("menu.start", "Start"));
            AssertNoLogs();
        }

        [Test]
        public void Read_NestedAndFlatKeys_CanBeMixed()
        {
            AssertTexts("$.city:\n  4.name: Atlantis\n$.name: Earth\n", ("$.city.4.name", "Atlantis"), ("$.name", "Earth"));
            AssertNoLogs();
        }

        [Test]
        public void Read_IndentedFile_IsRead()
        {
            AssertTexts("  a: One\n  b: Two\n", ("a", "One"), ("b", "Two"));
            AssertNoLogs();
        }

        [Test]
        public void Read_WindowsLineEndingsAndNoLastLineBreak_AreHandled()
        {
            AssertTexts("a:\r\n  b: One\r\nc: Two", ("a.b", "One"), ("c", "Two"));
            AssertNoLogs();
        }

        [Test]
        public void Read_Keys_AreLowerCase()
        {
            AssertTexts("Menu:\n  Start: Start Game\n", ("menu.start", "Start Game"));
        }

        [Test]
        public void Read_KeysInTurkishCulture_AreLowerCaseInvariant()
        {
            CultureInfo culture = Thread.CurrentThread.CurrentCulture;

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                AssertTexts("TITLE: Hi\n", ("title", "Hi"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = culture;
            }
        }

        [Test]
        public void Read_QuotedKey_IsRead()
        {
            AssertTexts("\"no\": No\n'yes': Yes\n", ("no", "No"), ("yes", "Yes"));
            AssertNoLogs();
        }

        [Test]
        public void Read_Comments_AreRemoved()
        {
            AssertTexts(
                "# top\na: One # note\n  # indented\nb: \"Two\" # note\nc: 'Three'  # note\ngroup: # note\n  d: Four\n",
                ("a", "One"), ("b", "Two"), ("c", "Three"), ("group.d", "Four"));
            AssertNoLogs();
        }

        [Test]
        public void Read_HashInsideText_IsKept()
        {
            AssertTexts("a: Room#5\nb: \"Room # 5\"\n", ("a", "Room#5"), ("b", "Room # 5"));
            AssertNoLogs();
        }

        [Test]
        public void Read_PlainText_KeepsColonsQuotesAndBraces()
        {
            AssertTexts("a: 12:30\nb: It's {name}'s \"turn\"\nc: -5\n", ("a", "12:30"), ("b", "It's {name}'s \"turn\""), ("c", "-5"));
            AssertNoLogs();
        }

        [Test]
        public void Read_SingleQuotes_KeepBackslashAndUnescapeQuote()
        {
            AssertTexts("a: 'It''s C:\\new'\n", ("a", "It's C:\\new"));
            AssertNoLogs();
        }

        [Test]
        public void Read_DoubleQuotes_UnescapeText()
        {
            AssertTexts("a: \"1\\n2\\t3 \\\"x\\\" \\\\ \\xE4 \\u00FC\"\n", ("a", "1\n2\t3 \"x\" \\ \u00E4 \u00FC"));
            AssertNoLogs();
        }

        [Test]
        public void Read_QuotedText_KeepsSpacesAndPlaceholders()
        {
            AssertTexts("a: \"  {count} {apple:count}: ok \"\n", ("a", "  {count} {apple:count}: ok "));
            AssertNoLogs();
        }

        [Test]
        public void Read_EmptyValue_ReturnsNoText()
        {
            AssertTexts("a:\nb: # todo\nc: Three\n", ("c", "Three"));
            AssertNoLogs();
        }

        [TestCase("a: \"\"\n")]
        [TestCase("a: ''\n")]
        public void Read_EmptyQuotes_ReturnsEmptyText(string yaml)
        {
            AssertTexts(yaml, ("a", ""));
            AssertNoLogs();
        }

        [TestCase("|")]
        [TestCase("|-")]
        public void Read_Block_KeepsLinesAndDropsLastLineBreaks(string identifier)
        {
            AssertTexts($"a: {identifier}\n  One: # 1\n\n    Two\n  Three\n\nb: Next\n", ("a", "One: # 1\n\n  Two\nThree"), ("b", "Next"));
            AssertNoLogs();
        }

        [Test]
        public void Read_BlockInsideGroup_EndsAtNextKey()
        {
            AssertTexts("g:\n  a: |\n    One\n    Two\n  b: Next\n", ("g.a", "One\nTwo"), ("g.b", "Next"));
            AssertNoLogs();
        }

        [Test]
        public void Read_BlockAtEndOfFile_IsRead()
        {
            AssertTexts("a: |\n  One\n  Two", ("a", "One\nTwo"));
            AssertNoLogs();
        }

        [TestCase("no separator")]
        [TestCase("a:One")]
        [TestCase(": One")]
        [TestCase("- One")]
        [TestCase("{a: One}")]
        [TestCase("\"a: One")]
        [TestCase("\"a\"b: One")]
        public void Read_InvalidLine_IsSkippedAndLogged(string line)
        {
            AssertTexts($"first: 1\n{line}\nlast: 2\n", ("first", "1"), ("last", "2"));
            AssertLog(PhanLogLevel.ERROR, PhanYAMLParser.FORMAT_ERROR_LOG, 2);
        }

        [TestCase("{name} wins")]
        [TestCase("[One, Two]")]
        [TestCase("*alias")]
        [TestCase("%d")]
        [TestCase("> folded")]
        [TestCase("- One")]
        [TestCase("Note: One")]
        [TestCase("One:")]
        [TestCase("\"One")]
        [TestCase("'One")]
        [TestCase("\"One\" Two")]
        [TestCase("\"\\q\"")]
        [TestCase("\"\\u12\"")]
        [TestCase("\"\\uZZZZ\"")]
        public void Read_InvalidText_IsSkippedAndLogged(string value)
        {
            AssertTexts($"first: 1\nBad: {value}\nlast: 2\n", ("first", "1"), ("last", "2"));
            AssertLog(PhanLogLevel.ERROR, PhanYAMLParser.TEXT_ERROR_LOG, 2, "bad");
        }

        [Test]
        public void Read_WrappedText_KeepsFirstLineAndLogsRest()
        {
            AssertTexts("a: One\n  two\n  three\nb: Next\n", ("a", "One"), ("b", "Next"));
            Assert.That(_lines, Is.Not.Empty);
            Assert.That(_lines[0].Key, Is.EqualTo(PhanLogLevel.ERROR));
            Assert.That(_lines[0].Value, Does.Contain(PhanYAMLParser.INDENT_ERROR_LOG));
            Assert.That(_lines[0].Value, Does.Contain($"({Source}:2)"));
        }

        [Test]
        public void Read_WrongIndent_SkipsLineAndEverythingBelowIt()
        {
            AssertTexts("g:\n    a: One\n  b:\n    c: Lost\nd: Two\n", ("g.a", "One"), ("d", "Two"));
            AssertLog(PhanLogLevel.ERROR, PhanYAMLParser.INDENT_ERROR_LOG, 3);
        }

        [Test]
        public void Read_TabIndent_IsSkippedAndLogged()
        {
            AssertTexts("g:\n\ta: Lost\nb: Two\n", ("b", "Two"));
            AssertLog(PhanLogLevel.ERROR, PhanYAMLParser.INDENT_ERROR_LOG, 2);
        }

        [Test]
        public void Read_InvalidGroup_SkipsItsTexts()
        {
            AssertTexts("[g]:\n  a: Lost\n  b: Lost\nc: Kept\n", ("c", "Kept"));
            AssertLog(PhanLogLevel.ERROR, PhanYAMLParser.FORMAT_ERROR_LOG, 1);
        }

        [Test]
        public void Read_DocumentStart_IsLoggedAndRestIsRead()
        {
            AssertTexts("---\na: One\n", ("a", "One"));
            AssertLog(PhanLogLevel.ERROR, PhanYAMLParser.FORMAT_ERROR_LOG, 1);
        }

        [Test]
        public void Read_DuplicateKey_LastOneWinsAndWarns()
        {
            AssertTexts("a.b: One\na:\n  B: Two\n", ("a.b", "Two"));
            AssertLog(PhanLogLevel.WARNING, PhanYAMLParser.DUPLICATE_WARNING_LOG, 3, "a.b");
        }

        [Test]
        public void Write_Texts_WritesOneQuotedLineEach()
        {
            Assert.That(Write(("$.name", "Earth"), ("$.city.4.name", "Atlantis")), Is.EqualTo("$.name: \"Earth\"" + NL + "$.city.4.name: \"Atlantis\"" + NL));
            AssertNoLogs();
        }

        [Test]
        public void Write_SpecialCharacters_AreEscaped()
        {
            Assert.That(Write(("a", "1\n2\t\"\\\r\u00E4")), Is.EqualTo("a: \"1\\n2\\t\\\"\\\\\\u000D\u00E4\"" + NL));
        }

        [Test]
        public void Write_NullText_IsLeftOutAndEmptyTextIsKept()
        {
            Assert.That(Write(("a", null), ("b", "")), Is.EqualTo("b: \"\"" + NL));
            AssertNoLogs();
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("a: b")]
        [TestCase("a #b")]
        [TestCase("{a}")]
        [TestCase("a:")]
        public void Write_InvalidKey_IsLeftOutAndLogged(string key)
        {
            Assert.That(Write((key, "Lost"), ("a", "Kept")), Is.EqualTo("a: \"Kept\"" + NL));
            Assert.That(_lines, Has.Count.EqualTo(1));
            Assert.That(_lines[0].Key, Is.EqualTo(PhanLogLevel.ERROR));
            Assert.That(_lines[0].Value, Does.Contain(string.Format(PhanYAMLParser.KEY_ERROR_LOG, key)));
        }

        [TestCase("Plain")]
        [TestCase("")]
        [TestCase("  spaces  ")]
        [TestCase("Note: {count} # 5")]
        [TestCase("One\n\n  Two\n")]
        [TestCase("\r\n\t\\n \"x\" 'y' \0 \u0085 \u001B")]
        [TestCase("\u00C4\u00F6\u00DF \u65E5\u672C\u8A9E \uD83D\uDE00")]
        public void Write_ThenRead_ReturnsSameText(string text)
        {
            AssertTexts(Write(("$.text", text), ("b", "Next")), ("$.text", text), ("b", "Next"));
            AssertNoLogs();
        }
    }
}
