using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net.Tests
{
    public abstract class LocaleTestBase
    {
        private List<string> _lines;

        protected string Root { get; private set; }

        [SetUp]
        public void SetUpBase()
        {
            Root = Path.Combine(Path.GetTempPath(), "PhanLocalizationTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);

            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanConfigHub.Clear();
            PhanEventHub.Clear();
            PhanTextContextHub.Clear();
            PhanLocalizationHub.Clear();

            _lines = new();
            PhanLogHub.LogEvent += OnLog;
            PhanLogHub.BootUp();
            _lines.Clear();
        }

        [TearDown]
        public void TearDownBase()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanConfigHub.Clear();
            PhanEventHub.Clear();
            PhanTextContextHub.Clear();
            PhanLocalizationHub.Clear();

            if (Directory.Exists(Root)) Directory.Delete(Root, true);
        }

        private void OnLog(PhanLogLevel level, string line) => _lines.Add($"{level} {line}");

        protected string WriteFile(string name, string text)
        {
            string path = Path.Combine(Root, name);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);

            return path;
        }

        protected string ReadFile(string name) => File.ReadAllText(Path.Combine(Root, name));

        protected string[] ListFiles(string folder)
        {
            string path = Path.Combine(Root, folder);

            return Directory.GetFiles(path, "*", SearchOption.AllDirectories).Select(item => Path.GetRelativePath(path, item).Replace('\\', '/')).ToArray();
        }

        protected void AssertNoLogs() => Assert.That(_lines, Is.Empty);

        protected void AssertLog(PhanLogLevel level, params string[] parts)
        {
            Assert.That(_lines, Has.Count.EqualTo(1));
            Assert.That(_lines[0], Does.StartWith(level.ToString()));
            foreach (string item in parts) Assert.That(_lines[0], Does.Contain(item));

            _lines.Clear();
        }
    }
}
