// ActivityResultsClient.cs
// NeuroCompanion — Flower Activity: sends results to, and reads progress from, the backend
//
// Only the flower, the outcome and counts are sent. Nothing the patient said is included.

using System;
using System.Collections;
using System.Text;
using NeuroCompanion.Backend;
using UnityEngine;
using UnityEngine.Networking;

namespace NeuroCompanion.Activities.Flower
{
    public static class ActivityResultsClient
    {
        public const string BaseUrl = "http://127.0.0.1:8000/api/v1/activity";

        /// <summary>Patient used when nobody has signed in; the same default Patient Mode uses.</summary>
        public const string DefaultPatientId = "patient_001";

        [Serializable]
        private class ResultPayload
        {
            public string patient_id;
            public string flower_id;
            public string outcome;
            public int incorrect_attempts;
            public bool hint_requested;
        }

        [Serializable]
        public class ProgressBucket
        {
            public string label;
            public string score; // read as text: null when nothing was scored that day/week
            public int flowers_answered;

            public bool HasScore => float.TryParse(score, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out _);

            public float Score => HasScore
                ? float.Parse(score, System.Globalization.CultureInfo.InvariantCulture)
                : 0f;
        }

        [Serializable]
        public class Progress
        {
            public string patient_id;
            public string period;
            public ProgressBucket[] buckets;
            public string overall_score;
            public int flowers_answered;
            public int named_correctly;
        }

        // The last account signed in on this computer; Patient Mode keeps using it after sign-out.
        private const string ActivePatientKey = "nc_active_patient_id";

        /// <summary>
        /// The patient whose results an account sees: its patient id or linked patient if it
        /// has one, otherwise one of its own based on the account id. Null without an account.
        /// </summary>
        public static string PatientIdFor(UserProfileDto profile)
        {
            if (profile == null) return null;
            if (!string.IsNullOrWhiteSpace(profile.patient_id)) return profile.patient_id.Trim();
            if (!string.IsNullOrWhiteSpace(profile.patient_association)) return profile.patient_association.Trim();
            if (!string.IsNullOrWhiteSpace(profile.user_id)) return "user-" + profile.user_id.Trim();
            return null;
        }

        /// <summary>Remembers the signed-in account as the patient for Patient Mode.</summary>
        public static void RememberActivePatient(UserProfileDto profile)
        {
            string id = PatientIdFor(profile);
            if (string.IsNullOrEmpty(id)) return;
            PlayerPrefs.SetString(ActivePatientKey, id);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Who the current activity results belong to: the signed-in account, else the last
        /// account signed in on this computer, else the default patient.
        /// </summary>
        public static string CurrentPatientId()
        {
            UserProfileDto profile = AuthManager.Instance != null ? AuthManager.Instance.CurrentProfile : null;
            string id = PatientIdFor(profile);
            if (!string.IsNullOrEmpty(id)) return id;
            string remembered = PlayerPrefs.GetString(ActivePatientKey, string.Empty);
            return string.IsNullOrEmpty(remembered) ? DefaultPatientId : remembered;
        }

        public static void Send(MonoBehaviour runner, string patientId, string flowerId, string outcome,
            int incorrectAttempts, bool hintRequested)
        {
            if (runner == null || !runner.isActiveAndEnabled) return;

            string json = JsonUtility.ToJson(new ResultPayload
            {
                patient_id = patientId,
                flower_id = flowerId,
                outcome = outcome,
                incorrect_attempts = incorrectAttempts,
                hint_requested = hintRequested
            });
            runner.StartCoroutine(Post(BaseUrl + "/flower-results", json));
        }

        public static IEnumerator LoadProgress(string patientId, bool weekly, Action<Progress> done)
        {
            string url = $"{BaseUrl}/flower-progress?patient_id={UnityWebRequest.EscapeURL(patientId)}&period={(weekly ? "weekly" : "monthly")}";
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();

                Progress progress = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    // JsonUtility cannot read null numbers, so scores are read as text.
                    string text = req.downloadHandler.text;
                    text = System.Text.RegularExpressions.Regex.Replace(text,
                        "\"(score|overall_score)\":(null|-?[0-9.eE+-]+)", "\"$1\":\"$2\"");
                    try { progress = JsonUtility.FromJson<Progress>(text); }
                    catch (Exception ex) { Debug.LogWarning("[ActivityResults] Could not read progress: " + ex.Message); }
                }
                else
                {
                    Debug.LogWarning($"[ActivityResults] Progress unavailable ({req.error}).");
                }
                done?.Invoke(progress);
            }
        }

        private static IEnumerator Post(string url, string json)
        {
            using (var req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 8;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                    Debug.LogWarning($"[ActivityResults] Result not saved ({req.error}).");
            }
        }
    }
}
