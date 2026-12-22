using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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

        private string PeekLogFile()
        {
            using FileStream stream = new(Directory.GetFiles(LogFolder, "*" + PhanLogHub.FILE_EXTENSION)[0], FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader reader = new(stream);
            return reader.ReadToEnd();
        }

        private string[] CreateOldLogFiles(int count)
        {
            string[] path_array = new string[count];

            Directory.CreateDirectory(LogFolder);

            for (int i = 0; i < count; i++)
            {
                path_array[i] = Path.Combine(LogFolder, $"2020-01-01_00-00-0{i + 1}" + PhanLogHub.FILE_EXTENSION);
                File.WriteAllText(path_array[i], "old");
            }

            return path_array;
        }

        private string[] GetLogFiles() => Directory.GetFiles(LogFolder, "*" + PhanLogHub.FILE_EXTENSION);

        private static void BreakLogFile(int batch_size = 0)
        {
            MemoryStream stream = new();
            StreamWriter writer = new(stream);
            stream.Dispose();

            typeof(PhanLogHub).GetField("Writer", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, writer);
            typeof(PhanLogHub).GetField("BatchSize", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, batch_size);
        }

        private void AssertFileErrorLoggedOnce()
            => Assert.That(_lines, Has.Exactly(1).Matches<KeyValuePair<PhanLogLevel, string>>(entry => entry.Value.Contains(PhanLogHub.FILE_ERROR_LOG)));

        private static void ThrowOnLog(PhanLogLevel level, string line) => throw new InvalidOperationException("handler failed");

        private static string RequireHomePath()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrEmpty(home)) Assert.Ignore("No home folder on this platform");

            return home;
        }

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
        public void BootUp_UnusableFolder_DoesNotThrowAndBoots()
        {
            LoadConfig("Level=1\nFolder=Log\n");
            Directory.CreateDirectory(_dynamic);
            File.WriteAllText(LogFolder, string.Empty);

            Assert.DoesNotThrow(() => PhanLogHub.BootUp());

            Assert.That(PhanLogHub.IsBooted, Is.True);
        }

        [Test]
        public void BootUp_UnusableFolder_LogsErrorAndKeepsPublishing()
        {
            LoadConfig("Level=1\nFolder=Log\n");
            Directory.CreateDirectory(_dynamic);
            File.WriteAllText(LogFolder, string.Empty);

            PhanLogHub.BootUp();
            PhanLogHub.Info("after");

            Assert.That(_lines, Has.Exactly(1).Matches<KeyValuePair<PhanLogLevel, string>>(
                entry => entry.Key == PhanLogLevel.ERROR && entry.Value.Contains("could not be opened: Logging without file")));
            Assert.That(_lines[_lines.Count - 1].Value, Does.EndWith("[INFO] after"));
        }

        [Test]
        public void BootUp_FileCount_DeletesOldestFiles()
        {
            string[] old_array = CreateOldLogFiles(5);

            Boot("Level=1\nFolder=Log\nFileCount=3\n");

            Assert.That(GetLogFiles(), Has.Length.EqualTo(3));
            Assert.That(File.Exists(old_array[0]), Is.False);
            Assert.That(File.Exists(old_array[1]), Is.False);
            Assert.That(File.Exists(old_array[2]), Is.False);
            Assert.That(File.Exists(old_array[3]), Is.True);
            Assert.That(File.Exists(old_array[4]), Is.True);
        }

        [Test]
        public void BootUp_FileCountZero_KeepsAllFiles()
        {
            CreateOldLogFiles(5);

            Boot("Level=1\nFolder=Log\nFileCount=0\n");

            Assert.That(GetLogFiles(), Has.Length.EqualTo(6));
        }

        [Test]
        public void BootUp_WithoutFileCount_KeepsAllFiles()
        {
            CreateOldLogFiles(5);

            Boot("Level=1\nFolder=Log\n");

            Assert.That(GetLogFiles(), Has.Length.EqualTo(6));
        }

        [Test]
        public void BootUp_FileCount_KeepsForeignFiles()
        {
            CreateOldLogFiles(2);
            string foreign_path = Path.Combine(LogFolder, "notes" + PhanLogHub.FILE_EXTENSION);
            File.WriteAllText(foreign_path, "keep");

            Boot("Level=1\nFolder=Log\nFileCount=1\n");

            Assert.That(File.Exists(foreign_path), Is.True);
            Assert.That(GetLogFiles(), Has.Length.EqualTo(2));
        }

        [Test]
        public void BootUp_FileCount_AfterFilesDeletedOutsideRuntime_KeepsRemaining()
        {
            string[] old_array = CreateOldLogFiles(5);
            File.Delete(old_array[0]);
            File.Delete(old_array[2]);
            File.Delete(old_array[4]);

            Assert.DoesNotThrow(() => Boot("Level=1\nFolder=Log\nFileCount=3\n"));

            Assert.That(GetLogFiles(), Has.Length.EqualTo(3));
            Assert.That(File.Exists(old_array[1]), Is.True);
            Assert.That(File.Exists(old_array[3]), Is.True);
        }

        [Test]
        public void BootUp_FolderDeletedOutsideRuntime_CreatesItAgain()
        {
            Boot("Level=1\nFolder=Log\nFileCount=3\n");
            PhanLogHub.ShutDown();
            Directory.Delete(LogFolder, true);

            PhanLogHub.BootUp();
            PhanLogHub.Info("recreated");
            PhanLogHub.ShutDown();

            Assert.That(GetLogFiles(), Has.Length.EqualTo(1));
            Assert.That(ReadLogFile(), Does.Contain("[INFO] recreated"));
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
        public void Log_BelowBatchSize_IsNotInFileYet()
        {
            Boot("Level=1\nFolder=Log\nBatchSize=3\n");

            PhanLogHub.Info("first");
            PhanLogHub.Info("second");

            Assert.That(PeekLogFile(), Does.Not.Contain("[INFO] first"));
            Assert.That(_lines, Has.Count.EqualTo(2));
        }

        [Test]
        public void Log_ReachingBatchSize_WritesBatch()
        {
            Boot("Level=1\nFolder=Log\nBatchSize=3\n");

            PhanLogHub.Info("first");
            PhanLogHub.Info("second");
            PhanLogHub.Info("third");
            string file = PeekLogFile();

            Assert.That(file, Does.Contain("[INFO] first"));
            Assert.That(file, Does.Contain("[INFO] third"));
        }

        [Test]
        public void Error_IsWrittenImmediately()
        {
            Boot("Level=1\nFolder=Log\nBatchSize=50\n");

            PhanLogHub.Info("before");
            PhanLogHub.Error("boom");
            string file = PeekLogFile();

            Assert.That(file, Does.Contain("[INFO] before"));
            Assert.That(file, Does.Contain("[ERROR] boom"));
        }

        [Test]
        public void Flush_WritesPooledLines()
        {
            Boot("Level=1\nFolder=Log\nBatchSize=50\n");

            PhanLogHub.Info("pooled");
            PhanLogHub.Flush();

            Assert.That(PeekLogFile(), Does.Contain("[INFO] pooled"));
        }

        [Test]
        public void BatchSizeZero_WritesEveryLine()
        {
            Boot("Level=1\nFolder=Log\nBatchSize=0\n");

            PhanLogHub.Info("direct");

            Assert.That(PeekLogFile(), Does.Contain("[INFO] direct"));
        }

        [Test]
        public void WithoutBatchSize_WritesEveryLine()
        {
            Boot("Level=1\nFolder=Log\n");

            PhanLogHub.Info("direct");

            Assert.That(PeekLogFile(), Does.Contain("[INFO] direct"));
        }

        [Test]
        public void ShutDown_WritesPooledLines()
        {
            Boot("Level=1\nFolder=Log\nBatchSize=50\n");

            PhanLogHub.Info("pooled");
            PhanLogHub.ShutDown();

            Assert.That(ReadLogFile(), Does.Contain("[INFO] pooled"));
        }

        [Test]
        public void Flush_WithoutFile_DoesNotThrow()
        {
            Boot("Level=1\n");

            Assert.DoesNotThrow(() => PhanLogHub.Flush());
        }

        [TestCase(1)]
        [TestCase(100000)]
        public void Log_BrokenFile_DoesNotThrowAndLogsWithoutFile(int length)
        {
            string text = new('x', length);
            Boot("Level=1\n");
            BreakLogFile();

            Assert.DoesNotThrow(() => PhanLogHub.Info(text));
            Assert.DoesNotThrow(() => PhanLogHub.Info("second"));

            AssertFileErrorLoggedOnce();
            Assert.That(_lines, Has.Count.EqualTo(3));
            Assert.That(_lines[1].Value, Does.EndWith("[INFO] " + text));
            Assert.That(_lines[2].Value, Does.EndWith("[INFO] second"));
        }

        [Test]
        public void Flush_BrokenFile_DoesNotThrow()
        {
            Boot("Level=1\n");
            BreakLogFile(50);
            PhanLogHub.Info("pooled");
            Assert.That(_lines, Has.Count.EqualTo(1));

            Assert.DoesNotThrow(() => PhanLogHub.Flush());

            AssertFileErrorLoggedOnce();
        }

        [Test]
        public void ShutDown_BrokenFile_DoesNotThrowAndShutsDown()
        {
            Boot("Level=1\n");
            BreakLogFile(50);
            PhanLogHub.Info("pooled");
            Assert.That(_lines, Has.Count.EqualTo(1));

            Assert.DoesNotThrow(() => PhanLogHub.ShutDown());

            Assert.That(PhanLogHub.IsBooted, Is.False);
            AssertFileErrorLoggedOnce();
        }

        [Test]
        public void Log_UnknownLevel_WritesNumber()
        {
            Boot("Level=1\n");

            Assert.DoesNotThrow(() => PhanLogHub.Log((PhanLogLevel)9, "odd"));

            Assert.That(_lines[0].Value, Does.EndWith("[9] odd"));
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

        [Test]
        public void Log_MasksHomeFolder_BackslashAndSlash()
        {
            string home = RequireHomePath();
            string save_path = Path.Combine(home, "save");
            Boot("Level=1\n");

            PhanLogHub.Info("A {0} B {1}", save_path, save_path.Replace('\\', '/'));

            Assert.That(_lines[0].Value, Does.EndWith("[INFO] A ~" + Path.DirectorySeparatorChar + "save B ~/save"));
        }

        [Test]
        public void Log_HomeFolderInOtherCase_IsMasked()
        {
            string home = RequireHomePath();
            Boot("Level=1\n");

            PhanLogHub.Info("Path " + home.ToUpperInvariant() + "/x");

            Assert.That(_lines[0].Value, Does.EndWith("[INFO] Path ~/x"));
        }

        [Test]
        public void Error_WithException_MasksHomeFolderInTrace()
        {
            string home = RequireHomePath();
            Boot("Level=1\n");

            PhanLogHub.Error(new IOException("Missing " + Path.Combine(home, "file")), "Failed");

            Assert.That(_lines[0].Value, Does.Contain("System.IO.IOException: Missing ~" + Path.DirectorySeparatorChar + "file"));
            Assert.That(_lines[0].Value, Does.Not.Contain(home));
        }

        [Test]
        public void Log_BadFormat_DoesNotThrowAndKeepsRawText()
        {
            Boot("Level=1\n");

            Assert.DoesNotThrow(() => PhanLogHub.Info("Loaded {name} items", 3));

            Assert.That(_lines[0].Value, Does.EndWith("[INFO] Loaded {name} items [Format error, parameters: 3]"));
        }

        [Test]
        public void Log_BadFormat_FormatsParametersInvariant()
        {
            Boot("Level=1\n");

            PhanLogHub.Info("Value {x}", 0.5f, null, "a");

            Assert.That(_lines[0].Value, Does.EndWith("[INFO] Value {x} [Format error, parameters: 0.5, , a]"));
        }

        [Test]
        public void Log_NullMessage_DoesNotThrow()
        {
            Boot("Level=1\n");

            Assert.DoesNotThrow(() => PhanLogHub.Info((string)null));
            Assert.DoesNotThrow(() => PhanLogHub.Info((string)null, 1));

            Assert.That(_lines, Has.Count.EqualTo(2));
            Assert.That(_lines[0].Value, Does.EndWith("[INFO] "));
            Assert.That(_lines[1].Value, Does.EndWith("[INFO] "));
        }

        [Test]
        public void LogEvent_ThrowingHandler_DoesNotThrowToCaller()
        {
            Boot("Level=1\n");
            PhanLogHub.LogEvent += ThrowOnLog;

            try
            {
                Assert.DoesNotThrow(() => PhanLogHub.Info("safe"));
            }
            finally
            {
                PhanLogHub.LogEvent -= ThrowOnLog;
            }
        }

        [Test]
        public void LogEvent_ThrowingHandler_OtherHandlersStillReceiveLine()
        {
            List<string> after = new();
            Action<PhanLogLevel, string> collect = (level, line) => after.Add(line);
            Boot("Level=1\n");
            PhanLogHub.LogEvent += ThrowOnLog;
            PhanLogHub.LogEvent += collect;

            try
            {
                PhanLogHub.Info("after throw");
            }
            finally
            {
                PhanLogHub.LogEvent -= ThrowOnLog;
                PhanLogHub.LogEvent -= collect;
            }

            Assert.That(_lines, Has.Count.EqualTo(1));
            Assert.That(after, Has.Count.EqualTo(1));
            Assert.That(after[0], Does.EndWith("[INFO] after throw"));
        }

        [Test]
        public void LogEvent_ThrowingHandler_WritesErrorLineToFile()
        {
            Boot("Level=1\nFolder=Log\n");
            PhanLogHub.LogEvent += ThrowOnLog;

            try
            {
                PhanLogHub.Info("trigger");
            }
            finally
            {
                PhanLogHub.LogEvent -= ThrowOnLog;
            }

            PhanLogHub.ShutDown();
            string file = ReadLogFile();

            Assert.That(file, Does.Contain("[INFO] trigger"));
            Assert.That(file, Does.Contain("[ERROR] PhanLogHub: LogEvent handler(PhanLogHubTests.ThrowOnLog) threw an exception" + Environment.NewLine));
            Assert.That(file, Does.Contain("System.InvalidOperationException: handler failed"));
            Assert.That(_lines, Has.Count.EqualTo(1));
        }
    }
}
