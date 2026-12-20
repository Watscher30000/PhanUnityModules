#if UNITY_EDITOR
using Phan.PhanCore.Net;
using UnityEngine;

namespace Phan.PhanCore.Unity
{
    public static class PhanCoreStaticReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PhanEventHub.Clear();
            PhanServiceHub.Clear();
            PhanRandomHub.Reset();
            PhanConfigHub.Clear();
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
        }
    }
}
#endif
