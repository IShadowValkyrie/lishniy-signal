using UnityEngine;

namespace Signal.Core
{
    public static class AppBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { StationDirector.ResetSingleton(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartApplication()
        {
            if (Object.FindAnyObjectByType<StationDirector>() != null) return;
            new GameObject("[Application]").AddComponent<StationDirector>();
        }
    }
}
