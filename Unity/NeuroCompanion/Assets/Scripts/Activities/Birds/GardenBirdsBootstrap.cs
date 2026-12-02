// GardenBirdsBootstrap.cs
// NeuroCompanion — Garden birds: places the parrot and peacock when the game runs,
// so the saved scene does not need to change. They are added under [GARDEN_GAME],
// so they appear and disappear with the garden.

using NeuroCompanion.Activities.Flower;
using UnityEngine;

namespace NeuroCompanion.Activities.Birds
{
    public static class GardenBirdsBootstrap
    {
        public const string ParrotResource = "Birds/Parrot";
        public const string PeacockResource = "Birds/Peacock";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Place()
        {
            Transform garden = FindGarden();
            if (garden == null)
            {
                Debug.LogWarning("[GardenBirds] [GARDEN_GAME] not found; parrot and peacock not placed.");
                return;
            }

            Spawn(PeacockResource, garden, BirdTour.PeacockPosition, BirdTour.PeacockYaw);
            Spawn(ParrotResource, garden, BirdTour.ParrotPosition, BirdTour.ParrotYaw);
        }

        private static void Spawn(string resource, Transform garden, Vector3 position, float yaw)
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null)
            {
                Debug.LogWarning($"[GardenBirds] Missing prefab Resources/{resource}.");
                return;
            }

            GameObject bird = Object.Instantiate(prefab, garden);
            bird.name = prefab.name;
            bird.transform.position = position;
            bird.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static Transform FindGarden()
        {
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == "[GARDEN_GAME]") return root.transform;
            return null;
        }
    }
}
