using System;
using System.Globalization;

namespace Phan.PhanLocalization.Net
{
    public static class PhanPluralRule
    {
        public const string ZERO = "zero";
        public const string ONE = "one";
        public const string TWO = "two";
        public const string FEW = "few";
        public const string MANY = "many";
        public const string OTHER = "other";

        public const char REGION_SEPARATOR = '-';

        private const double MILLION = 1000000;

        public static string GetForm(string language, object value)
        {
            string text = Convert.ToString(value, CultureInfo.InvariantCulture);

            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) return OTHER;

            language = language.ToLowerInvariant();

            if (language != "pt-pt") language = language.Split(REGION_SEPARATOR)[0];

            return FindForm(language, Math.Abs(number));
        }

        private static string FindForm(string language, double number)
        {
            switch (language)
            {
                case "bo": case "dz": case "id": case "ig": case "ja": case "jv": case "km": case "ko": case "lo": case "ms":
                case "my": case "sah": case "su": case "th": case "to": case "vi": case "wo": case "yo": case "yue": case "zh":
                    return OTHER;

                case "am": case "as": case "bn": case "fa": case "gu": case "hi": case "kn": case "zu":
                    return (number <= 1 ? ONE : OTHER);

                case "ak": case "ln": case "mg": case "pa": case "si": case "ti": case "wa":
                    return (IsBetween(number, 0, 1) ? ONE : OTHER);

                case "ff": case "hy": case "kab":
                    return (number < 2 ? ONE : OTHER);

                case "da":
                    return (number > 0 && number < 2 ? ONE : OTHER);

                case "fr": case "pt":
                    return (number < 2 ? ONE : FindMillionForm(number));

                case "ca": case "es": case "it": case "pt-pt":
                    return (number == 1 ? ONE : FindMillionForm(number));

                case "is": case "mk":
                    return (EndsInOne(number) ? ONE : OTHER);

                case "bs": case "hr": case "sr":
                    return FindSlavicForm(number, OTHER);

                case "be": case "ru": case "uk":
                    return FindSlavicForm(number, MANY);

                case "pl":
                    if (number == 1) return ONE;

                    return (EndsInOne(number) ? MANY : FindSlavicForm(number, MANY));

                case "cs": case "sk":
                    if (number == 1) return ONE;
                    if (IsBetween(number, 2, 4)) return FEW;

                    return (IsWhole(number) ? OTHER : MANY);

                case "sl":
                    if (number % 100 == 1) return ONE;
                    if (number % 100 == 2) return TWO;

                    return (IsBetween(number % 100, 3, 4) || !IsWhole(number) ? FEW : OTHER);

                case "lt":
                    if (!IsWhole(number)) return MANY;
                    if (number % 10 == 0 || IsBetween(number % 100, 11, 19)) return OTHER;

                    return (number % 10 == 1 ? ONE : FEW);

                case "lv":
                    if (number % 10 == 0 || IsBetween(number % 100, 11, 19)) return ZERO;

                    return (number % 10 == 1 ? ONE : OTHER);

                case "ro":
                    if (number == 1) return ONE;

                    return (number == 0 || IsBetween(number % 100, 1, 19) || !IsWhole(number) ? FEW : OTHER);

                case "ceb": case "fil": case "tl":
                    return (number % 10 == 4 || number % 10 == 6 || number % 10 == 9 ? OTHER : ONE);

                case "he":
                    if (number == 2) return TWO;

                    return (number > 0 && number <= 1 ? ONE : OTHER);

                case "ar":
                    if (number == 0) return ZERO;
                    if (number == 1) return ONE;
                    if (number == 2) return TWO;
                    if (IsBetween(number % 100, 3, 10)) return FEW;

                    return (IsBetween(number % 100, 11, 99) ? MANY : OTHER);

                case "mt":
                    if (number == 1) return ONE;
                    if (number == 2) return TWO;
                    if (number == 0 || IsBetween(number % 100, 3, 10)) return FEW;

                    return (IsBetween(number % 100, 11, 19) ? MANY : OTHER);

                case "ga":
                    if (number == 1) return ONE;
                    if (number == 2) return TWO;
                    if (IsBetween(number, 3, 6)) return FEW;

                    return (IsBetween(number, 7, 10) ? MANY : OTHER);

                case "cy":
                    if (number == 0) return ZERO;
                    if (number == 1) return ONE;
                    if (number == 2) return TWO;
                    if (number == 3) return FEW;

                    return (number == 6 ? MANY : OTHER);

                default:
                    return (number == 1 ? ONE : OTHER);
            }
        }

        private static string FindMillionForm(double number) => (number != 0 && number % MILLION == 0 ? MANY : OTHER);

        private static string FindSlavicForm(double number, string whole_form)
        {
            if (EndsInOne(number)) return ONE;
            if (IsBetween(number % 10, 2, 4) && !IsBetween(number % 100, 12, 14)) return FEW;

            return (IsWhole(number) ? whole_form : OTHER);
        }

        private static bool EndsInOne(double number) => (number % 10 == 1 && number % 100 != 11);

        private static bool IsBetween(double number, int minimum, int maximum) => (IsWhole(number) && number >= minimum && number <= maximum);

        private static bool IsWhole(double number) => (number % 1 == 0);
    }
}
