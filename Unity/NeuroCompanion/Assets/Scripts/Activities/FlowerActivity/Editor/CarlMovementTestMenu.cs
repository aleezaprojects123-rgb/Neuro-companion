// CarlMovementTestMenu.cs
// NeuroCompanion — Flower Activity, Step 2: Play Mode test commands
//
// The mover is added to Carl only while playing, so Unity discards it when Play
// Mode ends. Nothing here marks or saves the scene.

using NeuroCompanion.Carl;
using UnityEditor;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower.EditorTools
{
    public static class CarlMovementTestMenu
    {
        private const string WalkItem = "NeuroCompanion/Flower Activity/Test Walk To Rose";
        private const string ReturnItem = "NeuroCompanion/Flower Activity/Return Carl Home";
        private const string Tag = "[CarlMovementTest] ";

        [MenuItem(WalkItem, false, 100)]
        private static void TestWalkToRose()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning(Tag + "Enter Play Mode first.");
                return;
            }

            var found = Object.FindObjectsByType<CarlGardenWelcomeController>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (found.Length != 1)
            {
                Debug.LogWarning(Tag + $"Expected exactly one Carl welcome controller, found {found.Length}.");
                return;
            }

            CarlGardenWelcomeController welcome = found[0];
            var mover = welcome.GetComponent<CarlActivityMover>();

            if (mover != null && mover.IsWalking)
            {
                Debug.LogWarning(Tag + "A walk is already active.");
                return;
            }

            WalkRoute route = WalkRoute.CreateBlushRose();

            // Check first, so a refused test adds nothing to Carl.
            if (!CarlActivityMover.CanStart(welcome, route, out string reason))
            {
                Debug.LogWarning(Tag + "Walk not started: " + reason);
                return;
            }

            if (mover == null) mover = welcome.gameObject.AddComponent<CarlActivityMover>();
            mover.TryStart(route, out _);
        }

        [MenuItem(WalkItem, true)]
        private static bool CanTestWalkToRose()
        {
            return EditorApplication.isPlaying;
        }

        [MenuItem(ReturnItem, false, 101)]
        private static void ReturnCarlHome()
        {
            CarlActivityMover mover = FindWalkingMover();
            if (mover == null)
            {
                Debug.LogWarning(Tag + "No movement test is active.");
                return;
            }

            mover.RequestReturn();
            Debug.Log(Tag + "Return home requested.");
        }

        [MenuItem(ReturnItem, true)]
        private static bool CanReturnCarlHome()
        {
            return FindWalkingMover() != null;
        }

        private static CarlActivityMover FindWalkingMover()
        {
            if (!EditorApplication.isPlaying) return null;

            foreach (var mover in Object.FindObjectsByType<CarlActivityMover>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mover.IsWalking) return mover;
            }
            return null;
        }
    }
}
