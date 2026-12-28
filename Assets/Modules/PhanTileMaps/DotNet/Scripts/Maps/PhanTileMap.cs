using Phan.PhanEntities.Net;
using System;
using System.Collections.Generic;
using System.IO;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTileMap : PhanEntity<PhanTileMapTemplate>
    {
        public PhanTileMap() : base()
        {
            this.Grid = new();
            this.OccupantDict = new();
            this.LoadedKey = string.Empty;
        }
        public PhanTileMap(PhanTileMapTemplate template) : this()
        {
            this.SetTemplate(template);
            this.Grid.SetBefore(template.Grid);
        }

        public PhanTileGrid Grid { get; protected set; }
        public string TemplateKey => (this.Template?.Database?.LocKey ?? this.LoadedKey);

        protected Dictionary<PhanTilePosition, List<PhanData>> OccupantDict { get; set; }
        protected string LoadedKey { get; set; }

        #region Occupants

        public void Enter(PhanTilePosition position, PhanData occupant)
        {
            if (!this.OccupantDict.TryGetValue(position, out var occupants))
            {
                occupants = new();

                this.OccupantDict.Add(position, occupants);
            }

            occupants.Add(occupant);
        }

        public bool Leave(PhanTilePosition position, PhanData occupant)
        {
            if (!this.OccupantDict.TryGetValue(position, out var occupants)) return false;
            if (!occupants.Remove(occupant)) return false;

            if (occupants.Count == 0) this.OccupantDict.Remove(position);

            return true;
        }

        public IReadOnlyList<PhanData> GetOccupants(PhanTilePosition position)
        {
            if (this.OccupantDict.TryGetValue(position, out var occupants)) return occupants;

            return Array.Empty<PhanData>();
        }

        #endregion

        #region Read & Write

        public override void Read(BinaryReader reader)
        {
            base.Read(reader);

            this.LoadedKey = reader.ReadString();
        }

        public override void Write(BinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(this.TemplateKey);
        }

        #endregion
    }
}
