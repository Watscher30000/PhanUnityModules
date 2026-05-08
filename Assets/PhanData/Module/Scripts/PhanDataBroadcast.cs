using System;
using System.Collections.Generic;

namespace Phan.PhanData
{
    public sealed partial class PhanDataBroadcast
    {
        static PhanDataBroadcast()
        {
            That = new();
        }

        public static PhanDataBroadcast That { get; private set; }
    }

    public delegate void SaveReport(Type type);
    public delegate void LoadReport(Type type);

    public delegate void SetReport(int eid, byte cid);
    public delegate void UnsetReport(int eid, byte cid);

    public sealed partial class PhanDataBroadcast
    {
        private PhanDataBroadcast()
        {
            this.SetReport = new();
            this.UnsetReport = new();
        }

        private SaveReport SaveReport { get; set; }
        private LoadReport LoadReport { get; set; }
        private Dictionary<Type, SetReport> SetReport { get; set; }
        private Dictionary<Type, UnsetReport> UnsetReport { get; set; }

        public void SubscribeSaveReport(SaveReport del, bool remove = false)
        {
            if (remove) this.SaveReport -= del;
            else this.SaveReport += del;
        }

        public void SubscribeLoadReport(LoadReport del, bool remove = false)
        {
            if (remove) this.LoadReport -= del;
            else this.LoadReport += del;
        }

        public void SubscribeSetReport<T>(SetReport del, bool remove = false)
        {
            Type type = typeof(T);

            if (!this.SetReport.ContainsKey(type) && !remove) this.SetReport.Add(type, del);
            else
            {
                if (remove) this.SetReport[type] -= del;
                else this.SetReport[type] += del;
            }
        }

        public void SubscribeUnsetReport<T>(UnsetReport del, bool remove = false)
        {
            Type type = typeof(T);

            if (!this.UnsetReport.ContainsKey(type) && !remove) this.UnsetReport.Add(type, del);
            else
            {
                if (remove) this.UnsetReport[type] -= del;
                else this.UnsetReport[type] += del;
            }
        }

        public void ThrowSaveReport<T>(T value = default)
        {
            this.SaveReport.Invoke(typeof(T));
        }

        public void ThrowLoadReport<T>(T value = default)
        {
            this.LoadReport.Invoke(typeof(T));
        }

        public void ThrowSetReport<T>(int eid, byte cid) where T : IPhanEntity
        {
            Type type = typeof(T);

            if (!this.SetReport.ContainsKey(type)) return;

            this.SetReport[type].Invoke(eid, cid);
        }

        public void ThrowUnsetReport<T>(int eid, byte cid) where T : IPhanEntity
        {
            Type type = typeof(T);

            if (!this.UnsetReport.ContainsKey(type)) return;

            this.UnsetReport[type].Invoke(eid, cid);
        }
    }
}
