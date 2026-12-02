// ============================================================
// CarlPersonalGreeting.cs — Unity 6.3 LTS
// NeuroCompanion — Carl welcomes the signed-in person by name.
//
// When Carl starts walking in for Patient Mode, this asks the backend
// (POST /api/v1/carl/speak, Carl's existing live voice, no Gemini) to say
//   "Hello Aleeza! Welcome to our peaceful garden. Take a deep breath of
//    the fresh air with me."
// and gives that clip to CarlGardenWelcomeController before he arrives.
// The speech bubble shows the same sentence. Lip sync, the walk and the
// voice unlock after the welcome are the controller's own, unchanged.
//
// Nobody signed in, or the voice not ready in time → Carl says his
// original welcome. After the welcome, Carl's Gemini conversation runs
// exactly as before. Built at runtime; the scene is not changed.
// ============================================================

using System;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using NeuroCompanion.Backend;
using UnityEngine;
using UnityEngine.Networking;

namespace NeuroCompanion.Carl
{
    public class CarlPersonalGreeting : MonoBehaviour
    {
        public const string SpeakUrl = "http://127.0.0.1:8000/api/v1/carl/speak";
        public const string OriginalWelcome =
            "Hello there, my friend! Welcome to our peaceful garden. Take a deep breath of the fresh air with me.";

        // Names the Windows voice says better when spelled by sound.
        private static readonly (string written, string spoken)[] Pronunciations =
        {
            ("Hassan", "Huh-sun"),
        };

        [Serializable] private class SpeakRequest { public string text; }
        [Serializable] private class SpeakResponse { public string audio_base64; }

        private CarlGardenWelcomeController _welcome;
        private AudioClip _originalClip;
        private bool _requested;
        private string _personalLine;      // set once the personal clip is in place
        private bool _bubbleShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<CarlPersonalGreeting>() != null) return;
            new GameObject("CarlPersonalGreeting").AddComponent<CarlPersonalGreeting>();
        }

        private void Update()
        {
            if (_welcome == null)
            {
                _welcome = FindFirstObjectByType<CarlGardenWelcomeController>();
                if (_welcome == null) return;
                _originalClip = _welcome.welcomeClip;
            }

            switch (_welcome.currentState)
            {
                case CarlGardenWelcomeController.WalkState.WaitingForPatientMode:
                    ResetForNextVisit();
                    break;

                case CarlGardenWelcomeController.WalkState.WaitingForBreeze:
                case CarlGardenWelcomeController.WalkState.WalkingIn:
                case CarlGardenWelcomeController.WalkState.ArrivingAndTurning:
                case CarlGardenWelcomeController.WalkState.Bowing:
                    if (!_requested)
                    {
                        _requested = true;
                        string name = GreetingName(AuthManager.Instance != null ? AuthManager.Instance.CurrentProfile?.full_name : null);
                        if (!string.IsNullOrEmpty(name)) StartCoroutine(PrepareGreeting(name));
                    }
                    break;
            }
        }

        // The controller writes its own sentence into the bubble when the welcome starts;
        // in the same frame this replaces it with the personal one.
        private void LateUpdate()
        {
            if (_welcome == null || _personalLine == null || _bubbleShown) return;
            if (_welcome.currentState != CarlGardenWelcomeController.WalkState.Welcoming) return;

            _bubbleShown = true;
            var dialogue = _welcome.GetComponent<CarlDialogueController>();
            if (dialogue == null) dialogue = FindFirstObjectByType<CarlDialogueController>();
            if (dialogue != null && dialogue.speechBubbleText != null)
                dialogue.speechBubbleText.text = _personalLine;
        }

        private void ResetForNextVisit()
        {
            if (!_requested) return;
            _requested = false;
            _personalLine = null;
            _bubbleShown = false;
            _welcome.welcomeClip = _originalClip;
        }

        private IEnumerator PrepareGreeting(string name)
        {
            string line = $"Hello {name}! Welcome to our peaceful garden. Take a deep breath of the fresh air with me.";
            string spoken = line;
            foreach (var (written, said) in Pronunciations)
                spoken = Regex.Replace(spoken, $@"\b{written}\b", said, RegexOptions.IgnoreCase);

            string json = JsonUtility.ToJson(new SpeakRequest { text = spoken });
            using (var req = new UnityWebRequest(SpeakUrl, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 15;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[CarlPersonalGreeting] Personal welcome unavailable ({req.error}); using the usual welcome.");
                    yield break;
                }

                AudioClip clip = null;
                try
                {
                    var response = JsonUtility.FromJson<SpeakResponse>(req.downloadHandler.text);
                    if (!string.IsNullOrEmpty(response?.audio_base64))
                        clip = WavToClip(Convert.FromBase64String(response.audio_base64), "carl_personal_welcome");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[CarlPersonalGreeting] Could not read the welcome audio: " + ex.Message);
                }

                // Only if Carl has not started his welcome yet and this visit is still current.
                if (clip == null || !_requested || _welcome == null) yield break;
                var state = _welcome.currentState;
                if (state == CarlGardenWelcomeController.WalkState.Welcoming ||
                    state == CarlGardenWelcomeController.WalkState.IdleWaiting ||
                    state == CarlGardenWelcomeController.WalkState.WaitingForPatientMode)
                {
                    Debug.Log("[CarlPersonalGreeting] Voice ready too late; Carl used the usual welcome.");
                    yield break;
                }

                _welcome.welcomeClip = clip;
                _personalLine = line;
                Debug.Log("[CarlPersonalGreeting] Personal welcome ready.");
            }
        }

        /// <summary>
        /// The account's name in a form Carl can say: "aleeza" → "Aleeza",
        /// "Eleanor Vance, RN" → "Eleanor Vance". Null when there is no usable name.
        /// </summary>
        public static string GreetingName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return null;
            string name = fullName.Split(',')[0];
            name = Regex.Replace(name, @"[^\p{L}\s.'\-]", " ");
            name = Regex.Replace(name, @"\s+", " ").Trim();
            if (name.Length == 0) return null;
            if (name.Length > 40) name = name.Substring(0, 40).Trim();

            var words = name.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Length > 0 && char.IsLower(w[0]))
                    words[i] = char.ToUpperInvariant(w[0]) + w.Substring(1);
            }
            return string.Join(" ", words);
        }

        /// <summary>Reads a 16-bit PCM WAV file into an AudioClip.</summary>
        public static AudioClip WavToClip(byte[] wav, string clipName)
        {
            if (wav == null || wav.Length < 44 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF")
                return null;

            int channels = 1, sampleRate = 22050, bits = 16, pos = 12;
            while (pos + 8 <= wav.Length)
            {
                string id = Encoding.ASCII.GetString(wav, pos, 4);
                int size = BitConverter.ToInt32(wav, pos + 4);
                if (id == "fmt ")
                {
                    channels = BitConverter.ToInt16(wav, pos + 10);
                    sampleRate = BitConverter.ToInt32(wav, pos + 12);
                    bits = BitConverter.ToInt16(wav, pos + 22);
                }
                else if (id == "data")
                {
                    if (bits != 16 || channels < 1) return null;
                    int count = Math.Min(size, wav.Length - pos - 8) / 2;
                    var samples = new float[count];
                    for (int i = 0; i < count; i++)
                        samples[i] = BitConverter.ToInt16(wav, pos + 8 + i * 2) / 32768f;
                    var clip = AudioClip.Create(clipName, count / channels, channels, sampleRate, false);
                    clip.SetData(samples, 0);
                    return clip;
                }
                pos += 8 + size + (size & 1);
            }
            return null;
        }
    }
}
