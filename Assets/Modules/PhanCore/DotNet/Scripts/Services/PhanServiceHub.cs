using System;
using System.Collections.Generic;

namespace Phan.PhanCore.Net
{
    public static class PhanServiceHub
    {
        public const string NULL_WARNING_LOG = "Service({0}) is null: Ignoring Registration";
        public const string REPLACE_WARNING_LOG = "Service({0}) is already registered: Replacing it";
        public const string MISSING_ERROR_LOG = "Service({0}) is not registered: Returning null";

        private static readonly List<Action> ResetActionList = new();

        #region Slot

        private static class Slot<T> where T : class, IPhanService
        {
            private static T Service;

            static Slot() => ResetActionList.Add(Reset);

            public static void Set(T service)
            {
                if (service == null)
                {
                    PhanLogHub.Warning(NULL_WARNING_LOG, typeof(PhanServiceHub), typeof(T).Name);

                    return;
                }

                if (Service != null) PhanLogHub.Warning(REPLACE_WARNING_LOG, typeof(PhanServiceHub), typeof(T).Name);

                Service = service;
            }

            public static T Get()
            {
                if (Service == null) PhanLogHub.Error(MISSING_ERROR_LOG, typeof(PhanServiceHub), typeof(T).Name);

                return Service;
            }

            public static bool TryGet(out T service)
            {
                service = Service;

                return (service != null);
            }

            public static void Reset() => Service = null;
        }

        #endregion

        #region Register

        public static void Register<T>(T service) where T : class, IPhanService => Slot<T>.Set(service);

        public static void Unregister<T>() where T : class, IPhanService => Slot<T>.Reset();

        #endregion

        #region Get

        public static T Get<T>() where T : class, IPhanService => Slot<T>.Get();

        public static bool TryGet<T>(out T service) where T : class, IPhanService => Slot<T>.TryGet(out service);

        #endregion

        #region Clear

        public static void Clear<T>() where T : class, IPhanService => Slot<T>.Reset();

        public static void Clear()
        {
            foreach (Action reset in ResetActionList) reset();
        }

        #endregion
    }
}
