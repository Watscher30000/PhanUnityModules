namespace Phan.PhanCore.Net
{
    public struct PhanINIEntry
    {
        public PhanINIEntry(string key, string value)
        {
            this.Key = key.ToLowerInvariant();
            this.Value = value;
            this.FileName = default;
            this.LineNumber = default;
        }
        public PhanINIEntry(string key, string value, string file_name, uint line_number) : this(key, value)
        {
            this.FileName = file_name;
            this.LineNumber = line_number;
        }

        public string Key { get; private set; }
        public string Value { get; set; }

        public string FileName { get; set; }
        public uint LineNumber { get; set; }
    }
}
