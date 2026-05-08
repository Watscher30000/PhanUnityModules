using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Phan.PhanData
{
    public interface IPhanDatabase
    {
        public string DirPath { get; set; }
        public string FileName { get; set; }
        public string FileExtention { get; set; }
        public string FilePath { get; set; }

        public void SetFilePath(string dir_path, string file_name, string file_extention);
    }

    public interface IPhanBinaryDatabase : IPhanDatabase
    {
        public void ReadBinary(BinaryReader reader);

        public void WriteBinary(BinaryWriter writer);
    }

    public abstract class PhanDatabase : IPhanDatabase
    {
        public const string DEFAULT_FILE_EXTENTION = ".phan";

        public PhanDatabase()
        {
            this.Broadcast = PhanDataBroadcast.That;

            this.EmptyIDList = new();
            this.NextID = IPhanEntity.DEFAUL_ID.PlusOne();

            this.SetFilePath(Directory.GetCurrentDirectory(), this.GetType().Name, DEFAULT_FILE_EXTENTION);
        }

        [JsonIgnore]
        public PhanDataBroadcast Broadcast { get; set; }

        public List<int> EmptyIDList { get; set; }
        public int NextID { get; set; }

        [JsonIgnore]
        public string DirPath { get; set; }
        [JsonIgnore]
        public string FileName { get; set; }
        [JsonIgnore]
        public string FileExtention { get; set; }
        [JsonIgnore]
        public string FilePath { get; set; }

        public void SetFilePath(string dir_path, string file_name, string file_extention)
        {
            this.DirPath = dir_path;
            this.FileName = file_name;
            this.FileExtention = file_extention;
            this.FilePath = Path.Combine(dir_path, file_name + file_extention);
        }
        public void SetFilePath(string file_path)
        {
            this.DirPath = Path.GetDirectoryName(file_path);
            this.FileName = Path.GetFileNameWithoutExtension(file_path);
            this.FileExtention = Path.GetExtension(file_path);
            this.FilePath = file_path;
        }

        public void FetchNextPossibleID(out int id, out bool empty_id)
        {
            empty_id = (this.EmptyIDList.Count > default(int));

            if (empty_id) id = this.EmptyIDList[default];
            else id = this.NextID;
        }

        public static T LoadFromJson<T>(string file_path)
            where T : PhanDatabase, IPhanDatabase, new()
        {
            T database;

            using (StreamReader reader = new StreamReader(file_path))
            {
                database = JsonConvert.DeserializeObject<T>(reader.ReadToEnd());

                reader.Close();
            }

            database.SetFilePath(file_path);

            return database;
        }

        public static void SaveToJson<T>(T database, Formatting formatting = Formatting.None)
            where T : PhanDatabase, IPhanDatabase
        {
            using (StreamWriter writer = new StreamWriter(database.FilePath))
            {
                writer.Write(JsonConvert.SerializeObject(database, formatting));

                writer.Close();
            }
        }

        public static T LoadFromBinary<T>(string file_path)
            where T : PhanDatabase, IPhanBinaryDatabase, new()
        {
            T database = new();
            database.SetFilePath(file_path);

            return LoadFromBinary<T>(database);
        }
        public static T LoadFromBinary<T>(T database)
            where T : PhanDatabase, IPhanBinaryDatabase, new()
        {
            using (BinaryReader reader = new(File.Open(database.FilePath, FileMode.Open)))
            {
                database.ReadBinary(reader);
            }

            return database;
        }

        public static void SaveToBinary<T>(T database)
            where T : PhanDatabase, IPhanBinaryDatabase
        {
            using (BinaryWriter writer = new(File.Open(database.FilePath, FileMode.Create)))
            {
                database.WriteBinary(writer);
            }
        }
    }

    public abstract class PhanDatabase<T> : PhanDatabase, IPhanDatabase
        where T : class, IPhanEntity, new()
    {
        public PhanDatabase() : base()
        {
            this.Data = new();
        }

        public Dictionary<int, T> Data { get; set; }

        public void Set(T value)
        {
            if (value != null)
            {
                if (value.ID <= IPhanEntity.DEFAUL_ID)
                {
                    if (this.EmptyIDList.Count > 0) value.ID = this.EmptyIDList[default];
                    else value.ID = this.NextID;
                }

                if (this.EmptyIDList.Contains(value.ID)) this.EmptyIDList.Remove(value.ID);
                if (this.NextID == value.ID) this.NextID++;

                if (this.Contains(value.ID)) this.Data[value.ID] = value;
                else this.Data.Add(value.ID, value);
            }
        }

        public void Unset(int id)
        {
            if (this.Contains(id))
            {
                this.Data.Remove(id);

                if (!this.EmptyIDList.Contains(id)) this.EmptyIDList.Add(id);
            }
        }

        public T Get(int id) => (this.Contains(id) ? this.Data[id] : null);

        public bool Contains(int id) => this.Data.ContainsKey(id);
    }

    public abstract class PhanBinaryDatabase<T> : PhanDatabase<T>, IPhanBinaryDatabase
        where T : class, IPhanBinaryEntity, new()
    {
        public PhanBinaryDatabase() : base()
        {

        }

        public void ReadBinary(BinaryReader reader)
        {
            int count;
            T data;

            count = reader.ReadInt32();

            this.Data.Clear();

            for (int i = default; i < count; i++)
            {
                data = new();
                data.ReadBinary(reader);

                this.Set(data);
            }

            count = reader.ReadInt32();

            this.EmptyIDList.Clear();

            for (int i = default; i < count; i++) this.EmptyIDList.Add(reader.ReadInt32());

            this.NextID = reader.ReadInt32();
        }

        public void WriteBinary(BinaryWriter writer)
        {
            writer.Write(this.Data.Count);

            foreach (var item in this.Data) item.Value.WriteBinary(writer);

            writer.Write(this.EmptyIDList.Count);

            foreach (var item in this.EmptyIDList) writer.Write(item);

            writer.Write(this.NextID);
        }
    }
}