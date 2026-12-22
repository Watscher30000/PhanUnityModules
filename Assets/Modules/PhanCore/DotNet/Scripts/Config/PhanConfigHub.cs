using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Phan.PhanCore.Net
{
    public static class PhanConfigHub
    {
        public const string DYNAMIC_FILE_NAME = ("user" + PhanINIParser.FILE_EXTENSION);
        public const string STATIC_FOLDER_NAME = "config";
        public const string TEMPORARY_FILE_EXTENSION = ".tmp";

        public const string HOME_PATH_MASK = "~";

        public const string NULL_SECTION_INFO_LOG = "Section({0}) does not exist: Writing new Section";
        public const string NULL_SECTION_ERROR_LOG = "Section({0}) not found: Reading null value";

        public const string NULL_ENTRY_INFO_LOG = "Entry({1}) does not exist in Section({0}): Writing new Entry";
        public const string NULL_ENTRY_ERROR_LOG = "Entry({1}) not found in Section({0}): Reading null value";

        public const string TYPE_ERROR_LOG = "Value of Entry({1}) in Section({0}) could not be converted to Type({2}): Returning default value";
        public const string PATH_ERROR_LOG = "Value of Entry({1}) in Section({0}) is not a valid path: Returning null";

        public const string PATH_FATAL_LOG = "The DynamicRoot is not set: Can not write user config values";
        public const string FOLDER_FATAL_LOG = "The directory \"{0}\" does not exist: Can not read config values";

        public const string DYNAMIC_READ_ERROR_LOG = "User config \"{0}\" could not be read: Using default values";
        public const string DYNAMIC_WRITE_ERROR_LOG = "User config \"{0}\" could not be written";

        private static readonly string[] HomePathVariantArray;

        static PhanConfigHub()
        {
            StaticEntryDict = new();
            DynamicEntryDict = new();

            HomePathVariantArray = ReadHomePathVariantArray();
        }

        public static readonly string[] BoolPositiveStringValueArray = new string[] { "true",  "yes", "on",  "1" };
        public static readonly string[] BoolNegativeStringValueArray = new string[] { "false", "no",  "off", "0" };

        public static string DynamicRoot { get; private set; } = null;
        public static string StaticRoot { get; private set; } = null;

        internal static Dictionary<string, PhanINISection> DynamicEntryDict { get; private set; }
        internal static Dictionary<string, PhanINISection> StaticEntryDict { get; private set; }

        #region Get

        public static string GetDynamicPath(string section, string key)
        {
            if (!TryGetDynamicPath(section, key, out string value) && !HasEntry(section, key)) LogMissingEntry(section, key);

            return value;
        }
        public static bool TryGetDynamicPath(string section, string key, out string value) => TryGetPath(DynamicRoot, section, key, out value);

        public static string GetStaticPath(string section, string key)
        {
            if (!TryGetStaticPath(section, key, out string value) && !HasEntry(section, key)) LogMissingEntry(section, key);

            return value;
        }
        public static bool TryGetStaticPath(string section, string key, out string value) => TryGetPath(StaticRoot, section, key, out value);

        private static bool TryGetPath(string root, string section, string key, out string value)
        {
            PhanINIEntry? entry;

            value = null;

            ReadDynamicEntry(section, key, out entry);

            if (!entry.HasValue) ReadStaticEntry(section, key, out entry);

            if (!entry.HasValue || root == null) return false;

            try
            {
                value = (string.IsNullOrEmpty(entry.Value.Value) ? root : Path.Combine(root, entry.Value.Value));
            }
            catch (ArgumentException)
            {
                PhanLogHub.ErrorAt(PATH_ERROR_LOG, typeof(PhanConfigHub), entry.Value.FileName, entry.Value.LineNumber, section, key);

                return false;
            }

            return true;
        }

        public static string GetString(string section, string key)
        {
            if (!TryGetString(section, key, out string value)) LogMissingEntry(section, key);

            return value;
        }
        public static bool TryGetString(string section, string key, out string value)
        {
            bool check = ReadDynamicEntry(section, key, out PhanINIEntry? entry);

            if (!entry.HasValue) check = ReadStaticEntry(section, key, out entry);

            value = (entry.HasValue ? entry.Value.Value : default);

            return check;
        }

        public static int GetInt(string section, string key)
        {
            if (!TryGetInt(section, key, out int value) && !HasEntry(section, key)) LogMissingEntry(section, key);

            return value;
        }
        public static bool TryGetInt(string section, string key, out int value)
        {
            PhanINIEntry? entry;
            string raw;

            value = default;

            ReadDynamicEntry(section, key, out entry);

            if (!entry.HasValue) ReadStaticEntry(section, key, out entry);

            raw = (entry.HasValue ? entry.Value.Value : default);

            if (!entry.HasValue) return false;
            else if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                PhanLogHub.ErrorAt(TYPE_ERROR_LOG, typeof(PhanConfigHub), entry.Value.FileName, entry.Value.LineNumber, section, key, typeof(int).FullName);

                return false;
            }

            return true;
        }

        public static float GetFloat(string section, string key)
        {
            if (!TryGetFloat(section, key, out float value) && !HasEntry(section, key)) LogMissingEntry(section, key);

            return value;
        }
        public static bool TryGetFloat(string section, string key, out float value)
        {
            PhanINIEntry? entry;
            string raw;

            value = default;

            ReadDynamicEntry(section, key, out entry);

            if (!entry.HasValue) ReadStaticEntry(section, key, out entry);

            raw = (entry.HasValue ? entry.Value.Value : default);

            if (!entry.HasValue) return false;
            else if (!float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                PhanLogHub.ErrorAt(TYPE_ERROR_LOG, typeof(PhanConfigHub), entry.Value.FileName, entry.Value.LineNumber, section, key, typeof(float).FullName);

                return false;
            }

            return true;
        }

        public static bool GetBool(string section, string key)
        {
            if (!TryGetBool(section, key, out bool value) && !HasEntry(section, key)) LogMissingEntry(section, key);

            return value;
        }
        public static bool TryGetBool(string section, string key, out bool value)
        {
            PhanINIEntry? entry;
            string raw;

            value = false;

            ReadDynamicEntry(section, key, out entry);

            if (!entry.HasValue) ReadStaticEntry(section, key, out entry);

            raw = (entry.HasValue ? entry.Value.Value : default);
            raw = raw?.ToLowerInvariant();

            if (!entry.HasValue) return false;
            else if (Array.IndexOf(BoolPositiveStringValueArray, raw) >= 0) value = true;
            else if (Array.IndexOf(BoolNegativeStringValueArray, raw) >= 0) value = false;
            else
            {
                PhanLogHub.ErrorAt(TYPE_ERROR_LOG, typeof(PhanConfigHub), entry.Value.FileName, entry.Value.LineNumber, section, key, typeof(bool).FullName);

                return false;
            }

            return true;

        }

        private static void ValidateName(string section, string key)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (key == null) throw new ArgumentNullException(nameof(key));
        }

        private static bool ReadDynamicEntry(string section, string key, out PhanINIEntry? value)
        {
            ValidateName(section, key);

            PhanINISection obj;

            value = null;

            if (!DynamicEntryDict.TryGetValue(section.ToUpperInvariant(), out obj)) return false;

            value = obj.GetEntry(key);

            return value.HasValue;
        }

        private static bool ReadStaticEntry(string section, string key, out PhanINIEntry? value)
        {
            PhanINISection obj;

            value = null;

            if (!StaticEntryDict.TryGetValue(section.ToUpperInvariant(), out obj)) return false;

            value = obj.GetEntry(key);

            return value.HasValue;
        }

        private static bool HasEntry(string section, string key)
            => (ReadDynamicEntry(section, key, out _) || ReadStaticEntry(section, key, out _));

        private static void LogMissingEntry(string section, string key)
        {
            string name = section.ToUpperInvariant();

            if (StaticEntryDict.ContainsKey(name) || DynamicEntryDict.ContainsKey(name)) PhanLogHub.Error(NULL_ENTRY_ERROR_LOG, typeof(PhanConfigHub), section, key);
            else PhanLogHub.Error(NULL_SECTION_ERROR_LOG, typeof(PhanConfigHub), section);
        }

        #endregion

        #region Set

        public static void SetString(string section, string key, string value) => WriteValue(section, key, value);

        public static void SetInt(string section, string key, int value) => SetString(section, key, value.ToString(CultureInfo.InvariantCulture));

        public static void SetFloat(string section, string key, float value) => SetString(section, key, value.ToString("R", CultureInfo.InvariantCulture));

        public static void SetBool(string section, string key, bool value)
            => SetString(section, key, (value ? BoolPositiveStringValueArray[default] : BoolNegativeStringValueArray[default]));

        private static void WriteValue(string section, string key, string value)
        {
            ValidateName(section, key);

            PhanINISection obj = WriteSection(section);
            PhanINIEntry entry = WriteEntry(obj, key, value);

            obj.SetEntry(entry);
        }

        private static PhanINISection WriteSection(string section)
        {
            PhanINISection result = new(section),
                           origin = null;

            if (DynamicEntryDict.ContainsKey(result.Key)) result = DynamicEntryDict[result.Key];
            else
            {
                if (StaticEntryDict.ContainsKey(result.Key))
                {
                    origin = StaticEntryDict[result.Key];

                    result.SetFileName(origin.FileName);
                    result.SetLineNumber(origin.LineNumber);
                    result.SetOriginFileName(origin.OriginFileName);
                    result.SetOriginLineNumber(origin.OriginLineNumber);
                }
                else PhanLogHub.Info(NULL_SECTION_INFO_LOG, typeof(PhanConfigHub), section);

                DynamicEntryDict.Add(result.Key, result);
            }

            return result;
        }

        private static PhanINIEntry WriteEntry(PhanINISection section, string key, string value)
        {
            PhanINIEntry result = new(key, value);
            PhanINIEntry? origin = section.GetEntry(result.Key);

            if (origin.HasValue)
            {
                result.FileName = (origin.Value.FileName);
                result.LineNumber = (origin.Value.LineNumber);
            }
            else if (StaticEntryDict.ContainsKey(section.Key))
            {
                origin = StaticEntryDict[section.Key].GetEntry(result.Key);

                if (origin.HasValue)
                {
                    result.FileName = (origin.Value.FileName);
                    result.LineNumber = (origin.Value.LineNumber);
                }
                else PhanLogHub.Info(NULL_ENTRY_INFO_LOG, typeof(PhanConfigHub), section.Key, key);
            }

            return result;
        }

        #endregion

        #region Load

        public static void Load(string static_root_path, string dynamic_root_path)
        {
            if (static_root_path == null) throw new ArgumentNullException(nameof(static_root_path));
            if (dynamic_root_path == null) throw new ArgumentNullException(nameof(dynamic_root_path));

            StaticRoot = static_root_path;
            DynamicRoot = dynamic_root_path;

            Clear();

            LoadStaticFolder(Path.Combine(StaticRoot, STATIC_FOLDER_NAME));
            LoadDynamicFile(Path.Combine(DynamicRoot, DYNAMIC_FILE_NAME));
        }

        private static void LoadStaticFolder(string folder_path)
        {
            string[] file_array;

            if (!Directory.Exists(folder_path))
            {
                string message = string.Format(CultureInfo.InvariantCulture, FOLDER_FATAL_LOG, folder_path);

                PhanLogHub.Fatal(FOLDER_FATAL_LOG, typeof(PhanConfigHub), folder_path);
                throw new DirectoryNotFoundException(MaskHomePath(message));
            }

            file_array = Directory.GetFiles(folder_path, $"*{PhanINIParser.FILE_EXTENSION}", SearchOption.AllDirectories);
            file_array = Array.ConvertAll(file_array, item => item.Replace(Path.DirectorySeparatorChar, '/'));
            Array.Sort(file_array, StringComparer.Ordinal);

            foreach (var item in file_array) LoadStaticFile(item);
        }

        private static void LoadStaticFile(string file_path)
        {
            Dictionary<string, PhanINISection> dict;

            using (StreamReader reader = File.OpenText(file_path))
                dict = PhanINIParser.Read(reader, Path.GetRelativePath(StaticRoot, file_path).Replace('\\', '/'));

            MergeDictIntoDict(StaticEntryDict, dict, true);
        }

        private static void LoadDynamicFile(string file_path)
        {
            Dictionary<string, PhanINISection> dict;

            if (!File.Exists(file_path)) return;

            try
            {
                using (StreamReader reader = File.OpenText(file_path))
                    dict = PhanINIParser.Read(reader, Path.GetFileName(file_path));
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, DYNAMIC_READ_ERROR_LOG, typeof(PhanConfigHub), file_path);

                return;
            }

            MergeDictIntoDict(DynamicEntryDict, dict);
            CrossReferenceDynamicWithStatic();
        }

        private static void MergeDictIntoDict(Dictionary<string, PhanINISection> dict, Dictionary<string, PhanINISection> merge_dict, bool handle_origin = false)
        {
            PhanINISection section;

            foreach (var item in merge_dict)
            {
                if (dict.ContainsKey(item.Key))
                {
                    section = dict[item.Key];

                    MergeSectionIntoSection(section, item.Value, handle_origin);
                }
                else dict.Add(item.Key, item.Value);
            }
        }

        private static void MergeSectionIntoSection(PhanINISection section, PhanINISection merge_section, bool handle_origin = false)
        {
            PhanINIEntry? entry;

            foreach (var item in merge_section.EntryDict)
            {
                entry = section.GetEntry(item.Key);

                if (entry.HasValue) section.SetEntry(MergeEntryIntoEntry(entry.Value, item.Value, handle_origin));
                else section.SetEntry(item.Value);
            }

            if (handle_origin)
            {
                section.SetFileName(merge_section.FileName);
                section.SetLineNumber(merge_section.LineNumber);
            }
        }

        private static PhanINIEntry MergeEntryIntoEntry(PhanINIEntry entry, PhanINIEntry merge_entry, bool handle_origin = false)
        {
            return (
                handle_origin ?
                new(entry.Key, merge_entry.Value, merge_entry.FileName, merge_entry.LineNumber) :
                new(entry.Key, merge_entry.Value, entry.FileName, entry.LineNumber)
            );
        }

        private static void CrossReferenceDynamicWithStatic()
        {
            PhanINISection origin;
            PhanINIEntry? item;

            foreach (var section in DynamicEntryDict)
            {
                if (!StaticEntryDict.ContainsKey(section.Key)) continue;

                origin = StaticEntryDict[section.Key];

                section.Value.SetFileName(origin.FileName);
                section.Value.SetLineNumber(origin.LineNumber);
                section.Value.SetOriginFileName(origin.OriginFileName);
                section.Value.SetOriginLineNumber(origin.OriginLineNumber);

                foreach (var entry in new List<PhanINIEntry>(section.Value.EntryDict.Values))
                {
                    item = origin.GetEntry(entry.Key);

                    if (!item.HasValue) continue;

                    section.Value.SetEntry(new(entry.Key, entry.Value, item.Value.FileName, item.Value.LineNumber));
                }
            }
        }

        #endregion

        #region Save

        public static bool Save()
        {
            ValidateDynamicRoot();

            StringBuilder builder = new();
            string file_path = Path.Combine(DynamicRoot, DYNAMIC_FILE_NAME);
            string temporary_path = (file_path + TEMPORARY_FILE_EXTENSION);

            PhanINIParser.Write(DynamicEntryDict.Values, builder, true);

            try
            {
                Directory.CreateDirectory(DynamicRoot);
                File.WriteAllText(temporary_path, builder.ToString());

                if (File.Exists(file_path)) File.Replace(temporary_path, file_path, null);
                else File.Move(temporary_path, file_path);
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, DYNAMIC_WRITE_ERROR_LOG, typeof(PhanConfigHub), file_path);

                return false;
            }

            return true;
        }

        private static void ValidateDynamicRoot()
        {
            if (DynamicRoot != null) return;

            PhanLogHub.Fatal(PATH_FATAL_LOG, typeof(PhanConfigHub));
            throw new InvalidOperationException(PATH_FATAL_LOG);
        }

        #endregion

        #region Home Path

        public static string MaskHomePath(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            foreach (string home_path in HomePathVariantArray) text = text.Replace(home_path, HOME_PATH_MASK, StringComparison.OrdinalIgnoreCase);

            return text;
        }

        private static string[] ReadHomePathVariantArray()
        {
            string home_path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrEmpty(home_path)) return Array.Empty<string>();

            string slash_path = home_path.Replace('\\', '/');

            return ((slash_path == home_path) ? new[] { home_path } : new[] { home_path, slash_path });
        }

        #endregion

        #region Clear

        public static void Reset(string section, string key)
        {
            ValidateName(section, key);

            PhanINISection obj;

            if (!DynamicEntryDict.TryGetValue(section.ToUpperInvariant(), out obj)) return;

            obj.DeleteEntry(key);

            if (obj.IsEmpty) DynamicEntryDict.Remove(obj.Key);
        }

        public static void Clear()
        {
            ClearDynamic();
            ClearStatic();
        }

        public static void ClearDynamic() => DynamicEntryDict.Clear();

        public static void ClearStatic() => StaticEntryDict.Clear();

        #endregion
    }
}
