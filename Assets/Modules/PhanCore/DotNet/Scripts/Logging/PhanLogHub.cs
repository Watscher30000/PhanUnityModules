using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Phan.PhanCore.Net
{
    public static class PhanLogHub
    {
        public const string CONFIG_SECTION = "Logging";
        public const string LEVEL_KEY = "Level";
        public const string FOLDER_KEY = "Folder";
        public const string FILE_COUNT_KEY = "FileCount";
        public const string BATCH_SIZE_KEY = "BatchSize";

        public const string FILE_NAME_FORMAT = "yyyy-MM-dd_HH-mm-ss";
        public const string TIME_FORMAT = "yyyy-MM-dd HH:mm:ss.fff";
        public const string FILE_EXTENSION = ".log";

        public const string LEVEL_WARNING_LOG = "Level({0}) is unknown: Keeping Level({1})";
        public const string FORMAT_ERROR_LOG = "{0} [Format error, parameters: {1}]";
        public const string HANDLER_ERROR_LOG = "LogEvent handler({0}) threw an exception";
        public const string WRITER_ERROR_LOG = "Log folder({0}) could not be opened: Logging without file";
        public const string DELETE_WARNING_LOG = "Old log file({0}) could not be deleted: {1}";

        public const string HOME_PATH_MASK = "~";
        public const string PARAMETER_SEPARATOR = ", ";

        public static event Action<PhanLogLevel, string> LogEvent;

        private static Queue<KeyValuePair<PhanLogLevel, string>> LogQueue;
        private static StreamWriter Writer;
        private static string[] HomePathVariantArray;
        private static int BatchSize;
        private static int BatchCount;

        static PhanLogHub()
        {
            LogQueue = new();

            LevelNameArray = Enum.GetNames(typeof(PhanLogLevel));
            LevelFilter = PhanLogLevel.INFO;

            HomePathVariantArray = ReadHomePathVariantArray();
        }

        public static string[] LevelNameArray { get; private set; }
        public static PhanLogLevel LevelFilter { get; private set; }
        public static bool IsBooted { get; private set; }

        #region Log

        private static void FlushQueue()
        {
            while (LogQueue.Count > 0)
            {
                KeyValuePair<PhanLogLevel, string> entry = LogQueue.Dequeue();

                if (ValidateLevel(entry.Key)) PublishLine(entry.Key, entry.Value);
            }
        }

        private static void SubmitLine(PhanLogLevel level, Exception exception, string message, Type type, string file_name_path, uint line_number, object[] parameter)
        {
            if (IsBooted && !ValidateLevel(level)) return;

            string line = FormatLine(level, exception, message, type, file_name_path, line_number, parameter);

            if (IsBooted) PublishLine(level, line);
            else LogQueue.Enqueue(new(level, line));
        }

        private static void PublishLine(PhanLogLevel level, string line)
        {
            WriteLine(level, line);
            BroadcastLog(level, line);
        }

        private static void WriteLine(PhanLogLevel level, string line)
        {
            if (Writer == null) return;

            Writer.WriteLine(line);
            BatchCount++;

            if (BatchCount >= BatchSize || level >= PhanLogLevel.ERROR) Flush();
        }

        private static void BroadcastLog(PhanLogLevel level, string line)
        {
            Action<PhanLogLevel, string> log_event = LogEvent;

            if (log_event == null) return;

            foreach (Action<PhanLogLevel, string> handler in log_event.GetInvocationList())
            {
                try
                {
                    handler(level, line);
                }
                catch (Exception exception)
                {
                    string handler_name = $"{handler.Method.DeclaringType?.Name}.{handler.Method.Name}";

                    WriteLine(PhanLogLevel.ERROR, FormatLine(PhanLogLevel.ERROR, exception, HANDLER_ERROR_LOG, typeof(PhanLogHub), null, 0, new object[] { handler_name }));
                }
            }
        }

        private static string FormatLine(PhanLogLevel level, Exception exception, string message, Type type, string file_name_path, uint line_number, object[] parameter)
        {
            string text = FormatText(message, parameter);
            string source = ((type == null) ? string.Empty : (type.Name + ": "));
            string location = ((file_name_path == null) ? string.Empty : $" ({file_name_path}:{line_number})");
            string trace = ((exception == null) ? string.Empty : (Environment.NewLine + exception));

            return MaskHomePath($"{DateTime.Now.ToString(TIME_FORMAT, CultureInfo.InvariantCulture)} [{LevelNameArray[(int)level]}] {source}{text}{location}{trace}");
        }

        private static string FormatText(string message, object[] parameter)
        {
            if (message == null) return string.Empty;
            if (parameter == null || parameter.Length == 0) return message;

            try
            {
                return string.Format(CultureInfo.InvariantCulture, message, parameter);
            }
            catch (FormatException)
            {
                string[] value_array = Array.ConvertAll(parameter, value => Convert.ToString(value, CultureInfo.InvariantCulture));

                return string.Format(CultureInfo.InvariantCulture, FORMAT_ERROR_LOG, message, string.Join(PARAMETER_SEPARATOR, value_array));
            }
        }

        internal static string MaskHomePath(string line)
        {
            foreach (string home_path in HomePathVariantArray) line = line.Replace(home_path, HOME_PATH_MASK, StringComparison.OrdinalIgnoreCase);

            return line;
        }

        private static string[] ReadHomePathVariantArray()
        {
            string home_path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrEmpty(home_path)) return Array.Empty<string>();

            string slash_path = home_path.Replace('\\', '/');

            return ((slash_path == home_path) ? new[] { home_path } : new[] { home_path, slash_path });
        }

        public static void Log(PhanLogLevel level, string message, Type type, params object[] parameter)
            => LogAt(level, message, type, null, 0, parameter);
        public static void Log(PhanLogLevel level, string message, params object[] parameter)
            => Log(level, message, null, parameter);

        public static void LogAt(PhanLogLevel level, string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => SubmitLine(level, null, message, type, file_name_path, line_number, parameter);
        public static void LogAt(PhanLogLevel level, string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(level, message, null, file_name_path, line_number, parameter);

        public static bool ValidateLevel(PhanLogLevel level) => (level >= LevelFilter);

        #endregion

        #region Debug

        public static void Debug(string message, Type type, params object[] parameter) => Log(PhanLogLevel.DEBUG, message, type, parameter);
        public static void Debug(string message, params object[] parameter) => Log(PhanLogLevel.DEBUG, message, null, parameter);

        public static void DebugAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.DEBUG, message, type, file_name_path, line_number, parameter);
        public static void DebugAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.DEBUG, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Info

        public static void Info(string message, Type type, params object[] parameter) => Log(PhanLogLevel.INFO, message, type, parameter);
        public static void Info(string message, params object[] parameter) => Log(PhanLogLevel.INFO, message, null, parameter);

        public static void InfoAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.INFO, message, type, file_name_path, line_number, parameter);
        public static void InfoAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.INFO, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Warning

        public static void Warning(string message, Type type, params object[] parameter) => Log(PhanLogLevel.WARNING, message, type, parameter);
        public static void Warning(string message, params object[] parameter) => Log(PhanLogLevel.WARNING, message, null, parameter);

        public static void WarningAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.WARNING, message, type, file_name_path, line_number, parameter);
        public static void WarningAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.WARNING, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Error

        public static void Error(string message, Type type, params object[] parameter) => Log(PhanLogLevel.ERROR, message, type, parameter);
        public static void Error(string message, params object[] parameter) => Log(PhanLogLevel.ERROR, message, null, parameter);

        public static void Error(Exception exception, string message, Type type, params object[] parameter)
            => SubmitLine(PhanLogLevel.ERROR, exception, message, type, null, 0, parameter);
        public static void Error(Exception exception, string message, params object[] parameter)
            => SubmitLine(PhanLogLevel.ERROR, exception, message, null, null, 0, parameter);

        public static void ErrorAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.ERROR, message, type, file_name_path, line_number, parameter);
        public static void ErrorAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.ERROR, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Fatal

        public static void Fatal(string message, Type type, params object[] parameter) => Log(PhanLogLevel.FATAL, message, type, parameter);
        public static void Fatal(string message, params object[] parameter) => Log(PhanLogLevel.FATAL, message, null, parameter);

        public static void Fatal(Exception exception, string message, Type type, params object[] parameter)
            => SubmitLine(PhanLogLevel.FATAL, exception, message, type, null, 0, parameter);
        public static void Fatal(Exception exception, string message, params object[] parameter)
            => SubmitLine(PhanLogLevel.FATAL, exception, message, null, null, 0, parameter);

        public static void FatalAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.FATAL, message, type, file_name_path, line_number, parameter);
        public static void FatalAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.FATAL, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Runtime

        public static void BootUp()
        {
            if (IsBooted) return;

            if (PhanConfigHub.TryGetInt(CONFIG_SECTION, LEVEL_KEY, out int level)) ReadLevel(level);
            if (PhanConfigHub.TryGetDynamicPath(CONFIG_SECTION, FOLDER_KEY, out string folder_path))
            {
                PhanConfigHub.TryGetInt(CONFIG_SECTION, FILE_COUNT_KEY, out int file_count);
                PhanConfigHub.TryGetInt(CONFIG_SECTION, BATCH_SIZE_KEY, out int batch_size);

                BatchSize = batch_size;

                OpenWriter(folder_path, file_count);
            }

            IsBooted = true;

            FlushQueue();
        }

        public static void ShutDown()
        {
            if (!IsBooted) return;

            Writer?.Dispose();
            Writer = null;
            BatchCount = 0;

            IsBooted = false;
        }

        public static void Flush()
        {
            if (Writer == null) return;

            Writer.Flush();
            BatchCount = 0;
        }

        public static void Clear()
        {
            LogQueue.Clear();

            LevelFilter = PhanLogLevel.INFO;
        }

        private static void ReadLevel(int value)
        {
            if (value < 0 || value >= LevelNameArray.Length) Warning(LEVEL_WARNING_LOG, typeof(PhanLogHub), value, LevelNameArray[(int)LevelFilter]);
            else LevelFilter = (PhanLogLevel)value;
        }

        private static void OpenWriter(string folder_path, int file_count)
        {
            string file_name = (DateTime.Now.ToString(FILE_NAME_FORMAT, CultureInfo.InvariantCulture) + FILE_EXTENSION);
            string file_path = Path.Combine(folder_path, file_name);

            try
            {
                Directory.CreateDirectory(folder_path);

                Writer = new StreamWriter(file_path, true);
            }
            catch (Exception exception)
            {
                Error(exception, WRITER_ERROR_LOG, typeof(PhanLogHub), folder_path);

                return;
            }

            if (file_count > 0) DeleteOldFiles(folder_path, file_path, file_count);
        }

        private static void DeleteOldFiles(string folder_path, string file_path, int file_count)
        {
            List<string> file_list = new();

            foreach (string item in Directory.GetFiles(folder_path, "*" + FILE_EXTENSION))
            {
                if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(item), FILE_NAME_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) file_list.Add(item);
            }

            file_list.Remove(file_path);
            file_list.Sort(StringComparer.Ordinal);

            for (int i = 0; i < (file_list.Count - (file_count - 1)); i++)
            {
                try
                {
                    File.Delete(file_list[i]);
                }
                catch (Exception exception)
                {
                    Warning(DELETE_WARNING_LOG, typeof(PhanLogHub), file_list[i], exception.Message);
                }
            }
        }

        #endregion
    }
}
