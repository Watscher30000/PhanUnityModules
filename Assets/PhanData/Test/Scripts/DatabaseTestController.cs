using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace Phan.PhanData.Test
{
    public class DatabaseTestController : MonoBehaviour
    {
        public Stopwatch watch_outer;
        public Stopwatch watch_inner;

        public string dirPath;
        public string fileNameJson;
        public string fileNameBinary;
        public string fileExtension;

        public DatabaseTestDatabase databaseSave;
        public DatabaseTestDatabase databaseLoadJson;
        public DatabaseTestDatabase databaseLoadBinary;

        private void Awake()
        {
            this.watch_outer = new();
            this.watch_inner = new();

            this.watch_outer.Start();

            this.dirPath = "D:/[Dev]/PhanUnityModules/Assets/PhanData/Test/Data";
            this.fileNameJson = "TestJson";
            this.fileNameBinary = "TestBinary";
            this.fileExtension = PhanDatabase.DEFAULT_FILE_EXTENTION;

            this.databaseSave = new();
            this.databaseLoadJson = new();
            this.databaseLoadBinary = new();

            for (int i = default; i < 100000; i++) this.CreateTestDatabase(ref this.databaseSave);

            if (this.databaseSave != null && this.databaseSave.Data.Count > 0) UnityEngine.Debug.Log($"DatabaseSave gesetzt ({this.databaseSave.Data.Count}) [{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("DatabaseSave Fehler");
                this.watch_outer.Stop();
                return;
            }

            this.watch_outer.Stop();

            this.TestProcessDefault();
        }

        private void TestProcessDefault()
        {
            this.watch_outer.Restart();
            this.watch_inner.Restart();

            this.watch_inner.Restart();

            this.SaveTestJson(ref this.databaseSave);

            if (File.Exists(this.databaseSave.FilePath)) UnityEngine.Debug.Log($"DatabaseSave als Json gespeichert [{this.watch_inner.ElapsedMilliseconds}|{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("Json Save Fehler");
                this.watch_outer.Stop();
                this.watch_inner.Stop();
                return;
            }

            this.watch_inner.Restart();

            this.SaveTestBinary(ref this.databaseSave);

            if (File.Exists(this.databaseSave.FilePath)) UnityEngine.Debug.Log($"DatabaseSave als Binary gespeichert [{this.watch_inner.ElapsedMilliseconds}|{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("Binary Save Fehler");
                this.watch_outer.Stop();
                this.watch_inner.Stop();
                return;
            }

            this.watch_inner.Restart();

            this.LoadTestJson(ref this.databaseLoadJson);

            if (this.databaseLoadJson.Data.Count > 0) UnityEngine.Debug.Log($"DatabaseLoadJson geladen [{this.watch_inner.ElapsedMilliseconds}|{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("Json Load Fehler");
                this.watch_outer.Stop();
                this.watch_inner.Stop();
                return;
            }

            this.watch_inner.Restart();

            this.LoadTestBinary(ref this.databaseLoadBinary);

            if (this.databaseLoadBinary.Data.Count > 0) UnityEngine.Debug.Log($"DatabaseLoadBinary geladen [{this.watch_inner.ElapsedMilliseconds}|{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("Binary Load Fehler");
                this.watch_outer.Stop();
                this.watch_inner.Stop();
                return;
            }

            this.watch_inner.Restart();

            if (this.CompareDatabases(this.databaseSave, this.databaseLoadJson)) UnityEngine.Debug.Log($"DatabaseLoadJson hat alle Daten von DatabaseSave ({this.databaseLoadJson.Data.Count}) [{this.watch_inner.ElapsedMilliseconds}|{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("DatabaseLoadJson Data Fehler");
                this.watch_outer.Stop();
                this.watch_inner.Stop();
                return;
            }

            this.watch_inner.Restart();

            if (this.CompareDatabases(this.databaseSave, this.databaseLoadBinary)) UnityEngine.Debug.Log($"DatabaseLoadBinary hat alle Daten von DatabaseSave ({this.databaseLoadBinary.Data.Count}) [{this.watch_inner.ElapsedMilliseconds}|{this.watch_outer.ElapsedMilliseconds}]");
            else
            {
                UnityEngine.Debug.Log("DatabaseLoadBinary Data Fehler");
                this.watch_outer.Stop();
                this.watch_inner.Stop();
                return;
            }

            this.watch_outer.Stop();
            this.watch_inner.Stop();

            UnityEngine.Debug.Log($"Test erfolgreich [{this.watch_outer.ElapsedMilliseconds}]");
        }

        private void CreateTestDatabase(ref DatabaseTestDatabase database)
        {
            database.Set(this.CreateTestEntity(   "Erika", 0.25f, new char[] { 'a' }));
            database.Set(this.CreateTestEntity("Edelgard", 1.25f, new char[] { 'a', '2' }));
            database.Set(this.CreateTestEntity("Viktoria", 2.50f, new char[] { 'a', '2', 'c' }));
            database.Set(this.CreateTestEntity( "Cynthia", 3.75f, new char[] {      '2', 'c' }));
            database.Set(this.CreateTestEntity(     "Lyn", 6.25f, new char[] {           'c' }));
        }

        private DatabaseTestEntity CreateTestEntity(string name, float num, char[] array)
        {
            DatabaseTestEntity entity = new();
            entity.Name = name;
            entity.Num = num;
            entity.Array = array;

            return entity;
        }

        private void SaveTestJson(ref DatabaseTestDatabase database)
        {
            database.SetFilePath(this.dirPath, this.fileNameJson, this.fileExtension);

            PhanDatabase.SaveToJson(database, Newtonsoft.Json.Formatting.Indented);
        }

        private void SaveTestBinary(ref DatabaseTestDatabase database)
        {
            database.SetFilePath(this.dirPath, this.fileNameBinary, this.fileExtension);

            PhanDatabase.SaveToBinary(database);
        }

        private void LoadTestJson(ref DatabaseTestDatabase database)
        {
            database.SetFilePath(this.dirPath, this.fileNameJson, this.fileExtension);

            database = PhanDatabase.LoadFromJson<DatabaseTestDatabase>(database.FilePath);
        }

        private void LoadTestBinary(ref DatabaseTestDatabase database)
        {
            database.SetFilePath(this.dirPath, this.fileNameBinary, this.fileExtension);

            database = PhanDatabase.LoadFromBinary<DatabaseTestDatabase>(database.FilePath);
        }

        private bool CompareDatabases(DatabaseTestDatabase save, DatabaseTestDatabase load)
        {
            bool result = true;

            result = (save.Data.Count == load.Data.Count ? result : false);

            foreach (var item in save.Data)
            {
                if (!load.Contains(item.Value.ID) || !result)
                {
                    result = false;
                    break;
                }

                result = this.CompareItems(item.Value, load.Get(item.Value.ID));
            }

            return result;
        }

        private bool CompareItems(DatabaseTestEntity origin, DatabaseTestEntity clone)
        {
            bool result = true;

            result = (origin.Name == clone.Name ? result : false);
            result = (origin.Num == clone.Num ? result : false);

            result = (origin.Array.Length == clone.Array.Length ? result : false);

            for (int i = default; i < origin.Array.Length; i++)
            {
                if (!result) break;

                result = (origin.Array[i] == clone.Array[i] ? result : false);
            }

            return result;
        }
    }
}
