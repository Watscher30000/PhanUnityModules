using Phan.PhanCore.Net;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Phan.PhanEntities.Net
{
    public abstract class PhanDatabase : IPhanService
    {
        protected PhanDatabase(string name, string content_id = null)
        {
            this.Name = name;
            this.ContentID = content_id;
            this.LocKey = GenerateLocKey(name, content_id);
        }

        public string Name { get; protected set; }
        public string ContentID { get; protected set; }
        public string LocKey { get; protected set; }

        protected static string GenerateLocKey(string name, string content_id)
            => (content_id == null ? $"{name}." : $"{content_id}.{name}.");
    }

    public abstract class PhanDatabase<T> : PhanDatabase where T : PhanData, new()
    {
        public const string MISSING_ERROR_LOG = "Entry({0}{1}) not found: Returning null";
        public const string REPLACE_WARNING_LOG = "Entry({0}{1}) already exists: Replacing it";
        public const string WRITE_ERROR_LOG = "Database({0}) could not be written";
        public const string READ_ERROR_LOG = "Database({0}) could not be read completely";
        public const string HEADER_ERROR_LOG = "Database({0}) can not read Database({1})";

        protected PhanDatabase(string name, string content_id) : base(name, content_id)
        {
            this.DataDict = new();
            this.FreeIDSet = new();
            this.FreeID = PhanData.FIRST_ID;
        }

        public Dictionary<uint, T> DataDict { get; protected set; }
        protected SortedSet<uint> FreeIDSet { get; set; }
        protected uint FreeID { get; set; }

        #region Data

        public virtual T Get(uint id)
        {
            if (!TryGet(id, out T entry)) PhanLogHub.Error(MISSING_ERROR_LOG, typeof(PhanDatabase), LocKey, id);

            return entry;
        }

        public virtual bool TryGet(uint id, out T entry) => this.DataDict.TryGetValue(id, out entry);

        public virtual bool TryGetReference(ref PhanValueReference<T> reference, out T entry, bool force_lookup = false)
        {
            entry = reference.Data;

            if (!reference.IsNull && !force_lookup) return true;

            if (!this.TryGet(reference.ID, out entry)) return false;

            reference.Set(entry);

            return true;
        }

        public virtual bool TryGetReference(PhanObjectReference<T> reference, out T entry, bool force_lookup = false)
        {
            entry = null;

            if (reference == null) return false;

            entry = reference.Data;

            if (!reference.IsNull && !force_lookup) return true;

            if (!this.TryGet(reference.ID, out entry)) return false;

            reference.Set(entry);

            return true;
        }

        public virtual bool Set(T entry)
        {
            if (entry == null) return false;

            if (this.Contains(entry.ID))
            {
                PhanLogHub.Warning(REPLACE_WARNING_LOG, typeof(PhanDatabase), LocKey, entry.ID);

                this.DataDict[entry.ID] = entry;
            }
            else
            {
                if (entry.ID <= PhanData.NULL_ID) entry.SetID(this.LockNextFreeID());
                else this.ValidateFreeID(entry.ID);

                this.DataDict.Add(entry.ID, entry);
            }

            entry.SetDatabase(this);

            return true;
        }

        public virtual bool Delete(uint id)
        {
            if (!this.Contains(id)) return false;

            this.DataDict.Remove(id);

            if (id < this.FreeID) this.FreeIDSet.Add(id);

            return true;
        }

        public virtual bool Contains(uint id) => this.DataDict.ContainsKey(id);

        public virtual void Clear()
        {
            this.DataDict.Clear();
            this.FreeIDSet.Clear();
            this.FreeID = PhanData.FIRST_ID;
        }

        #endregion

        #region Read

        public virtual bool Read(Stream stream)
        {
            try
            {
                using BinaryReader reader = new(stream, Encoding.UTF8, true);

                string name = reader.ReadString();

                if (name != Name)
                {
                    PhanLogHub.Error(HEADER_ERROR_LOG, typeof(PhanDatabase), Name, name);

                    return false;
                }

                this.Clear();

                int count = reader.ReadInt32();

                for (uint i = 0; i < count; i++)
                {
                    T entry = new();

                    entry.Read(reader);

                    this.Set(entry);
                }

                count = reader.ReadInt32();

                for (uint i = 0; i < count; i++) this.FreeIDSet.Add(reader.ReadUInt32());

                this.FreeID = reader.ReadUInt32();
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, READ_ERROR_LOG, typeof(PhanDatabase), Name);

                return false;
            }

            return true;
        }

        #endregion

        #region Write

        public virtual bool Write(Stream stream)
        {
            try
            {
                using BinaryWriter writer = new(stream, Encoding.UTF8, true);

                writer.Write(this.Name);
                writer.Write(this.DataDict.Count);

                foreach (var item in this.DataDict) item.Value.Write(writer);

                writer.Write(this.FreeIDSet.Count);

                foreach (var item in this.FreeIDSet) writer.Write(item);

                writer.Write(this.FreeID);
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, WRITE_ERROR_LOG, typeof(PhanDatabase), Name);

                return false;
            }

            return true;
        }

        #endregion

        #region Helper

        private uint LockNextFreeID()
        {
            if (this.FreeIDSet.Count == 0)
            {
                while (this.Contains(this.FreeID)) this.FreeID++;

                return this.FreeID++;
            }

            uint id = this.FreeIDSet.Min;

            this.FreeIDSet.Remove(id);

            return id;
        }

        private void ValidateFreeID(uint id) => this.FreeIDSet.Remove(id);

        #endregion
    }
}

