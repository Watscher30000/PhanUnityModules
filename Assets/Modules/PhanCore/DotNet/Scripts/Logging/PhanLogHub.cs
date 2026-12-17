using System;
using System.Collections.Generic;

namespace Phan.PhanCore.Net
{
    public static class PhanLogHub
    {
        public static event Action<PhanLogLevel, string> LogEvent;

        private static Queue<KeyValuePair<PhanLogLevel, string>> LogQueue;

        static PhanLogHub()
        {
            LogQueue = new();

            LevelNameArray = Enum.GetNames(typeof(PhanLogLevel));
            LevelFilter = PhanLogLevel.INFO;
        }

        public static string[] LevelNameArray { get; private set; }
        public static PhanLogLevel LevelFilter { get; private set; }

        #region Log

        public static void FlushQueue()
        {

        }

        public static void Log(PhanLogLevel level, string message, Type type, params object[] parameter)
        {
            if (!ValidateLevel(level)) return;


        }
        public static void Log(PhanLogLevel level, string message, params object[] parameter) => Log(level, message, null, parameter);

        public static void LogAt(PhanLogLevel level, string message, Type type, string file_name_path, uint line_number, params object[] parameter)
        {
            if (!ValidateLevel(level)) return;


        }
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

        public static void ErrorAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.ERROR, message, type, file_name_path, line_number, parameter);
        public static void ErrorAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.ERROR, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Fatal

        public static void Fatal(string message, Type type, params object[] parameter) => Log(PhanLogLevel.FATAL, message, type, parameter);
        public static void Fatal(string message, params object[] parameter) => Log(PhanLogLevel.FATAL, message, null, parameter);

        public static void FatalAt(string message, Type type, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.FATAL, message, type, file_name_path, line_number, parameter);
        public static void FatalAt(string message, string file_name_path, uint line_number, params object[] parameter)
            => LogAt(PhanLogLevel.FATAL, message, null, file_name_path, line_number, parameter);

        #endregion

        #region Runtime

        public static void BootUp()
        {

        }

        public static void ShutDown()
        {

        }

        #endregion
    }
}
