namespace Phan.PhanCore.Net
{
    public static class PhanRandomHash
    {
        public const ulong GOLDEN_GAMMA = 0x9E3779B97F4A7C15UL;

        public const ulong FNV_OFFSET = 0xCBF29CE484222325UL;
        public const ulong FNV_PRIME = 0x100000001B3UL;

        public const float FLOAT_DIVISOR = 16777215f;

        #region Mix

        public static ulong Mix(ulong value)
        {
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;

            return (value ^ (value >> 31));
        }

        private static ulong Combine(ulong hash, int value) => Mix(hash ^ (uint)value);

        public static float ToFloat(ulong value) => ((value >> 40) / FLOAT_DIVISOR);

        #endregion

        #region Hash

        public static ulong Hash(string text)
        {
            ulong hash = FNV_OFFSET;

            foreach (char item in text) hash = ((hash ^ item) * FNV_PRIME);

            return Mix(hash);
        }

        public static ulong Hash(ulong seed, int x) => Combine(Mix(seed + GOLDEN_GAMMA), x);

        public static ulong Hash(ulong seed, int x, int y) => Combine(Hash(seed, x), y);

        public static ulong Hash(ulong seed, int x, int y, int z) => Combine(Hash(seed, x, y), z);

        #endregion

        #region HashFloat

        public static float HashFloat(ulong seed, int x) => ToFloat(Hash(seed, x));

        public static float HashFloat(ulong seed, int x, int y) => ToFloat(Hash(seed, x, y));

        public static float HashFloat(ulong seed, int x, int y, int z) => ToFloat(Hash(seed, x, y, z));

        #endregion
    }
}
