using System;

namespace Phan.PhanTileMaps.Net
{
    [Flags]
    public enum PhanTileFlags : byte
    {
        NONE         = 0b0000_0000,
        BLOCKS_SIGHT = 0b0000_0001,
        ON_LIQUID    = 0b0000_0010
    }
}
