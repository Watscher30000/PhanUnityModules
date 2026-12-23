using System;
using System.Collections.Generic;
using System.Text;

namespace Phan.PhanLocalization.Net
{
    public static class PhanTextContextHub
    {
        public const char PATH_SEPARATOR = '.';

        private static readonly Dictionary<Type, PhanTextContext> ContextDict = new();

        public static PhanTextContext<T> Register<T>(string name)
        {
            if (!ContextDict.TryGetValue(typeof(T), out PhanTextContext context)) ContextDict[typeof(T)] = context = new PhanTextContext<T>(name);

            return (PhanTextContext<T>)context;
        }

        public static void Clear() => ContextDict.Clear();

        public static bool TryGetValue(object source, string path, out object value)
        {
            value = source;

            foreach (string name in path.Split(PATH_SEPARATOR))
            {
                if (!TryReadValue(value, name, out value)) return false;
            }

            return true;
        }

        private static bool TryReadValue(object source, string name, out object value)
        {
            value = null;

            for (Type type = source?.GetType(); type != null; type = type.BaseType)
            {
                if (!ContextDict.TryGetValue(type, out PhanTextContext context) || !context.ValueDict.TryGetValue(name, out var item)) continue;

                value = item.Read(source);

                return true;
            }

            return false;
        }

        public static void Write(StringBuilder builder)
        {
            foreach (var (type, context) in ContextDict)
            {
                string base_name = FindName(type.BaseType);

                builder.Append(context.Name).AppendLine(base_name == null ? string.Empty : $" : {base_name}");

                foreach (var (name, item) in context.ValueDict) builder.AppendLine($"  {name} ({FindName(item.Type) ?? item.Type.Name}): {item.Description}");

                builder.AppendLine();
            }
        }

        private static string FindName(Type type)
        {
            for (; type != null; type = type.BaseType)
            {
                if (ContextDict.TryGetValue(type, out PhanTextContext context)) return context.Name;
            }

            return null;
        }
    }
}
