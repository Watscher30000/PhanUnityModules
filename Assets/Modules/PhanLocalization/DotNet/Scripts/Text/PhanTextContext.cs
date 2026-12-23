using System;
using System.Collections.Generic;

namespace Phan.PhanLocalization.Net
{
    public abstract class PhanTextContext
    {
        private protected PhanTextContext(string name) => Name = name;

        public string Name { get; }

        internal Dictionary<string, (string Description, Type Type, Func<object, object> Read)> ValueDict { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class PhanTextContext<T> : PhanTextContext
    {
        internal PhanTextContext(string name) : base(name) { }

        public PhanTextContext<T> Add<V>(string name, string description, Func<T, V> read)
        {
            ValueDict[name] = (description, typeof(V), item => read((T)item));

            return this;
        }
    }
}
