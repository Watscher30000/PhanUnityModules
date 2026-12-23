#if UNITY_EDITOR
using Phan.PhanLocalization.Net;
using UnityEngine;

namespace Phan.PhanLocalization.Unity
{
    public static class PhanLocalizationStaticReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PhanLocalizationHub.Clear();
            PhanTextContextHub.Clear();
        }
    }
}
#endif
