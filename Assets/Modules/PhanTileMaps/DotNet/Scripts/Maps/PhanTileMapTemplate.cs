using Phan.PhanEntities.Net;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTileMapTemplate : PhanTemplate
    {
        public PhanTileMapTemplate() : base()
        {
            this.Grid = new();
        }

        public PhanTileGrid Grid { get; protected set; }
    }
}
