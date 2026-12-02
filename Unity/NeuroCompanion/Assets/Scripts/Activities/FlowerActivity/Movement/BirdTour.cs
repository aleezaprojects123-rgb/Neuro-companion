// BirdTour.cs
// NeuroCompanion — Garden activity: the three-bird tour (goose, peacock, parrot)
//
// Like the flower tour, stops, paths and camera views were calculated from the garden's
// geometry, with the peacock treated as an obstacle, so Carl keeps clear of plants,
// benches and birds.

using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public static class BirdTour
    {
        private static readonly Vector3 Home = new Vector3(3.60f, 0.05f, -26.20f);
        private const float HomeYaw = 203.5f;

        /// <summary>Where the peacock stands on the lawn, facing the arrival view.</summary>
        public static readonly Vector3 PeacockPosition = new Vector3(13.5f, 0.0f, -17.0f);
        public const float PeacockYaw = 223.5f;

        /// <summary>Where the parrot stands on the bench backrest, facing its camera view.</summary>
        public static readonly Vector3 ParrotPosition = new Vector3(14.15f, 0.95f, -14.40f);
        public const float ParrotYaw = 58f;

        public static FlowerTourStop[] Create()
        {
            return new[]
            {
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreateGoose(),
                    route = Leg(new Vector3[0], 8.20f, -17.47f, 150f, new Vector3[0]),
                    cameraPosition = new Vector3(11.26f, 1.4f, -19.09f),
                    cameraTarget = new Vector3(8.75f, 0.52f, -18.42f),
                    subjectPosition = new Vector3(9.20f, 0.30f, -19.20f),
                    glowRange = 1.6f,
                    glideCamera = true
                },
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreatePeacock(),
                    route = Leg(Points(13.4f, -19.2f, 15.0f, -18.8f), 15.72f, -17.60f, 285f, Points(12.6f, -21.2f)),
                    cameraPosition = new Vector3(11.82f, 1.4f, -18.82f),
                    cameraTarget = new Vector3(14.50f, 0.62f, -17.27f),
                    subjectPosition = new Vector3(13.50f, 0.60f, -17.00f),
                    glowRange = 2.2f,
                    glideCamera = true
                },
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreateParrot(),
                    route = Leg(
                        Points(14.6f, -19.0f, 12.8f, -19.2f, 11.6f, -18.2f, 11.4f, -17.0f, 11.6f, -15.8f, 12.8f, -12.6f),
                        14.75f, -12.18f, 195f,
                        Points(12.8f, -12.6f, 5.0f, -23.0f)),
                    cameraPosition = new Vector3(15.09f, 1.4f, -15.91f),
                    cameraTarget = new Vector3(14.42f, 0.98f, -13.40f),
                    subjectPosition = new Vector3(14.15f, 1.15f, -14.40f),
                    glowRange = 1.2f,
                    glideCamera = true
                }
            };
        }

        private static WalkRoute Leg(Vector3[] waypoints, float stopX, float stopZ, float yaw, Vector3[] homeWaypoints)
        {
            return new WalkRoute
            {
                homePosition = Home,
                homeYaw = HomeYaw,
                waypoints = waypoints,
                stopPosition = new Vector3(stopX, Home.y, stopZ),
                flowerYaw = yaw,
                homeWaypoints = homeWaypoints,
                holdAtFlower = true
            };
        }

        private static Vector3[] Points(params float[] xz)
        {
            var points = new Vector3[xz.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(xz[2 * i], Home.y, xz[2 * i + 1]);
            return points;
        }
    }
}
