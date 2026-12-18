using Phan.PhanCore.Net;
using UnityEngine;

namespace Phan.PhanCore.Unity
{
    [DefaultExecutionOrder(-1000)]
    public class PhanLogUnityBridge : MonoBehaviour
    {
        protected virtual void OnEnable() => PhanLogHub.LogEvent += OnLog;

        protected virtual void OnDisable() => PhanLogHub.LogEvent -= OnLog;

        protected virtual void OnLog(PhanLogLevel level, string line)
        {
            switch (level)
            {
                case PhanLogLevel.WARNING: Debug.LogWarning(line); break;
                case PhanLogLevel.ERROR:
                case PhanLogLevel.FATAL: Debug.LogError(line); break;
                default: Debug.Log(line); break;
            }
        }
    }
}
