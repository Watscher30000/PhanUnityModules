using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net
{
    internal sealed class PhanLocale
    {
        public const string DEFAULT_IDENTIFIER = ".default";
        public const string CONTENT_PREFIX = "$.";

        public const string TEMPORARY_FILE_EXTENSION = ".tmp";
        public const string BACKUP_FILE_EXTENSION = ".bak";

        public const string FOLDER_ERROR_LOG = "Locale folder \"{0}\" could not be read";
        public const string READ_ERROR_LOG = "Locale file \"{0}\" could not be read: File skipped";
        public const string WRITE_ERROR_LOG = "Locale file \"{0}\" could not be written";
        public const string DEFAULT_WARNING_LOG = "Locale file \"{0}\" is a second default language: Using Language({1})";
        public const string DUPLICATE_WARNING_LOG = "Text({0}) in \"{1}\" is already defined in \"{2}\": Using the last one";
        public const string PREFIX_WARNING_LOG = "Text({0}) in \"{1}\" does not start with \"" + CONTENT_PREFIX + "\": Text skipped";

        private readonly SortedDictionary<string, LanguageData> LanguageDict = new(StringComparer.OrdinalIgnoreCase);
        private readonly string FolderPath;
        private readonly bool IsContent;

        public PhanLocale(string folder_path, bool is_content)
        {
            FolderPath = folder_path;
            IsContent = is_content;

            if (!Directory.Exists(folder_path)) return;

            try
            {
                foreach (string item in FindFiles(folder_path, SearchOption.TopDirectoryOnly)) AddFile(item);
                foreach (string item in Directory.GetDirectories(folder_path)) AddLanguage(Path.GetFileName(item)).FileList.AddRange(FindFiles(item, SearchOption.AllDirectories));
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, FOLDER_ERROR_LOG, typeof(PhanLocale), folder_path);
            }
        }

        public string DefaultLanguage { get; private set; }
        public IReadOnlyCollection<string> LanguageList => LanguageDict.Keys;

        private sealed class LanguageData
        {
            public readonly List<string> FileList = new();
            public readonly HashSet<string> ChangedFileSet = new();

            public string MainFile;
            public Dictionary<string, (string Text, string File)> TextDict;
        }

        #region Files

        private static string[] FindFiles(string folder_path, SearchOption option)
        {
            string[] file_array = Directory.GetFiles(folder_path, $"*{PhanYAMLParser.FILE_EXTENSION}", option);

            file_array = Array.ConvertAll(file_array, item => item.Replace(Path.DirectorySeparatorChar, '/'));
            Array.Sort(file_array, StringComparer.Ordinal);

            return file_array;
        }

        private void AddFile(string file_path)
        {
            string language = Path.GetFileNameWithoutExtension(file_path);
            bool is_default = language.EndsWith(DEFAULT_IDENTIFIER, StringComparison.OrdinalIgnoreCase);
            LanguageData data;

            if (is_default) language = language.Substring(default, language.Length - DEFAULT_IDENTIFIER.Length);

            data = AddLanguage(language);
            data.FileList.Add(file_path);

            if (is_default || data.FileList.Count == 1) data.MainFile = file_path;

            if (!is_default) return;

            if (DefaultLanguage == null) DefaultLanguage = language;
            else PhanLogHub.Warning(DEFAULT_WARNING_LOG, typeof(PhanLocale), file_path, DefaultLanguage);
        }

        private LanguageData AddLanguage(string language)
        {
            if (!LanguageDict.TryGetValue(language, out LanguageData data))
            {
                data = new() { MainFile = Path.Combine(FolderPath, language + PhanYAMLParser.FILE_EXTENSION) };

                LanguageDict.Add(language, data);
            }

            return data;
        }

        #endregion

        #region Read

        public bool HasLanguage(string language) => (language != null && LanguageDict.ContainsKey(language));

        public bool TryGet(string language, string key, out string text)
        {
            text = null;

            if (!TryRead(language, out LanguageData data) || !data.TextDict.TryGetValue(key, out var item)) return false;

            text = item.Text;

            return true;
        }

        private bool TryRead(string language, out LanguageData data)
        {
            data = null;

            if (language == null || !LanguageDict.TryGetValue(language, out data)) return false;
            if (data.TextDict != null) return true;

            data.TextDict = new();

            foreach (string item in data.FileList) ReadFile(item, data.TextDict);

            return true;
        }

        private void ReadFile(string file_path, Dictionary<string, (string Text, string File)> text_dict)
        {
            Dictionary<string, string> file_dict;

            try
            {
                using StreamReader reader = File.OpenText(file_path);

                file_dict = PhanYAMLParser.Read(reader, file_path);
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, READ_ERROR_LOG, typeof(PhanLocale), file_path);

                return;
            }

            foreach (var (key, text) in file_dict)
            {
                if (IsContent && !key.StartsWith(CONTENT_PREFIX, StringComparison.Ordinal))
                {
                    PhanLogHub.Warning(PREFIX_WARNING_LOG, typeof(PhanLocale), key, file_path);

                    continue;
                }

                if (text_dict.TryGetValue(key, out var item)) PhanLogHub.Warning(DUPLICATE_WARNING_LOG, typeof(PhanLocale), key, file_path, item.File);

                text_dict[key] = (text, file_path);
            }
        }

        #endregion

        #region Write

        public void Set(string language, string key, string text)
        {
            if (LanguageDict.Count == 0)
            {
                DefaultLanguage = language;
                AddLanguage(language).MainFile = Path.Combine(FolderPath, language + DEFAULT_IDENTIFIER + PhanYAMLParser.FILE_EXTENSION);
            }
            else AddLanguage(language);

            TryRead(language, out LanguageData data);

            string file_path = (data.TextDict.TryGetValue(key, out var item) ? item.File : data.MainFile);

            data.TextDict[key] = (text, file_path);
            data.ChangedFileSet.Add(file_path);
        }

        public bool Remove(string language, string key)
        {
            if (!TryRead(language, out LanguageData data) || !data.TextDict.Remove(key, out var item)) return false;

            data.ChangedFileSet.Add(item.File);

            return true;
        }

        public bool RemoveAll(string key)
        {
            string prefix = (key + PhanYAMLParser.KEY_SEPARATOR);
            bool is_removed = false;

            foreach (string language in LanguageDict.Keys)
            {
                TryRead(language, out LanguageData data);

                foreach (string item in new List<string>(data.TextDict.Keys))
                {
                    if (item == key || item.StartsWith(prefix, StringComparison.Ordinal)) is_removed |= Remove(language, item);
                }
            }

            return is_removed;
        }

        public bool Save()
        {
            bool is_saved = true;

            foreach (LanguageData data in LanguageDict.Values)
            {
                foreach (string item in new List<string>(data.ChangedFileSet))
                {
                    if (WriteFile(item, data.TextDict)) data.ChangedFileSet.Remove(item);
                    else is_saved = false;
                }
            }

            return is_saved;
        }

        private static bool WriteFile(string file_path, Dictionary<string, (string Text, string File)> text_dict)
        {
            string temporary_path = (file_path + TEMPORARY_FILE_EXTENSION);
            List<KeyValuePair<string, string>> text_list = new();
            StringBuilder builder = new();

            foreach (var (key, item) in text_dict)
            {
                if (item.File == file_path) text_list.Add(new(key, item.Text));
            }

            PhanYAMLParser.Write(text_list, builder);

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file_path));
                File.WriteAllText(temporary_path, builder.ToString());

                if (File.Exists(file_path)) File.Replace(temporary_path, file_path, file_path + BACKUP_FILE_EXTENSION);
                else File.Move(temporary_path, file_path);
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, WRITE_ERROR_LOG, typeof(PhanLocale), file_path);

                return false;
            }

            return true;
        }

        #endregion
    }
}
