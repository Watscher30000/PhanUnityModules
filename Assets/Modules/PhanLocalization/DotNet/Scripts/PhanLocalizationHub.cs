using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net
{
    public static class PhanLocalizationHub
    {
        public const string CONFIG_SECTION = "Localization";
        public const string FOLDER_KEY = "Folder";
        public const string LANGUAGE_KEY = "Language";
        public const string FALLBACK_KEY = "Fallback";
        public const string FALLBACK_LANGUAGE_KEY = "FallbackLanguage";

        public const string CONTENT_FOLDER_NAME = "locale";
        public const string LANGUAGE_NAME_KEY = "language.name";

        public const string LOAD_ERROR_LOG = "Language({0}) not found in \"{1}\": Using Language({2})";
        public const string LANGUAGE_ERROR_LOG = "Language({0}) not found: Keeping Language({1})";
        public const string TEXT_WARNING_LOG = "Text({0}) not found for Language({1}): Showing its key";
        public const string PLACEHOLDER_WARNING_LOG = "Text({0}) uses unknown Placeholder({1}) in Language({2})";
        public const string CONTENT_ERROR_LOG = "Content({0}) could not be mounted: Folder \"{1}\" does not exist";
        public const string MOUNT_WARNING_LOG = "Content({0}) is already mounted: Replacing it";
        public const string MOUNT_ERROR_LOG = "Content({0}) is not mounted";
        public const string EDIT_ERROR_LOG = "Text({0}) can not be changed: It belongs to no mounted content";

        private static readonly Dictionary<string, PhanLocale> MountDict = new();
        private static readonly List<string> LanguageChain = new();
        private static readonly HashSet<string> LoggedSet = new();

        private static PhanLocale GameLocale = new(null, false);
        private static CultureInfo Culture = CultureInfo.InvariantCulture;
        private static string FallbackLanguage;
        private static bool IsFallback;

        public static string Language { get; private set; }
        public static IReadOnlyCollection<string> LanguageList => GameLocale.LanguageList;

        #region Runtime

        public static void Load()
        {
            string folder_path = PhanConfigHub.GetStaticPath(CONFIG_SECTION, FOLDER_KEY),
                   language = PhanConfigHub.GetString(CONFIG_SECTION, LANGUAGE_KEY);

            Clear();

            GameLocale = new(folder_path, false);
            FallbackLanguage = PhanConfigHub.GetString(CONFIG_SECTION, FALLBACK_LANGUAGE_KEY);
            IsFallback = PhanConfigHub.GetBool(CONFIG_SECTION, FALLBACK_KEY);

            if (!GameLocale.HasLanguage(language))
            {
                PhanLogHub.Error(LOAD_ERROR_LOG, typeof(PhanLocalizationHub), language, folder_path, FallbackLanguage);

                language = FallbackLanguage;
            }

            ApplyLanguage(language);
        }

        public static void Clear()
        {
            GameLocale = new(null, false);
            FallbackLanguage = null;
            IsFallback = false;

            MountDict.Clear();
            ApplyLanguage(null);
        }

        #endregion

        #region Language

        public static bool SetLanguage(string language)
        {
            string previous_language = Language;

            if (!GameLocale.HasLanguage(language))
            {
                PhanLogHub.Error(LANGUAGE_ERROR_LOG, typeof(PhanLocalizationHub), language, Language);

                return false;
            }

            if (string.Equals(language, previous_language, StringComparison.OrdinalIgnoreCase)) return true;

            ApplyLanguage(language);

            PhanConfigHub.SetString(CONFIG_SECTION, LANGUAGE_KEY, language);
            PhanEventHub.Broadcast(new PhanLanguageChanged { Language = language, PreviousLanguage = previous_language });

            return true;
        }

        public static string GetLanguageName(string language) => (GameLocale.TryGet(language, LANGUAGE_NAME_KEY, out string name) ? name : language);

        private static void ApplyLanguage(string language)
        {
            Language = language;
            Culture = FindCulture(language);

            LoggedSet.Clear();
            LanguageChain.Clear();

            AddToChain(language);

            if (!IsFallback) return;

            AddToChain(FindBaseLanguage(language));
            AddToChain(FallbackLanguage);
        }

        private static void AddToChain(string language)
        {
            if (language != null && !LanguageChain.Contains(language)) LanguageChain.Add(language);
        }

        private static string FindBaseLanguage(string language) => language?.Split(PhanPluralRule.REGION_SEPARATOR)[0];

        private static CultureInfo FindCulture(string language)
        {
            try
            {
                return new CultureInfo(language ?? string.Empty);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }

        #endregion

        #region Text

        public static string Get(string key, object context = null)
        {
            if (TryGet(key, out string text, context)) return text;

            if (LoggedSet.Add(key)) PhanLogHub.Warning(TEXT_WARNING_LOG, typeof(PhanLocalizationHub), key, Language);

            return key;
        }

        public static bool TryGet(string key, out string text, object context = null)
        {
            if (!TryFindText(key.ToLowerInvariant(), out text, out string language, out PhanLocale locale)) return false;

            if (text.IndexOf(PhanTextFormatter.END_IDENTIFIER) != -1) text = FormatText(key, text, language, locale, context);

            return true;
        }

        private static bool TryFindText(string key, out string text, out string language, out PhanLocale locale)
        {
            locale = GameLocale;

            if (TryFindText(locale, key, out text, out language)) return true;

            return (TryFindMount(key, out locale, out string content_key) && TryFindText(locale, content_key, out text, out language));
        }

        private static bool TryFindText(PhanLocale locale, string key, out string text, out string language)
        {
            foreach (string item in LanguageChain)
            {
                language = item;

                if (locale.TryGet(item, key, out text)) return true;
            }

            language = (IsFallback ? locale.DefaultLanguage : null);

            return locale.TryGet(language, key, out text);
        }

        private static string FormatText(string key, string text, string language, PhanLocale locale, object context)
        {
            return PhanTextFormatter.Format(text, context, Culture, (word, count) =>
            {
                string value = FindWord(word.ToLowerInvariant(), count, language, locale);

                if (value == null && LoggedSet.Add($"{key} {word}")) PhanLogHub.Warning(PLACEHOLDER_WARNING_LOG, typeof(PhanLocalizationHub), key, word, language);

                return value;
            });
        }

        private static string FindWord(string key, object count, string language, PhanLocale locale)
        {
            if (!key.StartsWith(PhanLocale.CONTENT_PREFIX, StringComparison.Ordinal)) locale = GameLocale;

            if (TryReadWord(locale, language, key, count, out string text)) return text;

            return (IsFallback && TryReadWord(locale, FindBaseLanguage(language), key, count, out text) ? text : null);
        }

        private static bool TryReadWord(PhanLocale locale, string language, string key, object count, out string text)
        {
            if (count == null) return locale.TryGet(language, key, out text);

            return (locale.TryGet(language, $"{key}.{PhanPluralRule.GetForm(language, count)}", out text) || locale.TryGet(language, $"{key}.{PhanPluralRule.OTHER}", out text));
        }

        #endregion

        #region Content

        public static bool Mount(string id, string content_path)
        {
            id = id.ToLowerInvariant();

            if (!Directory.Exists(content_path))
            {
                PhanLogHub.Error(CONTENT_ERROR_LOG, typeof(PhanLocalizationHub), id, content_path);

                return false;
            }

            if (MountDict.ContainsKey(id)) PhanLogHub.Warning(MOUNT_WARNING_LOG, typeof(PhanLocalizationHub), id);

            MountDict[id] = new(Path.Combine(content_path, CONTENT_FOLDER_NAME), true);

            return true;
        }

        public static bool Unmount(string id) => MountDict.Remove(id.ToLowerInvariant());

        public static bool Save(string id) => (TryGetMount(id, out PhanLocale locale) && locale.Save());

        public static IReadOnlyCollection<string> GetLanguageList(string id) => (TryGetMount(id, out PhanLocale locale) ? locale.LanguageList : Array.Empty<string>());

        public static bool TryGet(string language, string key, out string text)
        {
            key = key.ToLowerInvariant();

            if (GameLocale.TryGet(language, key, out text)) return true;

            return (TryFindMount(key, out PhanLocale locale, out string content_key) && locale.TryGet(language, content_key, out text));
        }

        public static bool Set(string language, string key, string text)
        {
            if (text == null) return Remove(language, key);
            if (!TryFindEditable(key, out PhanLocale locale, out string content_key)) return false;

            locale.Set(language, content_key, text);

            return true;
        }

        public static bool Remove(string language, string key)
            => (TryFindEditable(key, out PhanLocale locale, out string content_key) && locale.Remove(language, content_key));

        public static bool RemoveAll(string key)
            => (TryFindEditable(key, out PhanLocale locale, out string content_key) && locale.RemoveAll(content_key));

        private static bool TryGetMount(string id, out PhanLocale locale)
        {
            if (MountDict.TryGetValue(id.ToLowerInvariant(), out locale)) return true;

            PhanLogHub.Error(MOUNT_ERROR_LOG, typeof(PhanLocalizationHub), id);

            return false;
        }

        private static bool TryFindEditable(string key, out PhanLocale locale, out string content_key)
        {
            if (TryFindMount(key.ToLowerInvariant(), out locale, out content_key)) return true;

            PhanLogHub.Error(EDIT_ERROR_LOG, typeof(PhanLocalizationHub), key);

            return false;
        }

        private static bool TryFindMount(string key, out PhanLocale locale, out string content_key)
        {
            content_key = null;
            locale = null;

            for (int i = key.LastIndexOf(PhanYAMLParser.KEY_SEPARATOR); i > 0; i = key.LastIndexOf(PhanYAMLParser.KEY_SEPARATOR, i - 1))
            {
                if (!MountDict.TryGetValue(key.Substring(default, i), out locale)) continue;

                content_key = (PhanLocale.CONTENT_PREFIX + key.Substring(i + 1));

                return true;
            }

            return false;
        }

        #endregion
    }
}
