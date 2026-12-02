// FlowerTour.cs
// NeuroCompanion — Flower Activity: the four-flower tour
//
// Stops, paths and camera views were calculated from the garden's geometry so that
// Carl's body (arms included) keeps clear of trees, bushes, beds and the bench, the
// flower is in view, and other flowers stay out of the camera's frame.

using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public class FlowerTourStop
    {
        public FlowerDefinition flower;

        /// <summary>For the first stop, the walk from home; afterwards, from the previous stop.</summary>
        public WalkRoute route;

        public Vector3 cameraPosition;
        public Vector3 cameraTarget;

        /// <summary>Centre of the flower or bird, where the gentle glow appears.</summary>
        public Vector3 subjectPosition;

        /// <summary>How far the glow reaches (bigger subjects need more).</summary>
        public float glowRange = 1.2f;

        /// <summary>False when the camera would pass through plants on its way here, so it cuts instead.</summary>
        public bool glideCamera;
    }

    public static class FlowerTour
    {
        private static readonly Vector3 Home = new Vector3(3.60f, 0.05f, -26.20f);
        private const float HomeYaw = 203.5f;

        /// <summary>Pink rose, lavender, white daisy, then marigold.</summary>
        public static FlowerTourStop[] Create()
        {
            WalkRoute rose = WalkRoute.CreateBlushRose();
            rose.holdAtFlower = true;

            return new[]
            {
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreatePinkRose(),
                    route = rose,
                    cameraPosition = new Vector3(1.9f, 1.4f, -17.2f),
                    cameraTarget = new Vector3(4.15f, 0.6f, -14.65f),
                    subjectPosition = new Vector3(3.50f, 0.20f, -14.00f),
                    glideCamera = true
                },
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreateLavender(),
                    route = Leg(new Vector3[0], 14.37f, -7.80f, 120f, new Vector3[0]),
                    cameraPosition = new Vector3(15.99f, 1.4f, -10.86f),
                    cameraTarget = new Vector3(15.32f, 0.55f, -8.35f),
                    subjectPosition = new Vector3(16.10f, 0.25f, -8.80f),
                    glideCamera = true
                },
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreateDaisy(),
                    route = Leg(
                        Points(14.0f, -6.4f, 14.0f, -5.4f, 15.0f, -4.0f, 16.2f, -3.8f, 17.8f, -4.2f, 24.6f, -9.2f),
                        26.18f, -9.88f, 340f,
                        Points(25.8f, -17.4f, 18.4f, -24.8f, 14.4f, -24.2f, 12.6f, -22.6f, 11.6f, -22.4f)),
                    cameraPosition = new Vector3(26.48f, 1.4f, -6.33f),
                    cameraTarget = new Vector3(25.81f, 0.55f, -8.85f),
                    subjectPosition = new Vector3(25.50f, 0.25f, -8.00f),
                    glideCamera = false
                },
                new FlowerTourStop
                {
                    flower = FlowerDefinition.CreateMarigold(),
                    route = Leg(Points(26.4f, -7.0f), 20.88f, 9.32f, 340f, Points(15.2f, 2.2f)),
                    cameraPosition = new Vector3(21.81f, 1.4f, 12.61f),
                    cameraTarget = new Vector3(20.51f, 0.55f, 10.35f),
                    subjectPosition = new Vector3(20.20f, 0.22f, 11.20f),
                    glideCamera = true
                }
            };
        }

        private static WalkRoute Leg(Vector3[] waypoints, float stopX, float stopZ, float flowerYaw, Vector3[] homeWaypoints)
        {
            return new WalkRoute
            {
                homePosition = Home,
                homeYaw = HomeYaw,
                waypoints = waypoints,
                stopPosition = new Vector3(stopX, Home.y, stopZ),
                flowerYaw = flowerYaw,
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
