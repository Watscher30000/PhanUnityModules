using System;
using System.Collections.Generic;

namespace Phan.PhanCore.Net
{
    public static class PhanEventHub
    {
        public const string HANDLER_ERROR_LOG = "Handler of Event({0}) threw an exception: Continuing with next Handler";

        private static readonly List<Action> ResetActionList = new();

        #region Channel

        private static class Channel<T> where T : IPhanEvent
        {
            private static Action<T> Handlers;
            private static Delegate[] HandlerArray = Array.Empty<Delegate>();

            static Channel() => ResetActionList.Add(Reset);

            public static void Add(Action<T> handler)
            {
                Handlers -= handler;
                Handlers += handler;

                RefreshHandlerArray();
            }

            public static void Remove(Action<T> handler)
            {
                Handlers -= handler;

                RefreshHandlerArray();
            }

            public static void Invoke(T phan_event)
            {
                foreach (Action<T> handler in HandlerArray)
                {
                    try
                    {
                        handler(phan_event);
                    }
                    catch (Exception exception)
                    {
                        PhanLogHub.Error(exception, HANDLER_ERROR_LOG, typeof(PhanEventHub), typeof(T).Name);
                    }
                }
            }

            public static void Reset()
            {
                Handlers = null;

                RefreshHandlerArray();
            }

            private static void RefreshHandlerArray() => HandlerArray = (Handlers?.GetInvocationList() ?? Array.Empty<Delegate>());
        }

        #endregion

        #region Subscribe

        public static void Subscribe<T>(Action<T> handler) where T : IPhanEvent => Channel<T>.Add(handler);

        public static void Unsubscribe<T>(Action<T> handler) where T : IPhanEvent => Channel<T>.Remove(handler);

        #endregion

        #region Broadcast

        public static void Broadcast<T>(T phan_event) where T : IPhanEvent => Channel<T>.Invoke(phan_event);

        #endregion

        #region Clear

        public static void Clear<T>() where T : IPhanEvent => Channel<T>.Reset();

        public static void Clear()
        {
            foreach (Action reset in ResetActionList) reset();
        }

        #endregion
    }
}
