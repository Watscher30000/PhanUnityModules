using System;
using System.Globalization;
using System.Text;

namespace Phan.PhanLocalization.Net
{
    public static class PhanTextFormatter
    {
        public const char START_IDENTIFIER = '{';
        public const char END_IDENTIFIER = '}';
        public const char COUNT_IDENTIFIER = ':';

        public static string Format(string text, object context, CultureInfo culture, Func<string, object, string> find_word)
        {
            StringBuilder builder = new();
            int index = default,
                end;

            while ((end = text.IndexOf(END_IDENTIFIER, index)) != -1)
            {
                int start = text.LastIndexOf(START_IDENTIFIER, end, end - index + 1);
                string value = null;

                if (start != -1) value = FindValue(text.Substring(start + 1, end - start - 1), context, culture, find_word);

                if (value == null) builder.Append(text, index, end - index + 1);
                else builder.Append(text, index, start - index).Append(value);

                index = (end + 1);
            }

            return builder.Append(text, index, text.Length - index).ToString();
        }

        private static string FindValue(string name, object context, CultureInfo culture, Func<string, object, string> find_word)
        {
            int index = name.IndexOf(COUNT_IDENTIFIER);
            object value;

            if (index != -1 && PhanTextContextHub.TryGetValue(context, name.Substring(index + 1), out value)) return find_word(name.Substring(default, index), value);

            return (PhanTextContextHub.TryGetValue(context, name, out value) ? Convert.ToString(value, culture) : find_word(name, null));
        }
    }
}
