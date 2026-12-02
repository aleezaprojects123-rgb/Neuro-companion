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
        private const string HeardItem = "NeuroCompanion/Flower Activity/Show Words Carl Heard (testing)";

        // Editor-only testing aid: writes what the patient said during an activity to the
        // Console (and so to Unity's Editor.log file). Off by default; switch it off after testing.
        [MenuItem(HeardItem, false, 120)]
        private static void ToggleShowHeardWords()
        {
            bool on = !EditorPrefs.GetBool(FlowerActivityController.ShowHeardWordsPref, false);
            EditorPrefs.SetBool(FlowerActivityController.ShowHeardWordsPref, on);
            Debug.Log(Tag + (on ? "Showing the words Carl hears during activities." : "No longer showing heard words."));
        }

        [MenuItem(HeardItem, true)]
        private static bool ToggleShowHeardWordsCheck()
        {
            Menu.SetChecked(HeardItem, EditorPrefs.GetBool(FlowerActivityController.ShowHeardWordsPref, false));
            return true;
        }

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
