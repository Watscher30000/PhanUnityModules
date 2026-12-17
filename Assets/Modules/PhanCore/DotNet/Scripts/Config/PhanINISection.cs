using System.Collections.Generic;

namespace Phan.PhanCore.Net
{
    public class PhanINISection
    {
        public PhanINISection(string key)
        {
            this.Key = default;
            this.FileName = default;
            this.LineNumber = default;
            this.OriginFileName = default;
            this.OriginLineNumber = default;

            this.EntryDict = new();

            this.SetKey(key);
        }
        public PhanINISection(string key, string file_name, uint line_number) : this(key)
        {
            this.SetFileName(file_name);
            this.SetLineNumber(line_number);
            this.SetOriginFileName(file_name);
            this.SetOriginLineNumber(line_number);
        }

        public string Key { get; private set; }

        public string FileName { get; private set; }
        public uint LineNumber { get; private set; }
        public string OriginFileName { get; private set; }
        public uint OriginLineNumber { get; private set; }

        public Dictionary<string, PhanINIEntry> EntryDict { get; private set; }
        public bool IsEmpty => (this.EntryDict.Count <= default(int));

        public void SetKey(string key)
        {
            this.Key = key?.ToUpperInvariant() ?? key;
        }

        public void SetFileName(string file_name)
        {
            this.FileName = file_name;
        }

        public void SetLineNumber(uint line_number)
        {
            this.LineNumber = line_number;
        }

        public void SetOriginFileName(string file_name)
        {
            this.OriginFileName = file_name;
        }

        public void SetOriginLineNumber(uint line_number)
        {
            this.OriginLineNumber = line_number;
        }

        public PhanINIEntry? GetEntry(string key)
        {
            if (!this.ContainsEntry(key)) return null;

            return this.EntryDict[key.ToLowerInvariant()];
        }

        public void SetEntry(PhanINIEntry entry)
        {
            if (this.ContainsEntry(entry.Key)) this.EntryDict[entry.Key] = entry;
            else this.EntryDict.Add(entry.Key, entry);
        }

        public void DeleteEntry(string key) => this.EntryDict.Remove(key.ToLowerInvariant());

        public bool ContainsEntry(string key) => this.EntryDict.ContainsKey(key.ToLowerInvariant());
    }
}
