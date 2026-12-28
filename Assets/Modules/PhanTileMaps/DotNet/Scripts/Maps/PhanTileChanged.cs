using Phan.PhanCore.Net;

namespace Phan.PhanTileMaps.Net
{
    public struct PhanTileChanged : IPhanEvent
    {
        public PhanTileMap Map;
        public PhanTilePosition Position;
    }
}
