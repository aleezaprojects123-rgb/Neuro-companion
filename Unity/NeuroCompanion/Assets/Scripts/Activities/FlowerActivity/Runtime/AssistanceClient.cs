// AssistanceClient.cs
// NeuroCompanion — Garden activity: talks to the AS01–AS10 assistance runtime
//
// Sends what happened at the current flower or bird (counts and requests only; never
// what the patient said) to POST /api/v1/assistance/evaluate, and reads back which
// strategy, if any, Carl is allowed to use.

using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace NeuroCompanion.Activities.Flower
{
    public static class AssistanceClient
    {
        public const string EvaluateUrl = "http://127.0.0.1:8000/api/v1/assistance/evaluate";
        public const string SummaryUrl = "http://127.0.0.1:8000/api/v1/activity/assistance-summary";

        [Serializable]
        private class EvaluatePayload
        {
            public string session_id;
            public string patient_id;
            public string task_name;
            public string task_domain = "cognitive_selection";
            public int step_index;
            public int step_total_steps;
            public float idle_duration_ms;
            public float response_latency_ms;
            public int step_error_count;
            public int cumulative_session_errors;
            public int consecutive_error_count;
            public float session_duration_minutes;
            public bool patient_requested_help;
            public bool patient_requested_repeat;
            public bool patient_requested_break;
            // Always sent: the runtime cannot evaluate spontaneous help without it.
            public float seconds_since_last_prompt;
            public string client_version = "neurocompanion-garden-1";
        }

        [Serializable]
        public class Decision
        {
            public string runtime_status;
            public string decision_status;
            public string selected_strategy_id;
            public string decision_reason;
            public bool requires_carl_action;
        }

        [Serializable]
        private class SummaryRow
        {
            public string strategy;
            public int count;
        }

        public class Summary
        {
            public int decisions;
            public readonly System.Collections.Generic.Dictionary<string, int> given =
                new System.Collections.Generic.Dictionary<string, int>();
        }

        public static IEnumerator Evaluate(AssistanceReport report, string patientId, string sessionId,
            float sessionMinutes, float idleSeconds, float secondsSinceLastPrompt, Action<Decision> done)
        {
            var payload = new EvaluatePayload
            {
                session_id = sessionId,
                patient_id = patientId,
                task_name = report.Tour == TourKind.Birds ? "GardenBirdTour" : "GardenFlowerTour",
                step_index = report.Step,
                step_total_steps = report.TotalSteps,
                idle_duration_ms = idleSeconds * 1000f,
                response_latency_ms = idleSeconds * 1000f,
                step_error_count = report.StepErrors,
                cumulative_session_errors = report.SessionErrors,
                consecutive_error_count = report.ConsecutiveErrors,
                session_duration_minutes = sessionMinutes,
                patient_requested_help = report.Trigger == AssistanceTrigger.HelpRequested,
                patient_requested_repeat = report.Trigger == AssistanceTrigger.RepeatRequested,
                patient_requested_break = report.Trigger == AssistanceTrigger.PauseRequested,
                seconds_since_last_prompt = Mathf.Max(0f, secondsSinceLastPrompt)
            };

            using (var req = new UnityWebRequest(EvaluateUrl, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 8;
                yield return req.SendWebRequest();

                Decision decision = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try { decision = JsonUtility.FromJson<Decision>(req.downloadHandler.text); }
                    catch (Exception ex) { Debug.LogWarning("[Assistance] Could not read decision: " + ex.Message); }
                }
                else
                {
                    Debug.LogWarning($"[Assistance] Evaluation unavailable ({req.error}).");
                }
                done?.Invoke(decision);
            }
        }

        public static IEnumerator LoadSummary(string patientId, bool weekly, Action<Summary> done)
        {
            string url = $"{SummaryUrl}?patient_id={UnityWebRequest.EscapeURL(patientId)}&period={(weekly ? "weekly" : "monthly")}";
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();

                Summary summary = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    // {"patient_id":..,"period":..,"decisions":N,"assistance_given":{"AS01_...":2,...}}
                    string text = req.downloadHandler.text;
                    summary = new Summary();
                    var decisions = System.Text.RegularExpressions.Regex.Match(text, "\"decisions\":(\\d+)");
                    if (decisions.Success) summary.decisions = int.Parse(decisions.Groups[1].Value);
                    var given = System.Text.RegularExpressions.Regex.Match(text, "\"assistance_given\":\\{([^}]*)\\}");
                    if (given.Success)
                    {
                        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                                     given.Groups[1].Value, "\"([A-Z0-9_]+)\":(\\d+)"))
                            summary.given[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
                    }
                }
                done?.Invoke(summary);
            }
        }

        /// <summary>Short caregiver-friendly name for a strategy id.</summary>
        public static string FriendlyName(string strategyId)
        {
            if (string.IsNullOrEmpty(strategyId)) return "";
            if (strategyId.StartsWith("AS01")) return "Repeat";
            if (strategyId.StartsWith("AS02")) return "Simpler wording";
            if (strategyId.StartsWith("AS03")) return "Step by step";
            if (strategyId.StartsWith("AS04")) return "Clue";
            if (strategyId.StartsWith("AS05")) return "Demonstration";
            if (strategyId.StartsWith("AS06")) return "Slower speech";
            if (strategyId.StartsWith("AS07")) return "Extra time";
            if (strategyId.StartsWith("AS08")) return "Rest offered";
            if (strategyId.StartsWith("AS09")) return "Explanation";
            if (strategyId.StartsWith("AS10")) return "Independent";
            return strategyId;
        }
    }
}
