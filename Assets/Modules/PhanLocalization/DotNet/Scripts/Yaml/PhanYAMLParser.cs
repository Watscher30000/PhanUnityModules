using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net
{
    public static class PhanYAMLParser
    {
        public const string FILE_EXTENSION = ".yaml";

        public const char COMMENT_IDENTIFIER = '#';
        public const char KEY_VALUE_IDENTIFIER = ':';
        public const char KEY_SEPARATOR = '.';
        public const char SINGLE_QUOTE_IDENTIFIER = '\'';
        public const char DOUBLE_QUOTE_IDENTIFIER = '"';
        public const char ESCAPE_IDENTIFIER = '\\';
        public const char LINE_BREAK = '\n';

        public const string BLOCK_IDENTIFIER = "|";
        public const string BLOCK_STRIP_IDENTIFIER = "|-";

        public const string FORMAT_ERROR_LOG = "YAML Invalid Line Format: Line skipped";
        public const string INDENT_ERROR_LOG = "YAML Invalid Indentation: Line skipped";
        public const string TEXT_ERROR_LOG = "YAML Invalid Text Format: Text({0}) skipped, write it in one line with \"quotes\"";
        public const string DUPLICATE_WARNING_LOG = "YAML Text({0}) is defined more than once: Using the last one";
        public const string KEY_ERROR_LOG = "YAML Invalid Key: Text({0}) can not be written";

        private const string INDICATORS = ",[]{}#&*!|>'\"%@`";
        private const string SPACED_INDICATORS = "-?:";

        private const string KEY_VALUE_SEPARATOR = ": ";
        private const string COMMENT_SEPARATOR = " #";

        #region Read

        public static Dictionary<string, string> Read(TextReader reader, string file_name)
        {
            Dictionary<string, string> result_dict = new();
            Stack<(int Indent, string Prefix)> group_stack = new();
            List<string> line_list = new();
            int skip_indent = int.MaxValue;
            string raw;

            while ((raw = reader.ReadLine()) != null) line_list.Add(raw);

            group_stack.Push((FindNextIndent(line_list, 0), string.Empty));

            for (int i = 0; i < line_list.Count; i++)
            {
                string line = line_list[i].Trim();
                uint line_number = (uint)(i + 1);
                int indent = ReadIndent(line_list[i]);

                if (IsIgnored(line) || indent > skip_indent) continue;

                skip_indent = int.MaxValue;

                while (group_stack.Count > 1 && indent < group_stack.Peek().Indent) group_stack.Pop();

                if (indent != group_stack.Peek().Indent || char.IsWhiteSpace(line_list[i][indent]))
                {
                    PhanLogHub.ErrorAt(INDENT_ERROR_LOG, typeof(PhanYAMLParser), file_name, line_number);

                    skip_indent = indent;
                    continue;
                }

                if (!TryReadKey(line, out string key, out string value))
                {
                    PhanLogHub.ErrorAt(FORMAT_ERROR_LOG, typeof(PhanYAMLParser), file_name, line_number);

                    skip_indent = indent;
                    continue;
                }

                key = (group_stack.Peek().Prefix + key.ToLowerInvariant());

                if (value.Length == 0)
                {
                    int next_indent = FindNextIndent(line_list, i + 1);

                    if (next_indent > indent) group_stack.Push((next_indent, key + KEY_SEPARATOR));

                    continue;
                }

                if (value == BLOCK_IDENTIFIER || value == BLOCK_STRIP_IDENTIFIER) value = ReadBlock(line_list, ref i, indent);
                else if (!TryReadText(value, out value))
                {
                    PhanLogHub.ErrorAt(TEXT_ERROR_LOG, typeof(PhanYAMLParser), file_name, line_number, key);

                    skip_indent = indent;
                    continue;
                }

                if (result_dict.ContainsKey(key)) PhanLogHub.WarningAt(DUPLICATE_WARNING_LOG, typeof(PhanYAMLParser), file_name, line_number, key);

                result_dict[key] = value;
            }

            return result_dict;
        }

        private static bool IsIgnored(string line) => (line.Length == 0 || line[0] == COMMENT_IDENTIFIER);

        private static int ReadIndent(string line)
        {
            int indent = default;

            while (indent < line.Length && line[indent] == ' ') indent++;

            return indent;
        }

        private static int FindNextIndent(List<string> line_list, int index)
        {
            for (int i = index; i < line_list.Count; i++)
            {
                if (!IsIgnored(line_list[i].Trim())) return ReadIndent(line_list[i]);
            }

            return default;
        }

        private static bool TryReadKey(string line, out string key, out string value)
        {
            int end;

            value = null;

            if (IsQuote(line[0]))
            {
                if (!TryReadQuoted(line, out key, out end)) return false;
            }
            else
            {
                end = line.IndexOf(KEY_VALUE_SEPARATOR, StringComparison.Ordinal);

                if (end == -1) end = (line.Length - 1);

                key = line.Substring(default, end).TrimEnd();
            }

            value = line.Substring(end);

            if (!IsPlain(key) || (value != KEY_VALUE_IDENTIFIER.ToString() && !value.StartsWith(KEY_VALUE_SEPARATOR, StringComparison.Ordinal))) return false;

            value = RemoveComment(value.Substring(1));

            return true;
        }

        private static bool TryReadText(string value, out string text)
        {
            if (IsQuote(value[0])) return (TryReadQuoted(value, out text, out int end) && end == value.Length);

            text = value;

            return IsPlain(value);
        }

        private static bool TryReadQuoted(string line, out string text, out int end)
        {
            StringBuilder builder = new();
            char quote = line[0];

            text = null;

            for (end = 1; end < line.Length; end++)
            {
                if (line[end] == quote)
                {
                    end++;

                    if (quote == DOUBLE_QUOTE_IDENTIFIER || end == line.Length || line[end] != quote)
                    {
                        text = builder.ToString();

                        return true;
                    }

                    builder.Append(quote);
                }
                else if (line[end] != ESCAPE_IDENTIFIER || quote == SINGLE_QUOTE_IDENTIFIER) builder.Append(line[end]);
                else if (!TryReadEscape(line, ref end, builder)) return false;
            }

            return false;
        }

        private static bool TryReadEscape(string line, ref int index, StringBuilder builder)
        {
            int length;

            index++;

            if (index == line.Length) return false;

            switch (line[index])
            {
                case 'n': builder.Append(LINE_BREAK); return true;
                case 't': builder.Append('\t'); return true;
                case DOUBLE_QUOTE_IDENTIFIER:
                case ESCAPE_IDENTIFIER: builder.Append(line[index]); return true;
                case 'x': length = 2; break;
                case 'u': length = 4; break;
                default: return false;
            }

            if (index + length >= line.Length) return false;
            if (!ushort.TryParse(line.Substring(index + 1, length), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code)) return false;

            builder.Append((char)code);
            index += length;

            return true;
        }

        private static string ReadBlock(List<string> line_list, ref int index, int parent_indent)
        {
            StringBuilder builder = new();
            int block_indent = default;

            while (index + 1 < line_list.Count)
            {
                string line = line_list[index + 1];

                if (!string.IsNullOrWhiteSpace(line))
                {
                    int indent = ReadIndent(line);

                    if (block_indent == default) block_indent = indent;
                    if (indent <= parent_indent || indent < block_indent) break;

                    builder.Append(line, block_indent, line.Length - block_indent);
                }

                builder.Append(LINE_BREAK);
                index++;
            }

            return builder.ToString().TrimEnd(LINE_BREAK);
        }

        private static string RemoveComment(string value)
        {
            int start = default,
                index;

            value = value.Trim();

            if (IsIgnored(value)) return string.Empty;
            if (IsQuote(value[0]) && !TryReadQuoted(value, out _, out start)) return value;

            index = value.IndexOf(COMMENT_SEPARATOR, start, StringComparison.Ordinal);

            return (index == -1 ? value : value.Substring(default, index).TrimEnd());
        }

        private static bool IsQuote(char character) => (character == SINGLE_QUOTE_IDENTIFIER || character == DOUBLE_QUOTE_IDENTIFIER);

        private static bool IsPlain(string text)
        {
            if (string.IsNullOrEmpty(text) || INDICATORS.IndexOf(text[0]) != -1) return false;
            if (SPACED_INDICATORS.IndexOf(text[0]) != -1 && (text.Length == 1 || text[1] == ' ')) return false;

            return (!text.EndsWith(KEY_VALUE_IDENTIFIER) && !text.Contains(KEY_VALUE_SEPARATOR) && !text.Contains(COMMENT_SEPARATOR));
        }

        #endregion

        #region Write

        public static void Write(IEnumerable<KeyValuePair<string, string>> text_list, StringBuilder builder)
        {
            foreach (var item in text_list) WriteText(item.Key, item.Value, builder);
        }

        private static void WriteText(string key, string text, StringBuilder builder)
        {
            if (text == null) return;

            if (!IsPlain(key))
            {
                PhanLogHub.Error(KEY_ERROR_LOG, typeof(PhanYAMLParser), key);

                return;
            }

            builder.Append(key).Append(KEY_VALUE_SEPARATOR).Append(DOUBLE_QUOTE_IDENTIFIER);

            foreach (char item in text) WriteCharacter(item, builder);

            builder.Append(DOUBLE_QUOTE_IDENTIFIER).AppendLine();
        }

        private static void WriteCharacter(char character, StringBuilder builder)
        {
            if (character == LINE_BREAK) builder.Append(ESCAPE_IDENTIFIER).Append('n');
            else if (character == '\t') builder.Append(ESCAPE_IDENTIFIER).Append('t');
            else if (character == DOUBLE_QUOTE_IDENTIFIER || character == ESCAPE_IDENTIFIER) builder.Append(ESCAPE_IDENTIFIER).Append(character);
            else if (char.IsControl(character)) builder.Append(ESCAPE_IDENTIFIER).Append('u').Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
            else builder.Append(character);
        }

        #endregion
    }
}
