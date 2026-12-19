using System;

namespace Phan.PhanCore.Net
{
    public static class PhanRandomHub
    {
        static PhanRandomHub() => SetSeed((ulong)DateTime.UtcNow.Ticks);

        public static ulong Seed { get; private set; }
        public static PhanRandom Master { get; } = new(0);

        #region Seed

        public static void SetSeed(ulong seed)
        {
            Seed = seed;
            Master.State = seed;
        }

        public static void SetSeed(string seed) => SetSeed(PhanRandomHash.Hash(seed));

        #endregion

        #region Instance

        public static PhanRandom CreateInstance() => Master.Fork();

        #endregion
    }
}
