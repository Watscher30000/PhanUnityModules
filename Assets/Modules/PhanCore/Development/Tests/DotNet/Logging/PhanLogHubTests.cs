using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanLogHubTests
    {
        private string _root;
        private string _static;
        private string _dynamic;
        private List<KeyValuePair<PhanLogLevel, string>> _lines;

        private string LogFolder => Path.Combine(_dynamic, "Log");

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "PhanLogHubTests", Guid.NewGuid().ToString("N"));
            _static = Path.Combine(_root, "static");
            _dynamic = Path.Combine(_root, "dynamic");
            Directory.CreateDirectory(Path.Combine(_static, PhanConfigHub.STATIC_FOLDER_NAME));

            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanConfigHub.Clear();

            _lines = new();
            PhanLogHub.LogEvent += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanConfigHub.Clear();
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private void OnLog(PhanLogLevel level, string line) => _lines.Add(new(level, line));

        private void LoadConfig(string logging)
        {
            File.WriteAllText(Path.Combine(_static, PhanConfigHub.STATIC_FOLDER_NAME, "Logging.ini"), "[Logging]\n" + logging);
            PhanConfigHub.Load(_static, _dynamic);
        }

        private void Boot(string logging)
        {
            LoadConfig(logging);
            PhanLogHub.BootUp();
            _lines.Clear();
        }

        private string ReadLogFile() => File.ReadAllText(Directory.GetFiles(LogFolder, "*" + PhanLogHub.FILE_EXTENSION)[0]);

        [Test]
        public void BootUp_SetsIsBooted_ShutDown_ResetsIt()
        {
            Boot("Level=1\n");

            Assert.That(PhanLogHub.IsBooted, Is.True);

            PhanLogHub.ShutDown();

            Assert.That(PhanLogHub.IsBooted, Is.False);
        }

        [Test]
        public void BootUp_ReadsLevelFromConfig()
        {
            Boot("Level=3\n");

            Assert.That(PhanLogHub.LevelFilter, Is.EqualTo(PhanLogLevel.ERROR));
        }

        [Test]
        public void BootUp_OutOfRangeLevel_KeepsLevelAndWarns()
        {
            Boot("Level=1\n");
            PhanLogHub.ShutDown();
            LoadConfig("Level=9\n");

            PhanLogHub.BootUp();

            Assert.That(PhanLogHub.LevelFilter, Is.EqualTo(PhanLogLevel.INFO));
            Assert.That(_lines, Has.Exactly(1).Matches<KeyValuePair<PhanLogLevel, string>>(
                entry => entry.Key == PhanLogLevel.WARNING && entry.Value.Contains("Level(9) is unknown: Keeping Level(INFO)")));
        }

        [Test]
        public void BootUp_CreatesLogFileInConfiguredFolder()
        {
            Boot("Level=1\nFolder=Log\n");

            Assert.That(Directory.GetFiles(LogFolder, "*" + PhanLogHub.FILE_EXTENSION), Has.Length.EqualTo(1));
        }

        [Test]
        public void BootUp_WithoutFolder_LogsNothing()
        {
            LoadConfig("Level=1\n");

            PhanLogHub.BootUp();

            Assert.That(_lines, Is.Empty);
        }

        [Test]
        public void BootUp_WithoutLoggingSection_LogsNothing()
        {
            PhanLogHub.BootUp();

            Assert.That(_lines, Is.Empty);
            Assert.That(PhanLogHub.LevelFilter, Is.EqualTo(PhanLogLevel.INFO));
        }

        [Test]
        public void BootUp_WithoutFolder_CreatesNoFile()
        {
            Boot("Level=1\n");

            Assert.That(Directory.Exists(LogFolder), Is.False);
        }

        [Test]
        public void Log_BeforeBootUp_IsQueuedUntilBootUp()
        {
            LoadConfig("Level=1\n");

            PhanLogHub.Info("early");

            Assert.That(_lines, Is.Empty);

            PhanLogHub.BootUp();

            Assert.That(_lines.Exists(entry => entry.Value.EndsWith("[INFO] early")), Is.True);
        }

        [Test]
        public void FlushQueue_DropsLinesBelowLevelFromConfig()
        {
            LoadConfig("Level=2\n");
            PhanLogHub.Info("dropped");

            PhanLogHub.BootUp();

            Assert.That(_lines.Exists(entry => entry.Value.Contains("dropped")), Is.False);
        }

        [Test]
        public void FlushQueue_PublishesDebugWhenConfigAllowsIt()
        {
            LoadConfig("Level=0\n");
            PhanLogHub.Debug("kept");

            PhanLogHub.BootUp();

            Assert.That(_lines.Exists(entry => entry.Key == PhanLogLevel.DEBUG && entry.Value.Contains("kept")), Is.True);
        }

        [Test]
        public void Log_AfterBootUp_FiltersBelowLevel()
        {
            Boot("Level=2\n");

            PhanLogHub.Info("hidden");
            PhanLogHub.Warning("shown");

            Assert.That(_lines, Has.Count.EqualTo(1));
            Assert.That(_lines[0].Key, Is.EqualTo(PhanLogLevel.WARNING));
            Assert.That(_lines[0].Value, Does.EndWith("[WARNING] shown"));
        }

        [Test]
        public void Log_FormatsLevelTypeAndParameters()
        {
            Boot("Level=1\n");

            PhanLogHub.Error("Value {0} of {1}", typeof(PhanLogHubTests), 42, "x");

            Assert.That(_lines[0].Value, Does.EndWith("[ERROR] PhanLogHubTests: Value 42 of x"));
        }

        [Test]
        public void Log_StartsWithTimestamp()
        {
            Boot("Level=1\n");

            PhanLogHub.Info("time");

            Assert.That(_lines[0].Value, Does.Match(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} \[INFO\] time$"));
        }

        [Test]
        public void Log_WithoutParameters_KeepsBracesAsText()
        {
            Boot("Level=1\n");

            PhanLogHub.Info("{not a format}");

            Assert.That(_lines[0].Value, Does.EndWith("[INFO] {not a format}"));
        }

        [Test]
        public void LogAt_AppendsLocation()
        {
            Boot("Level=1\n");

            PhanLogHub.WarningAt("Bad entry {0}", typeof(PhanLogHubTests), "user.ini", 7, "Key");

            Assert.That(_lines[0].Value, Does.EndWith("[WARNING] PhanLogHubTests: Bad entry Key (user.ini:7)"));
        }

        [Test]
        public void Error_WithException_AppendsStackTrace()
        {
            Boot("Level=1\n");

            try { throw new InvalidOperationException("boom"); }
            catch (Exception exception) { PhanLogHub.Error(exception, "Failed", typeof(PhanLogHubTests)); }

            string line = _lines[0].Value;

            Assert.That(line, Does.Contain("[ERROR] PhanLogHubTests: Failed" + Environment.NewLine));
            Assert.That(line, Does.Contain("System.InvalidOperationException: boom"));
            Assert.That(line, Does.Contain(nameof(Error_WithException_AppendsStackTrace)));
        }

        [Test]
        public void Fatal_WithException_FormatsParameters()
        {
            Boot("Level=1\n");

            PhanLogHub.Fatal(new ArgumentException("bad"), "Code {0}", 7);

            Assert.That(_lines[0].Key, Is.EqualTo(PhanLogLevel.FATAL));
            Assert.That(_lines[0].Value, Does.Contain("[FATAL] Code 7" + Environment.NewLine + "System.ArgumentException: bad"));
        }

        [Test]
        public void ShutDown_ClosesFileWithWrittenLines()
        {
            Boot("Level=1\nFolder=Log\n");

            PhanLogHub.Info("to file");
            PhanLogHub.ShutDown();

            Assert.That(ReadLogFile(), Does.Contain("[INFO] to file"));
        }

        [Test]
        public void Log_AfterShutDown_IsQueuedAgain()
        {
            Boot("Level=1\n");
            PhanLogHub.ShutDown();

            PhanLogHub.Info("later");

            Assert.That(_lines, Is.Empty);
        }

        [Test]
        public void Clear_DropsQueuedLines()
        {
            PhanLogHub.Info("old session");

            PhanLogHub.Clear();
            LoadConfig("Level=1\n");
            PhanLogHub.BootUp();

            Assert.That(_lines, Has.None.Matches<KeyValuePair<PhanLogLevel, string>>(entry => entry.Value.Contains("old session")));
        }

        [Test]
        public void Clear_ResetsLevelToInfo()
        {
            Boot("Level=3\n");
            PhanLogHub.ShutDown();

            PhanLogHub.Clear();

            Assert.That(PhanLogHub.LevelFilter, Is.EqualTo(PhanLogLevel.INFO));
        }

        [Test]
        public void Clear_KeepsLogEventSubscribers()
        {
            PhanLogHub.Clear();
            Boot("Level=1\n");

            PhanLogHub.Info("still heard");

            Assert.That(_lines, Has.Exactly(1).Matches<KeyValuePair<PhanLogLevel, string>>(entry => entry.Value.Contains("still heard")));
        }
    }
}
