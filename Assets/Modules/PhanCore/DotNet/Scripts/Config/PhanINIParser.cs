using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Phan.PhanCore.Net
{
    public static class PhanINIParser
    {
        public const string FILE_EXTENSION = ".ini";

        public const char COMMENT_IDENTIFIER = '#';
        public const char SECTION_START_IDENTIFIER = '[';
        public const char SECTION_END_IDENTIFIER = ']';
        public const char KEY_VALUE_IDENTIFIER = '=';

        public const string FIRST_ORIGIN_TEXT = "First Location:";
        public const string LAST_ORIGIN_TEXT = "Last Location:";
        public const string RUNTIME_ORIGIN_TEXT = "runtime";

        public const string SECTION_FORMAT_ERROR_LOG = "INI Invalid Section Format: Section skipped";
        public const string SECTION_MISSING_WARNING_LOG = "INI Entry outside Section: Entry {0} skipped";

        public const string ENTRY_FORMAT_ERROR_LOG = "INI Invalid Entry Format: Entry skipped";
        public const string ENTRY_NULL_WARNING_LOG = "INI Entry Value: Entry {0} is null";

        #region Read

        public static Dictionary<string, PhanINISection> Read(TextReader reader, string file_name)
        {
            Dictionary<string, PhanINISection> result_dict = new();
            PhanINISection section = null;
            PhanINIEntry? entry = null;
            uint line_number = default;
            bool skip = false;
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                line_number++;

                if (string.IsNullOrEmpty(line) || line.StartsWith(COMMENT_IDENTIFIER)) continue;
                else if (line.StartsWith(SECTION_START_IDENTIFIER))
                {
                    skip = false;

                    section = ReadSection(line, file_name, line_number);

                    if (section == null)
                    {
                        skip = true;
                        continue;
                    }

                    if (result_dict.ContainsKey(section.Key))
                    {
                        section = result_dict[section.Key];
                        section.SetLineNumber(line_number);
                    }
                    else result_dict.Add(section.Key, section);
                }
                else if (skip) continue;
                else
                {
                    entry = ReadEntry(line, file_name, line_number);

                    if (!entry.HasValue) continue;
                    else if (section == null)
                    {
                        PhanLogHub.WarningAt(SECTION_MISSING_WARNING_LOG, typeof(PhanINIParser), file_name, line_number, entry.Value.Key);

                        continue;
                    }

                    section.SetEntry(entry.Value);
                }
            }

            return result_dict;
        }

        private static PhanINISection ReadSection(string line, string file_name, uint line_number)
        {
            string name = ExtractStringBetweenCharacters(line, SECTION_START_IDENTIFIER, SECTION_END_IDENTIFIER).Trim();

            if (string.IsNullOrEmpty(name))
            {
                PhanLogHub.ErrorAt(SECTION_FORMAT_ERROR_LOG, typeof(PhanINIParser), file_name, line_number);

                return null;
            }

            return new(name, file_name, line_number);
        }

        private static PhanINIEntry? ReadEntry(string line, string file_name, uint line_number)
        {
            int split = line.IndexOf(KEY_VALUE_IDENTIFIER);
            string key, value;

            if (split < 1)
            {
                PhanLogHub.ErrorAt(ENTRY_FORMAT_ERROR_LOG, typeof(PhanINIParser), file_name, line_number);

                return null;
            }

            key = line.Substring(default, split).Trim();
            value = line.Substring(split + 1).Trim();

            if (string.IsNullOrEmpty(key))
            {
                PhanLogHub.ErrorAt(ENTRY_FORMAT_ERROR_LOG, typeof(PhanINIParser), file_name, line_number);

                return null;
            }

            if (string.IsNullOrEmpty(value))
            {
                PhanLogHub.WarningAt(ENTRY_NULL_WARNING_LOG, typeof(PhanINIParser), file_name, line_number, key);

                value = null;
            }

            return new(key, value, file_name, line_number);
        }

        #endregion

        #region Write

        public static void Write(IEnumerable<PhanINISection> section_list, StringBuilder builder, bool with_origin = false)
        {
            foreach (var item in section_list) WriteSection(item, builder, with_origin);
        }

        private static void WriteSection(PhanINISection section, StringBuilder builder, bool with_origin = false)
        {
            if (section.Key == null || section.Key == string.Empty)
            {
                PhanLogHub.Error(SECTION_FORMAT_ERROR_LOG, typeof(PhanINIParser));

                return;
            }

            if (!HasValue(section)) return;

            if (with_origin)
            {
                builder.AppendLine(
                    $"{COMMENT_IDENTIFIER} {FIRST_ORIGIN_TEXT} {(section.OriginFileName == null ? RUNTIME_ORIGIN_TEXT : $"{section.OriginFileName}:{section.OriginLineNumber}")}"
                );
                builder.AppendLine(
                    $"{COMMENT_IDENTIFIER} {LAST_ORIGIN_TEXT} {(section.FileName == null ? RUNTIME_ORIGIN_TEXT : $"{section.FileName}:{section.LineNumber}")}"
                );
            }

            builder.AppendLine($"{SECTION_START_IDENTIFIER}{section.Key}{SECTION_END_IDENTIFIER}");

            foreach (var item in section.EntryDict) WriteEntry(item.Key, item.Value, builder, with_origin);

            builder.AppendLine();
        }

        private static bool HasValue(PhanINISection section)
        {
            foreach (PhanINIEntry item in section.EntryDict.Values)
            {
                if (!string.IsNullOrEmpty(item.Value)) return true;
            }

            return false;
        }

        private static void WriteEntry(string key, PhanINIEntry entry, StringBuilder builder, bool with_origin = false)
        {
            if (string.IsNullOrEmpty(entry.Value)) return;

            if (with_origin) builder.AppendLine(
                $"{COMMENT_IDENTIFIER} {LAST_ORIGIN_TEXT} {(entry.FileName == null ? RUNTIME_ORIGIN_TEXT : $"{entry.FileName}:{entry.LineNumber}")}"
            );

            builder.AppendLine($"{entry.Key} {KEY_VALUE_IDENTIFIER} {entry.Value}");
        }

        #endregion

        public static string ExtractStringBetweenCharacters(string input, char start, char end)
        {
            string result = string.Empty;
            int from = input.IndexOf(start),
                to;

            if (from != -1)
            {
                to = input.IndexOf(end, from + 1);

                if (to != -1) result = input.Substring(from + 1, to - from - 1);
            }

            return result;
        }
    }
}
