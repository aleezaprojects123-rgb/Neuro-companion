// WalkRoute.cs
// NeuroCompanion — Flower Activity, Step 2: activity walking route
//
// Route data only. Nothing here reads or changes the scene.

using System;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    /// <summary>
    /// A walk to a stop beside one flower, through optional checked waypoints.
    /// The first route of a walk starts at Carl's home; later legs of a tour start
    /// at the previous flower's stop.
    /// </summary>
    [Serializable]
    public class WalkRoute
    {
        [Tooltip("Where Carl stands after his welcome. A walk may only start from here.")]
        public Vector3 homePosition;

        [Tooltip("Heading Carl faces at home, in degrees.")]
        public float homeYaw;

        [Tooltip("Points walked through, in order, before the stop. Empty for a straight walk.")]
        public Vector3[] waypoints = new Vector3[0];

        [Tooltip("Where Carl stops beside the flower.")]
        public Vector3 stopPosition;

        [Tooltip("Points walked through, in order, from the stop back to home. Empty for a straight walk.")]
        public Vector3[] homeWaypoints = new Vector3[0];

        [Tooltip("Heading Carl faces at the stop, in degrees.")]
        public float flowerYaw;

        [Tooltip("Walking speed in metres per second.")]
        public float walkSpeed = 1.2f;

        [Tooltip("Turning speed in degrees per second.")]
        public float turnSpeed = 90f;

        [Tooltip("Seconds Carl waits at the flower before walking home.")]
        public float waitSeconds = 4f;

        [Tooltip("Stay at the flower until asked to return, ignoring the waiting time.")]
        public bool holdAtFlower;

        [Header("Gait (matches the existing welcome walk)")]
        public float stepFrequency = 3.2f;
        public float stepHopHeight = 0.035f;
        public float waddleRollAngle = 3.2f;

        /// <summary>The approved right-hand route to the BlushRose on the pathway.</summary>
        public static WalkRoute CreateBlushRose()
        {
            return new WalkRoute
            {
                homePosition = new Vector3(3.60f, 0.05f, -26.20f),
                homeYaw = 203.5f,
                stopPosition = new Vector3(5.13f, 0.05f, -15.63f),
                flowerYaw = 315f
            };
        }

        /// <summary>Walking distance from home to the stop, ignoring height.</summary>
        public float Distance => PathLength(homePosition);

        /// <summary>Walking distance from the stop back to home, ignoring height.</summary>
        public float ReturnDistance
        {
            get
            {
                float length = 0f;
                Vector3 from = stopPosition;
                foreach (Vector3 point in homeWaypoints ?? new Vector3[0])
                {
                    length += HorizontalDistance(from, point);
                    from = point;
                }
                return length + HorizontalDistance(from, homePosition);
            }
        }

        /// <summary>Walking distance from a point through the waypoints to the stop.</summary>
        public float PathLength(Vector3 from)
        {
            float length = 0f;
            foreach (Vector3 point in waypoints ?? new Vector3[0])
            {
                length += HorizontalDistance(from, point);
                from = point;
            }
            return length + HorizontalDistance(from, stopPosition);
        }

        /// <summary>Approximate length of the whole out-and-back walk.</summary>
        public float EstimatedSeconds => EstimateSeconds(homePosition);

        /// <summary>Approximate time to walk from a point to the stop, wait, and walk home.</summary>
        public float EstimateSeconds(Vector3 from)
        {
            int turns = 3 + 2 * ((waypoints?.Length ?? 0) + (homeWaypoints?.Length ?? 0));
            return (PathLength(from) + ReturnDistance) / walkSpeed + waitSeconds + turns * 180f / turnSpeed;
        }

        public bool IsValid(out string reason)
        {
            if (!IsFinite(homePosition) || !IsFinite(stopPosition) || !IsFinite(homeYaw) || !IsFinite(flowerYaw) ||
                !AllFinite(waypoints) || !AllFinite(homeWaypoints))
                reason = "Route positions and headings must be finite numbers.";
            else if (!IsFinite(walkSpeed) || walkSpeed <= 0f)
                reason = "Walking speed must be greater than zero.";
            else if (!IsFinite(turnSpeed) || turnSpeed <= 0f)
                reason = "Turning speed must be greater than zero.";
            else if (!IsFinite(waitSeconds) || waitSeconds < 0f)
                reason = "Waiting time cannot be negative.";
            else if (!IsFinite(stepFrequency) || !IsFinite(stepHopHeight) || !IsFinite(waddleRollAngle))
                reason = "Gait values must be finite numbers.";
            else
                reason = string.Empty;

            return reason.Length == 0;
        }

        public static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x;
            float z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>Heading in degrees (0 to 360) for walking from one point to another.</summary>
        public static float YawTowards(Vector3 from, Vector3 to)
        {
            return Mathf.Repeat(Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg, 360f);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool AllFinite(Vector3[] points)
        {
            if (points == null) return true;
            foreach (Vector3 point in points)
            {
                if (!IsFinite(point)) return false;
            }
            return true;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }
    }
}
