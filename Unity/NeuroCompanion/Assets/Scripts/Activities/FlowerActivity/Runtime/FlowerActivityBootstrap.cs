// FlowerActivityBootstrap.cs
// NeuroCompanion — Flower Activity: creates the controller when the game runs,
// so the saved scene does not need to change

using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public static class FlowerActivityBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var host = new GameObject("FlowerActivity (runtime)");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<FlowerActivityController>();
        }
    }
}
