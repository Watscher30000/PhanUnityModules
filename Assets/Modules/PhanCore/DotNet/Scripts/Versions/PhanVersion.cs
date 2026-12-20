using System;
using System.Globalization;

namespace Phan.PhanCore.Net
{
    public readonly struct PhanVersion : IEquatable<PhanVersion>, IComparable<PhanVersion>
    {
        public const string PARSE_ERROR_LOG = "Version({0}) is invalid: Returning Zero";

        public const char SEPARATOR = '.';
        public const int PART_COUNT = 3;
        public const NumberStyles PART_STYLE = (NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite);

        public static readonly PhanVersion Zero = new(0, 0, 0);

        public PhanVersion(uint major, uint minor, uint patch)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
        }

        public uint Major { get; }
        public uint Minor { get; }
        public uint Patch { get; }

        #region Parse

        public static PhanVersion Parse(string text)
        {
            if (TryParse(text, out PhanVersion version)) return version;

            PhanLogHub.Error(PARSE_ERROR_LOG, typeof(PhanVersion), text);

            return Zero;
        }

        public static bool TryParse(string text, out PhanVersion version)
        {
            version = Zero;

            if (string.IsNullOrEmpty(text)) return false;

            string[] part_array = text.Split(SEPARATOR);
            uint[] value_array = new uint[PART_COUNT];

            for (int i = 0; i < Math.Min(part_array.Length, PART_COUNT); i++)
            {
                if (!uint.TryParse(part_array[i], PART_STYLE, CultureInfo.InvariantCulture, out value_array[i])) return false;
            }

            version = new(value_array[0], value_array[1], value_array[2]);

            return true;
        }

        #endregion

        #region Compare

        public int CompareTo(PhanVersion other)
        {
            if (Major != other.Major) return Major.CompareTo(other.Major);
            if (Minor != other.Minor) return Minor.CompareTo(other.Minor);

            return Patch.CompareTo(other.Patch);
        }

        public bool Equals(PhanVersion other) => ((Major == other.Major) && (Minor == other.Minor) && (Patch == other.Patch));

        public override bool Equals(object obj) => ((obj is PhanVersion other) && Equals(other));

        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch);

        public static bool operator ==(PhanVersion left, PhanVersion right) => left.Equals(right);
        public static bool operator !=(PhanVersion left, PhanVersion right) => !left.Equals(right);
        public static bool operator <(PhanVersion left, PhanVersion right) => (left.CompareTo(right) < 0);
        public static bool operator >(PhanVersion left, PhanVersion right) => (left.CompareTo(right) > 0);
        public static bool operator <=(PhanVersion left, PhanVersion right) => (left.CompareTo(right) <= 0);
        public static bool operator >=(PhanVersion left, PhanVersion right) => (left.CompareTo(right) >= 0);

        #endregion

        #region Compatibility

        public bool IsCompatible(PhanVersion required) => ((Major == required.Major) && (this >= required));

        #endregion

        #region Text

        public override string ToString() => $"{Major}{SEPARATOR}{Minor}{SEPARATOR}{Patch}";

        #endregion
    }
}
