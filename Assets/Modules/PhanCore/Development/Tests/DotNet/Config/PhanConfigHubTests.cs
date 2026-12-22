using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanConfigHubTests
    {
        private string _root;
        private string _static;
        private string _dynamic;
        private List<string> _errors;

        private string UserFile => Path.Combine(_dynamic, PhanConfigHub.DYNAMIC_FILE_NAME);

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "PhanConfigHubTests", Guid.NewGuid().ToString("N"));
            _static = Path.Combine(_root, "static");
            _dynamic = Path.Combine(_root, "dynamic");
            Directory.CreateDirectory(Path.Combine(_static, PhanConfigHub.STATIC_FOLDER_NAME));
            PhanConfigHub.Clear();
            _errors = new();
        }

        [TearDown]
        public void TearDown()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanConfigHub.Clear();
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private void OnLog(PhanLogLevel level, string line)
        {
            if (level >= PhanLogLevel.ERROR) _errors.Add(line);
        }

        private void CaptureErrors()
        {
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanLogHub.BootUp();
            PhanLogHub.LogEvent += OnLog;
        }

        private void WriteStatic(string relative_path, string text)
        {
            string path = Path.Combine(_static, PhanConfigHub.STATIC_FOLDER_NAME, relative_path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        private void WriteUser(string text)
        {
            Directory.CreateDirectory(_dynamic);
            File.WriteAllText(UserFile, text);
        }

        private void Load() => PhanConfigHub.Load(_static, _dynamic);

        private static PhanINIEntry StaticEntry(string section, string key) => PhanConfigHub.StaticEntryDict[section].GetEntry(key).Value;

        private static PhanINIEntry DynamicEntry(string section, string key) => PhanConfigHub.DynamicEntryDict[section].GetEntry(key).Value;

        [Test]
        public void Load_SetsBothRoots()
        {
            Load();

            Assert.That(PhanConfigHub.StaticRoot, Is.EqualTo(_static));
            Assert.That(PhanConfigHub.DynamicRoot, Is.EqualTo(_dynamic));
        }

        [Test]
        public void Load_ReadsEveryIniFileInConfigFolder()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            WriteStatic("Game.ini", "[Audio]\nVolume=0.8\n");

            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Info"));
            Assert.That(PhanConfigHub.GetString("Audio", "Volume"), Is.EqualTo("0.8"));
        }

        [Test]
        public void Load_ReadsSubfolders()
        {
            WriteStatic("Sub/Extra.ini", "[Extra]\nX=1\n");

            Load();

            Assert.That(PhanConfigHub.GetInt("Extra", "X"), Is.EqualTo(1));
        }

        [Test]
        public void Load_IgnoresFilesWithOtherExtensions()
        {
            WriteStatic("Notes.txt", "[Notes]\nX=1\n");

            Load();

            Assert.That(PhanConfigHub.StaticEntryDict.ContainsKey("NOTES"), Is.False);
        }

        [Test]
        public void Load_SameKeyInTwoFiles_LaterFileInOrdinalOrderWins()
        {
            WriteStatic("B.ini", "[Logging]\nLevel=FromB\n");
            WriteStatic("A.ini", "[Logging]\nLevel=FromA\n");

            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("FromB"));
        }

        [Test]
        public void Load_FolderNameStartsWithOther_LongerNameWins()
        {
            WriteStatic("Mod/A.ini", "[Logging]\nLevel=Mod\n");
            WriteStatic("Mod2/A.ini", "[Logging]\nLevel=Mod2\n");

            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Mod2"));
        }

        [Test]
        public void Load_EntryLocation_IsPathRelativeToStaticRootAndLine()
        {
            WriteStatic("Sub/Core.ini", "# comment\n[Logging]\nLevel=Info\n");

            Load();

            PhanINIEntry entry = StaticEntry("LOGGING", "level");
            Assert.That(entry.FileName, Is.EqualTo("config/Sub/Core.ini"));
            Assert.That(entry.LineNumber, Is.EqualTo(3u));
        }

        [Test]
        public void Load_SameKeyInTwoFiles_EntryKeepsLastLocation()
        {
            WriteStatic("A.ini", "[Logging]\nLevel=FromA\n");
            WriteStatic("B.ini", "# b\n[Logging]\nLevel=FromB\n");

            Load();

            PhanINIEntry entry = StaticEntry("LOGGING", "level");
            Assert.That(entry.FileName, Is.EqualTo("config/B.ini"));
            Assert.That(entry.LineNumber, Is.EqualTo(3u));
        }

        [Test]
        public void Load_SectionInTwoFiles_TracksFirstAndLastLocation()
        {
            WriteStatic("A.ini", "[Logging]\nLevel=Info\n");
            WriteStatic("B.ini", "[Audio]\nVolume=1\n\n[Logging]\nKeep=5\n");

            Load();

            PhanINISection section = PhanConfigHub.StaticEntryDict["LOGGING"];
            Assert.That(section.OriginFileName, Is.EqualTo("config/A.ini"));
            Assert.That(section.OriginLineNumber, Is.EqualTo(1u));
            Assert.That(section.FileName, Is.EqualTo("config/B.ini"));
            Assert.That(section.LineNumber, Is.EqualTo(4u));
        }

        [Test]
        public void Load_SectionTwiceInOneFile_TracksFirstAndLastLine()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n\n[Logging]\nKeep=5\n");

            Load();

            PhanINISection section = PhanConfigHub.StaticEntryDict["LOGGING"];
            Assert.That(section.OriginLineNumber, Is.EqualTo(1u));
            Assert.That(section.LineNumber, Is.EqualTo(4u));
        }

        [Test]
        public void Load_MissingConfigFolder_Throws()
        {
            Assert.Catch<Exception>(() => PhanConfigHub.Load(Path.Combine(_root, "missing"), _dynamic));
        }

        [Test]
        public void Load_WithoutUserFile_UsesShippedValues()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");

            Load();

            Assert.That(PhanConfigHub.DynamicEntryDict, Is.Empty);
            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Info"));
        }

        [Test]
        public void Load_UserFile_OverridesShippedValue()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            WriteUser("[LOGGING]\nlevel = Debug\n");

            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Debug"));
            Assert.That(StaticEntry("LOGGING", "level").Value, Is.EqualTo("Info"));
        }

        [Test]
        public void Load_UserFile_OverrideKeepsShippedLocation()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            WriteUser("[LOGGING]\nlevel = Debug\n");

            Load();

            PhanINIEntry entry = DynamicEntry("LOGGING", "level");
            Assert.That(entry.FileName, Is.EqualTo("config/Core.ini"));
            Assert.That(entry.LineNumber, Is.EqualTo(2u));
            Assert.That(PhanConfigHub.DynamicEntryDict["LOGGING"].OriginFileName, Is.EqualTo("config/Core.ini"));
        }

        [Test]
        public void Load_UserOnlySection_IsAvailableWithUserFileLocation()
        {
            WriteUser("[Custom]\nName = Alice\n");

            Load();

            Assert.That(PhanConfigHub.GetString("Custom", "Name"), Is.EqualTo("Alice"));
            Assert.That(DynamicEntry("CUSTOM", "name").FileName, Is.EqualTo(PhanConfigHub.DYNAMIC_FILE_NAME));
        }

        [Test]
        public void Load_Again_DropsUnsavedChanges()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");

            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Info"));
        }

        [Test]
        public void GetString_MissingKey_ReturnsNullAndTryGetFalse()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Missing"), Is.Null);
            Assert.That(PhanConfigHub.TryGetString("Missing", "Level", out _), Is.False);
        }

        [Test]
        public void TryGet_MissingKeyOrSection_LogsNothing()
        {
            WriteStatic("Core.ini", "[Game]\nName=Phan\n");
            Load();
            CaptureErrors();

            PhanConfigHub.TryGetString("Game", "Missing", out _);
            PhanConfigHub.TryGetInt("Missing", "Name", out _);
            PhanConfigHub.TryGetDynamicPath("Game", "Folder", out _);

            Assert.That(_errors, Is.Empty);
        }

        [Test]
        public void Get_MissingKey_LogsEntryError()
        {
            WriteStatic("Core.ini", "[Game]\nName=Phan\n");
            Load();
            CaptureErrors();

            PhanConfigHub.GetString("Game", "Missing");

            Assert.That(_errors, Has.Exactly(1).Contains("Entry(Missing) not found in Section(Game)"));
        }

        [Test]
        public void Get_MissingSection_LogsSectionError()
        {
            WriteStatic("Core.ini", "[Game]\nName=Phan\n");
            Load();
            CaptureErrors();

            PhanConfigHub.GetInt("Missing", "Name");

            Assert.That(_errors, Has.Exactly(1).Contains("Section(Missing) not found"));
        }

        [Test]
        public void Get_MissingKeyInRuntimeSection_LogsEntryError()
        {
            Load();
            PhanConfigHub.SetInt("Runtime", "A", 1);
            CaptureErrors();

            PhanConfigHub.GetInt("Runtime", "B");

            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.Contain("Entry(B) not found in Section(Runtime)"));
        }

        [Test]
        public void Get_InvalidValue_LogsOnlyTypeError()
        {
            WriteStatic("Core.ini", "[Game]\nName=Phan\n");
            Load();
            CaptureErrors();

            PhanConfigHub.GetInt("Game", "Name");

            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.Contain("could not be converted"));
        }

        [Test]
        public void Get_SectionAndKey_AreCaseInsensitive()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();

            Assert.That(PhanConfigHub.GetString("LOGGING", "level"), Is.EqualTo("Info"));
            Assert.That(PhanConfigHub.GetString("logging", "LEVEL"), Is.EqualTo("Info"));
        }

        [Test]
        public void GetInt_ValidAndInvalid()
        {
            WriteStatic("Core.ini", "[A]\nGood=42\nBad=4x2\n");
            Load();

            Assert.That(PhanConfigHub.GetInt("A", "Good"), Is.EqualTo(42));
            Assert.That(PhanConfigHub.TryGetInt("A", "Bad", out int value), Is.False);
            Assert.That(value, Is.EqualTo(0));
        }

        [Test]
        public void GetFloat_UsesInvariantCulture()
        {
            WriteStatic("Core.ini", "[A]\nDot=0.5\nComma=0,5\n");
            Load();

            Assert.That(PhanConfigHub.GetFloat("A", "Dot"), Is.EqualTo(0.5f));
            Assert.That(PhanConfigHub.TryGetFloat("A", "Comma", out _), Is.False);
        }

        [TestCase("true", true)]
        [TestCase("Yes", true)]
        [TestCase("ON", true)]
        [TestCase("1", true)]
        [TestCase("false", false)]
        [TestCase("No", false)]
        [TestCase("OFF", false)]
        [TestCase("0", false)]
        public void GetBool_AcceptedWords(string text, bool expected)
        {
            WriteStatic("Core.ini", "[A]\nFlag=" + text + "\n");
            Load();

            Assert.That(PhanConfigHub.TryGetBool("A", "Flag", out bool value), Is.True);
            Assert.That(value, Is.EqualTo(expected));
        }

        [Test]
        public void GetBool_UnknownWord_ReturnsFalseAndTryGetFalse()
        {
            WriteStatic("Core.ini", "[A]\nFlag=maybe\n");
            Load();

            Assert.That(PhanConfigHub.TryGetBool("A", "Flag", out bool value), Is.False);
            Assert.That(value, Is.False);
        }

        [Test]
        public void GetStaticPath_CombinesWithStaticRoot()
        {
            WriteStatic("Core.ini", "[Paths]\nData=Data/Main\nEmpty=\n");
            Load();

            Assert.That(PhanConfigHub.GetStaticPath("Paths", "Data"), Is.EqualTo(Path.Combine(_static, "Data/Main")));
            Assert.That(PhanConfigHub.GetStaticPath("Paths", "Empty"), Is.EqualTo(_static));
        }

        [Test]
        public void GetDynamicPath_CombinesWithDynamicRoot()
        {
            WriteStatic("Core.ini", "[Paths]\nSaves=Saves\n");
            Load();

            Assert.That(PhanConfigHub.GetDynamicPath("Paths", "Saves"), Is.EqualTo(Path.Combine(_dynamic, "Saves")));
        }

        [Test]
        public void TryGetStaticPath_MissingKey_ReturnsFalseAndNull()
        {
            WriteStatic("Core.ini", "[Paths]\nData=Data\n");
            Load();

            Assert.That(PhanConfigHub.TryGetStaticPath("Paths", "Missing", out string value), Is.False);
            Assert.That(value, Is.Null);
        }

        [Test]
        public void SetString_ShippedKey_OverridesWithoutChangingShipped()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();

            PhanConfigHub.SetString("Logging", "Level", "Debug");

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Debug"));
            Assert.That(StaticEntry("LOGGING", "level").Value, Is.EqualTo("Info"));
            Assert.That(DynamicEntry("LOGGING", "level").FileName, Is.EqualTo("config/Core.ini"));
        }

        [Test]
        public void SetString_NewSectionAndKey_IsStoredAsRuntimeEntry()
        {
            Load();

            PhanConfigHub.SetString("Custom", "Name", "Bob");

            Assert.That(PhanConfigHub.GetString("Custom", "Name"), Is.EqualTo("Bob"));
            Assert.That(DynamicEntry("CUSTOM", "name").FileName, Is.Null);
        }

        [Test]
        public void SetTypedValues_WriteInvariantText()
        {
            Load();

            PhanConfigHub.SetInt("A", "Int", -7);
            PhanConfigHub.SetFloat("A", "Float", 0.25f);
            PhanConfigHub.SetBool("A", "On", true);
            PhanConfigHub.SetBool("A", "Off", false);

            Assert.That(PhanConfigHub.GetString("A", "Int"), Is.EqualTo("-7"));
            Assert.That(PhanConfigHub.GetString("A", "Float"), Is.EqualTo("0.25"));
            Assert.That(PhanConfigHub.GetString("A", "On"), Is.EqualTo("true"));
            Assert.That(PhanConfigHub.GetString("A", "Off"), Is.EqualTo("false"));
        }

        [TestCase(5592405.5f)]
        [TestCase(1.0000001f)]
        [TestCase(float.MaxValue)]
        public void SetFloat_ReadsBackExactly(float value)
        {
            Load();

            PhanConfigHub.SetFloat("A", "Float", value);

            Assert.That(PhanConfigHub.GetFloat("A", "Float"), Is.EqualTo(value));
        }

        [Test]
        public void Reset_FallsBackToShippedValue()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\nKeep=5\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");
            PhanConfigHub.SetString("Logging", "Keep", "9");

            PhanConfigHub.Reset("Logging", "Level");

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Info"));
            Assert.That(PhanConfigHub.GetString("Logging", "Keep"), Is.EqualTo("9"));
        }

        [Test]
        public void Reset_LastEntry_RemovesUserSection()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");

            PhanConfigHub.Reset("Logging", "Level");

            Assert.That(PhanConfigHub.DynamicEntryDict.ContainsKey("LOGGING"), Is.False);
        }

        [Test]
        public void Reset_UnknownSection_DoesNothing()
        {
            Load();

            Assert.DoesNotThrow(() => PhanConfigHub.Reset("Missing", "Key"));
        }

        [Test]
        public void Save_CreatesDynamicFolderAndUserFile()
        {
            Load();
            PhanConfigHub.SetString("Custom", "Name", "Bob");

            PhanConfigHub.Save();

            Assert.That(File.Exists(UserFile), Is.True);
        }

        private static string RequireHomePath()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrEmpty(home)) Assert.Ignore("No home folder on this platform");

            return home;
        }

        [Test]
        public void MaskHomePath_ReplacesHomeFolder_BackslashAndSlash()
        {
            string path = Path.Combine(RequireHomePath(), "save");

            string masked = PhanConfigHub.MaskHomePath(path + " " + path.Replace('\\', '/'));

            Assert.That(masked, Is.EqualTo("~" + Path.DirectorySeparatorChar + "save ~/save"));
        }

        [Test]
        public void MaskHomePath_WithoutHomeFolder_ReturnsSameText()
        {
            Assert.That(PhanConfigHub.MaskHomePath("config/Core.ini"), Is.EqualTo("config/Core.ini"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void MaskHomePath_NullOrEmpty_ReturnsSameText(string text)
        {
            Assert.That(PhanConfigHub.MaskHomePath(text), Is.EqualTo(text));
        }

        [Test]
        public void Load_MissingConfigFolder_ExceptionMessageMasksHome()
        {
            string home = RequireHomePath();
            string missing = Path.Combine(home, "PhanMissing" + Guid.NewGuid().ToString("N"));

            DirectoryNotFoundException exception = Assert.Throws<DirectoryNotFoundException>(() => PhanConfigHub.Load(missing, _dynamic));

            Assert.That(exception.Message, Does.Contain(PhanConfigHub.HOME_PATH_MASK));
            Assert.That(exception.Message, Does.Not.Contain(home).IgnoreCase);
        }

        [Test]
        public void Save_WritesOnlyUserValues()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\nKeep=5\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");

            PhanConfigHub.Save();

            string text = File.ReadAllText(UserFile);
            Assert.That(text, Does.Contain("level = Debug"));
            Assert.That(text, Does.Not.Contain("keep"));
        }

        [Test]
        public void Save_EmptyValue_IsNotWritten()
        {
            Load();
            PhanConfigHub.SetString("Custom", "Name", "Bob");
            PhanConfigHub.SetString("Custom", "Title", "");

            PhanConfigHub.Save();

            string text = File.ReadAllText(UserFile);
            Assert.That(text, Does.Contain("name = Bob"));
            Assert.That(text, Does.Not.Contain("title"));
        }

        [Test]
        public void Save_WritesLocationComments()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");
            PhanConfigHub.SetString("Custom", "Name", "Bob");

            PhanConfigHub.Save();

            string text = File.ReadAllText(UserFile);
            Assert.That(text, Does.Contain("# " + PhanINIParser.FIRST_ORIGIN_TEXT + " config/Core.ini:1"));
            Assert.That(text, Does.Contain("# " + PhanINIParser.LAST_ORIGIN_TEXT + " config/Core.ini:2"));
            Assert.That(text, Does.Contain("# " + PhanINIParser.LAST_ORIGIN_TEXT + " " + PhanINIParser.RUNTIME_ORIGIN_TEXT));
        }

        [Test]
        public void Save_DoesNotTouchShippedFiles()
        {
            string shipped = "[Logging]\nLevel=Info\n";
            WriteStatic("Core.ini", shipped);
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");

            PhanConfigHub.Save();

            Assert.That(File.ReadAllText(Path.Combine(_static, PhanConfigHub.STATIC_FOLDER_NAME, "Core.ini")), Is.EqualTo(shipped));
        }

        [Test]
        public void Save_ThenLoad_RestoresUserValues()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\nScale=0.5\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");
            PhanConfigHub.SetFloat("Custom", "Volume", 0.25f);
            PhanConfigHub.Save();

            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Debug"));
            Assert.That(PhanConfigHub.GetFloat("Logging", "Scale"), Is.EqualTo(0.5f));
            Assert.That(PhanConfigHub.GetFloat("Custom", "Volume"), Is.EqualTo(0.25f));
            Assert.That(DynamicEntry("LOGGING", "level").FileName, Is.EqualTo("config/Core.ini"));
        }

        [Test]
        public void Save_AfterReset_RemovesValueFromUserFile()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");
            PhanConfigHub.Save();

            PhanConfigHub.Reset("Logging", "Level");
            PhanConfigHub.Save();
            Load();

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Info"));
            Assert.That(File.ReadAllText(UserFile), Does.Not.Contain("level"));
        }

        [Test]
        public void SaveLoadSave_IsStable()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();
            PhanConfigHub.SetString("Logging", "Level", "Debug");
            PhanConfigHub.SetString("Custom", "Name", "Bob");
            PhanConfigHub.Save();
            Load();
            PhanConfigHub.Save();
            string second = File.ReadAllText(UserFile);

            Load();
            PhanConfigHub.Save();

            Assert.That(File.ReadAllText(UserFile), Is.EqualTo(second));
        }

        [TestCase(null, "Key", "section")]
        [TestCase("Section", null, "key")]
        public void NullName_ThrowsArgumentNull(string section, string key, string parameter)
        {
            Load();

            TestDelegate[] call_array =
            {
                () => PhanConfigHub.GetString(section, key),
                () => PhanConfigHub.GetInt(section, key),
                () => PhanConfigHub.GetFloat(section, key),
                () => PhanConfigHub.GetBool(section, key),
                () => PhanConfigHub.GetStaticPath(section, key),
                () => PhanConfigHub.GetDynamicPath(section, key),
                () => PhanConfigHub.TryGetString(section, key, out _),
                () => PhanConfigHub.TryGetInt(section, key, out _),
                () => PhanConfigHub.TryGetFloat(section, key, out _),
                () => PhanConfigHub.TryGetBool(section, key, out _),
                () => PhanConfigHub.TryGetStaticPath(section, key, out _),
                () => PhanConfigHub.TryGetDynamicPath(section, key, out _),
                () => PhanConfigHub.SetString(section, key, "a"),
                () => PhanConfigHub.SetInt(section, key, 1),
                () => PhanConfigHub.SetFloat(section, key, 1f),
                () => PhanConfigHub.SetBool(section, key, true),
                () => PhanConfigHub.Reset(section, key),
            };

            foreach (TestDelegate call in call_array)
                Assert.That(Assert.Throws<ArgumentNullException>(call).ParamName, Is.EqualTo(parameter));

            Assert.That(PhanConfigHub.DynamicEntryDict, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Load_NullRoot_ThrowsAndKeepsLoadedValues(bool static_is_null)
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();

            Assert.Throws<ArgumentNullException>(() => PhanConfigHub.Load((static_is_null ? null : _static), (static_is_null ? _dynamic : null)));

            Assert.That(PhanConfigHub.GetString("Logging", "Level"), Is.EqualTo("Info"));
            Assert.That(PhanConfigHub.StaticRoot, Is.EqualTo(_static));
            Assert.That(PhanConfigHub.DynamicRoot, Is.EqualTo(_dynamic));
        }

        [Test]
        public void Load_LockedUserFile_LogsErrorAndUsesShippedValues()
        {
            WriteStatic("Core.ini", "[Audio]\nVolume=5\n");
            WriteUser("[Audio]\nVolume=7\n");
            CaptureErrors();

            using (new FileStream(UserFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.DoesNotThrow(Load);

            Assert.That(PhanConfigHub.GetInt("Audio", "Volume"), Is.EqualTo(5));
            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.Contain("could not be read"));
        }

        [TestCase(nameof(PhanConfigHub.StaticRoot))]
        [TestCase(nameof(PhanConfigHub.DynamicRoot))]
        public void GetPath_WithoutRoot_ReturnsNullWithoutMissingError(string root_name)
        {
            WriteStatic("Core.ini", "[Logging]\nPath=Log\n");
            Load();
            typeof(PhanConfigHub).GetProperty(root_name).SetValue(null, null);
            CaptureErrors();

            string path = ((root_name == nameof(PhanConfigHub.StaticRoot)) ? PhanConfigHub.GetStaticPath("Logging", "Path") : PhanConfigHub.GetDynamicPath("Logging", "Path"));

            Assert.That(path, Is.Null);
            Assert.That(_errors, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GetPath_InvalidPath_LogsErrorAndReturnsNull(bool is_static)
        {
            WriteStatic("Core.ini", "[Logging]\nPath=Lo\0g\n");
            Load();
            CaptureErrors();

            string path = (is_static ? PhanConfigHub.GetStaticPath("Logging", "Path") : PhanConfigHub.GetDynamicPath("Logging", "Path"));

            Assert.That(path, Is.Null);
            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.Contain("is not a valid path"));
            Assert.That(_errors[0], Does.Contain("(config/Core.ini:2)"));
        }

        [Test]
        public void Save_Success_ReturnsTrue()
        {
            Load();

            Assert.That(PhanConfigHub.Save(), Is.True);
            Assert.That(PhanConfigHub.Save(), Is.True);
            Assert.That(File.Exists(UserFile), Is.True);
            Assert.That(File.Exists(UserFile + PhanConfigHub.TEMPORARY_FILE_EXTENSION), Is.False);
        }

        [Test]
        public void Save_Fails_KeepsOldUserFile()
        {
            string text = "[Audio]\nVolume=7\n";
            WriteUser(text);
            Load();
            PhanConfigHub.SetInt("Audio", "Volume", 3);

            using (new FileStream(UserFile, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.That(PhanConfigHub.Save(), Is.False);

            Assert.That(File.ReadAllText(UserFile), Is.EqualTo(text));
        }

        [Test]
        public void Save_UnwritableUserFile_LogsErrorAndReturnsFalse()
        {
            Load();
            Directory.CreateDirectory(UserFile);
            CaptureErrors();

            Assert.That(PhanConfigHub.Save(), Is.False);

            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.Contain("could not be written"));
        }

        [Test]
        public void Save_WithoutDynamicRoot_LogsFatalAndThrows()
        {
            typeof(PhanConfigHub).GetProperty(nameof(PhanConfigHub.DynamicRoot)).SetValue(null, null);
            CaptureErrors();

            Assert.Throws<InvalidOperationException>(() => PhanConfigHub.Save());

            Assert.That(_errors, Has.Count.EqualTo(1));
            Assert.That(_errors[0], Does.Contain("[FATAL]"));
        }

        [Test]
        public void Clear_EmptiesShippedAndUserValues()
        {
            WriteStatic("Core.ini", "[Logging]\nLevel=Info\n");
            Load();
            PhanConfigHub.SetString("Custom", "Name", "Bob");

            PhanConfigHub.Clear();

            Assert.That(PhanConfigHub.StaticEntryDict, Is.Empty);
            Assert.That(PhanConfigHub.DynamicEntryDict, Is.Empty);
        }
    }
}
