using System.Collections.Generic;

namespace Phan.PhanCore.Net
{
    public sealed class PhanRandom
    {
        public const float CHANCE_SCALE = 16777216f;

        public PhanRandom(ulong seed) => State = seed;

        public PhanRandom(string seed) : this(PhanRandomHash.Hash(seed)) { }

        public ulong State { get; set; }

        #region Next

        public ulong NextULong()
        {
            State += PhanRandomHash.GOLDEN_GAMMA;

            return PhanRandomHash.Mix(State);
        }

        public uint NextUInt() => (uint)(NextULong() >> 32);

        public int NextInt(int min, int max)
        {
            if (min > max) (min, max) = (max, min);

            ulong range = ((ulong)((long)max - min) + 1);

            if (range > uint.MaxValue) return (int)NextUInt();

            return (int)(min + (long)NextBelow((uint)range));
        }

        private uint NextBelow(uint range)
        {
            ulong product = ((ulong)NextUInt() * range);
            uint low = (uint)product;

            if (low < range)
            {
                uint threshold = ((0u - range) % range);

                while (low < threshold)
                {
                    product = ((ulong)NextUInt() * range);
                    low = (uint)product;
                }
            }

            return (uint)(product >> 32);
        }

        public float NextFloat() => PhanRandomHash.ToFloat(NextULong());

        public float NextFloat(float min, float max)
        {
            float value = NextFloat();

            return ((min * (1f - value)) + (max * value));
        }

        public bool NextBool() => ((NextULong() >> 63) == 1);

        public bool Chance(float probability) => ((NextULong() >> 40) < (probability * CHANCE_SCALE));

        #endregion

        #region Collection

        public T PickObject<T>(IReadOnlyList<T> list) where T : class
            => ((list.Count == 0) ? null : list[NextInt(0, list.Count - 1)]);

        public T? PickValue<T>(IReadOnlyList<T> list) where T : struct
            => ((list.Count == 0) ? (T?)null : list[NextInt(0, list.Count - 1)]);

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = (list.Count - 1); i > 0; i--)
            {
                int j = NextInt(0, i);

                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        #endregion

        #region Fork

        public PhanRandom Fork() => new PhanRandom(NextULong());

        #endregion
    }
}
