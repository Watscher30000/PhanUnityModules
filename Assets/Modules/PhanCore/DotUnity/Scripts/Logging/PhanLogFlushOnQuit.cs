using Phan.PhanCore.Net;
using UnityEngine;

namespace Phan.PhanCore.Unity
{
    public static class PhanLogFlushOnQuit
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Subscribe()
        {
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting() => PhanLogHub.ShutDown();
    }
}
