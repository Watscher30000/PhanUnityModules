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

        public const string FILE_NAME_FORMAT = "yyyy-MM-dd_HH-mm-ss";
        public const string TIME_FORMAT = "yyyy-MM-dd HH:mm:ss.fff";
        public const string FILE_EXTENSION = ".log";

        public const string LEVEL_WARNING_LOG = "Level({0}) is unknown: Keeping Level({1})";

        public static event Action<PhanLogLevel, string> LogEvent;

        private static readonly object LockObject = new();

        private static Queue<KeyValuePair<PhanLogLevel, string>> LogQueue;
        private static StreamWriter Writer;

        static PhanLogHub()
        {
            LogQueue = new();

            LevelNameArray = Enum.GetNames(typeof(PhanLogLevel));
            LevelFilter = PhanLogLevel.INFO;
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

            lock (LockObject)
            {
                if (IsBooted) PublishLine(level, line);
                else LogQueue.Enqueue(new(level, line));
            }
        }

        private static void PublishLine(PhanLogLevel level, string line)
        {
            Writer?.WriteLine(line);
            LogEvent?.Invoke(level, line);
        }

        private static string FormatLine(PhanLogLevel level, Exception exception, string message, Type type, string file_name_path, uint line_number, object[] parameter)
        {
            string text = ((parameter == null || parameter.Length == 0) ? message : string.Format(CultureInfo.InvariantCulture, message, parameter));
            string source = ((type == null) ? string.Empty : (type.Name + ": "));
            string location = ((file_name_path == null) ? string.Empty : $" ({file_name_path}:{line_number})");
            string trace = ((exception == null) ? string.Empty : (Environment.NewLine + exception));

            return $"{DateTime.Now.ToString(TIME_FORMAT, CultureInfo.InvariantCulture)} [{LevelNameArray[(int)level]}] {source}{text}{location}{trace}";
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
            lock (LockObject)
            {
                if (IsBooted) return;

                if (PhanConfigHub.TryGetInt(CONFIG_SECTION, LEVEL_KEY, out int level)) ReadLevel(level);
                if (PhanConfigHub.TryGetDynamicPath(CONFIG_SECTION, FOLDER_KEY, out string folder_path)) OpenWriter(folder_path);

                IsBooted = true;

                FlushQueue();
            }
        }

        public static void ShutDown()
        {
            lock (LockObject)
            {
                if (!IsBooted) return;

                Writer?.Dispose();
                Writer = null;

                IsBooted = false;
            }
        }

        public static void Clear()
        {
            lock (LockObject)
            {
                LogQueue.Clear();

                LevelFilter = PhanLogLevel.INFO;
            }
        }

        private static void ReadLevel(int value)
        {
            if (value < 0 || value >= LevelNameArray.Length) Warning(LEVEL_WARNING_LOG, typeof(PhanLogHub), value, LevelNameArray[(int)LevelFilter]);
            else LevelFilter = (PhanLogLevel)value;
        }

        private static void OpenWriter(string folder_path)
        {
            string file_name = (DateTime.Now.ToString(FILE_NAME_FORMAT, CultureInfo.InvariantCulture) + FILE_EXTENSION);

            Directory.CreateDirectory(folder_path);

            Writer = new StreamWriter(Path.Combine(folder_path, file_name), true) { AutoFlush = true };
        }

        #endregion
    }
}
