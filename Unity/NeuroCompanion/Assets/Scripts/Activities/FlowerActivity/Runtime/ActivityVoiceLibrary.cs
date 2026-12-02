// ActivityVoiceLibrary.cs
// NeuroCompanion — Flower Activity: pre-generated voice clips for the fixed lines

using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    /// <summary>
    /// Finds the clip for a line of dialogue, using Resources/FlowerActivity/voice_lines.json.
    /// </summary>
    public class ActivityVoiceLibrary
    {
        public const string ManifestResource = "FlowerActivity/voice_lines";
        public const string ClipFolder = "FlowerActivity/Voice/";

        [Serializable]
        public class Line
        {
            public string name;
            public string text;
            public string speak; // optional phonetic version used only when generating the clip
            public int rate;     // optional speaking rate used only when generating the clip
        }

        [Serializable]
        public class Manifest
        {
            public Line[] lines;
        }

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        public static Manifest LoadManifest()
        {
            var asset = Resources.Load<TextAsset>(ManifestResource);
            return asset != null ? JsonUtility.FromJson<Manifest>(asset.text) : null;
        }

        public static ActivityVoiceLibrary Load()
        {
            var library = new ActivityVoiceLibrary();
            Manifest manifest = LoadManifest();
            if (manifest?.lines == null) return library;

            foreach (Line line in manifest.lines)
            {
                var clip = Resources.Load<AudioClip>(ClipFolder + line.name);
                if (clip != null) library._clips[line.text] = clip;
            }
            return library;
        }

        public AudioClip Find(string text)
        {
            return text != null && _clips.TryGetValue(text, out AudioClip clip) ? clip : null;
        }

        /// <summary>True when every line the activity can say for this flower has a clip.</summary>
        public bool Covers(FlowerDefinition flower)
        {
            return Covers(new[] { flower });
        }

        /// <summary>True when every line of both tours, and the choice between them, has a clip.</summary>
        public bool Covers(IEnumerable<FlowerDefinition> flowers, IEnumerable<FlowerDefinition> birds)
        {
            foreach (string line in ActivityLines.All(flowers, birds))
            {
                if (Find(line) == null) return false;
            }
            return true;
        }

        /// <summary>True when every line the activity can say on this tour has a clip.</summary>
        public bool Covers(IEnumerable<FlowerDefinition> flowers)
        {
            foreach (string line in ActivityLines.All(flowers))
            {
                if (Find(line) == null) return false;
            }
            return true;
        }
    }
}
