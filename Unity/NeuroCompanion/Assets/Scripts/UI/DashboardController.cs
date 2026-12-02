// DashboardController.cs  v3 — Premium Flat Healthcare UI
// NeuroCompanion Caregiver Dashboard
// Preserves ALL existing: sign-in flow, OASIS-1 prediction API, caregiver strategy,
// sign-out, chart tab switching. Improves presentation only.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NeuroCompanion.Backend;

namespace NeuroCompanion.Backend
{
    public class DashboardController : MonoBehaviour
    {
        public static DashboardController Instance { get; private set; }

        // ── Roots ──────────────────────────────────────────────────────────────
        [Header("Roots")]
        [SerializeField] private GameObject _dashboardRoot;
        [SerializeField] private GameObject _loginCardPanel;
        [SerializeField] private GameObject _loginBackground;
        [SerializeField] private Image      _dashboardBgImage;

        // ── Header ─────────────────────────────────────────────────────────────
        [Header("Header")]
        [SerializeField] private TextMeshProUGUI _patientNameText;
        [SerializeField] private TextMeshProUGUI _patientIdText;
        [SerializeField] private TextMeshProUGUI _roleBadgeText;
        [SerializeField] private Button          _signOutButton;

        // ── OASIS Input ────────────────────────────────────────────────────────
        [Header("OASIS Assessment Input")]
        [SerializeField] private TMP_InputField _mmseInput;
        [SerializeField] private TMP_InputField _ageInput;
        [SerializeField] private TMP_Dropdown   _sexDropdown;
        [SerializeField] private TMP_InputField _educInput;
        [SerializeField] private Button         _evaluateMmseButton;
        [SerializeField] private GameObject     _evaluatingIndicator;

        // ── OASIS Output ───────────────────────────────────────────────────────
        [Header("OASIS Result Output")]
        [SerializeField] private GameObject      _resultsPanel;
        [SerializeField] private TextMeshProUGUI _predictionTitleText;
        [SerializeField] private Image           _predictionBadgeImage;
        [SerializeField] private TextMeshProUGUI _class0ProbText;
        [SerializeField] private Image           _class0ProbBar;
        [SerializeField] private TextMeshProUGUI _class1ProbText;
        [SerializeField] private Image           _class1ProbBar;
        [SerializeField] private TextMeshProUGUI _class2ProbText;
        [SerializeField] private Image           _class2ProbBar;
        [SerializeField] private TextMeshProUGUI _caregiverRecommendationText;
        [SerializeField] private TextMeshProUGUI _disclaimerText;

        // ── Chart ──────────────────────────────────────────────────────────────
        [Header("Chart")]
        [SerializeField] private Button          _weeklyTabButton;
        [SerializeField] private Button          _monthlyTabButton;
        [SerializeField] private Image           _weeklyTabBg;
        [SerializeField] private Image           _monthlyTabBg;
        [SerializeField] private GameObject      _chartBarsContainer;
        [SerializeField] private TextMeshProUGUI _chartTitleText;
        [SerializeField] private TextMeshProUGUI _chartSubtitleText;

        // ── KPI Metrics ────────────────────────────────────────────────────────
        [Header("KPI Metrics (demonstration data)")]
        [SerializeField] private TextMeshProUGUI _retentionMetricText;
        [SerializeField] private TextMeshProUGUI _hesitationMetricText;
        [SerializeField] private TextMeshProUGUI _stabilityMetricText;
        [SerializeField] private TextMeshProUGUI _sessionsMetricText;

        // ── Palette ────────────────────────────────────────────────────────────
        // Forest green #1A3D2B  Mid sage #2E5440  Warm charcoal #2C3028
        private static readonly Color Forest  = new Color(0.102f, 0.239f, 0.169f, 1f); // #1A3D2B
        private static readonly Color Sage    = new Color(0.180f, 0.330f, 0.251f, 1f); // #2E5440
        private static readonly Color Charcoal= new Color(0.172f, 0.188f, 0.157f, 1f); // #2C3028
        private static readonly Color Muted   = new Color(0.420f, 0.447f, 0.408f, 1f); // mid-gray
        private static readonly Color Cdr0Col = new Color(0.102f, 0.400f, 0.220f, 1f); // stable green
        private static readonly Color Cdr1Col = new Color(0.700f, 0.470f, 0.070f, 1f); // amber
        private static readonly Color Cdr2Col = new Color(0.650f, 0.180f, 0.140f, 1f); // terracotta

        // Tab active/inactive surface colors
        private static readonly Color TabActiveBg   = new Color(0.102f, 0.239f, 0.169f, 1f);
        private static readonly Color TabInactiveBg = new Color(0.933f, 0.925f, 0.910f, 1f);

        private bool _isWeeklyView = true;

        // Age, sex and education entered for the patient (built at runtime when the scene has no inputs).
        private bool _sexIsFemale;
        private Button _maleButton, _femaleButton;
        private bool _demographicsBuilt;
        private bool _loadingDemographics;
        private readonly List<GameObject> _spawnedBars = new List<GameObject>();
        private string _patientId = NeuroCompanion.Activities.Flower.ActivityResultsClient.DefaultPatientId;

        // ══════════════════════════════════════════════════════════════════════
        // Unity lifecycle
        // ══════════════════════════════════════════════════════════════════════

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            _evaluateMmseButton?.onClick.AddListener(OnEvaluateMmseClicked);
            _weeklyTabButton?.onClick.AddListener(() => SwitchChartView(true));
            _monthlyTabButton?.onClick.AddListener(() => SwitchChartView(false));
            _signOutButton?.onClick.AddListener(OnSignOutClicked);
        }

        private void Start()
        {
            EnsureDemographicsInputs();
            if (_mmseInput  != null && string.IsNullOrEmpty(_mmseInput.text))  _mmseInput.text  = "24";
            if (_ageInput   != null && string.IsNullOrEmpty(_ageInput.text))   _ageInput.text   = "74";
            if (_educInput  != null && string.IsNullOrEmpty(_educInput.text))  _educInput.text  = "3";
            SwitchChartView(true);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Public API
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>Opens the dashboard for a signed-in caregiver/patient.</summary>
        public void OpenDashboard(UserProfileDto user)
        {
            Instance = this;
            gameObject.SetActive(true);
            _dashboardRoot?.SetActive(true);

            // Hide login panels; show cream dashboard background
            HideLoginPanels();

            string name = !string.IsNullOrEmpty(user?.full_name) ? user.full_name : "Caregiver";
            string role = !string.IsNullOrEmpty(user?.role)
                ? char.ToUpper(user.role[0]) + user.role.Substring(1) + " Mode"
                : "Caregiver Mode";

            if (_patientNameText != null) _patientNameText.text = $"Welcome, <b>{name}</b>";
            if (_patientIdText   != null) _patientIdText.text   = $"Patient: <b>{NeuroCompanion.Activities.Flower.ActivityResultsClient.PatientIdFor(user) ?? "patient_001"}</b>  ·  OASIS-1 Connected";
            if (_roleBadgeText   != null) _roleBadgeText.text   = role;

            // Each account has its own patient data; Patient Mode then uses this account too.
            _patientId = NeuroCompanion.Activities.Flower.ActivityResultsClient.PatientIdFor(user)
                         ?? NeuroCompanion.Activities.Flower.ActivityResultsClient.DefaultPatientId;
            NeuroCompanion.Activities.Flower.ActivityResultsClient.RememberActivePatient(user);

            EnsureDemographicsInputs();
            LoadDemographics();

            SwitchChartView(true);
            OnEvaluateMmseClicked();
        }

        /// <summary>Opens dashboard in Patient (read-only) mode.</summary>
        public void OpenDashboardAsPatient()
        {
            OpenDashboard(new UserProfileDto
            {
                full_name           = "Patient View",
                role                = "patient",
                patient_association = "patient_001",
                patient_id          = "patient_001"
            });
        }

        /// <summary>Signs out and returns to login screen.</summary>
        public void OnSignOutClicked()
        {
            _dashboardRoot?.SetActive(false);

            var card = _loginCardPanel ?? GameObject.Find("Login_Card_Panel");
            card?.SetActive(true);

            var bg = _loginBackground ?? GameObject.Find("Login_Background") as GameObject;
            if (_loginBackground != null) _loginBackground.SetActive(true);
            else { var b = GameObject.Find("Login_Background"); if (b != null) b.SetActive(true); }

            AuthManager.Instance?.ClearSession();
        }

        // ══════════════════════════════════════════════════════════════════════
        // OASIS-1 Evaluation  — preserved exactly
        // ══════════════════════════════════════════════════════════════════════

        public void OnEvaluateMmseClicked()
        {
            float mmse = 24f;
            if (_mmseInput != null && float.TryParse(_mmseInput.text, out float pm))
                mmse = Mathf.Clamp(pm, 0f, 30f);

            float age = 74f;
            if (_ageInput != null && float.TryParse(_ageInput.text, out float pa))
                age = Mathf.Clamp(pa, 30f, 105f);

            float educ = 3f;
            if (_educInput != null && float.TryParse(_educInput.text, out float pe))
                educ = Mathf.Clamp(pe, 1f, 5f);

            string sex = _sexDropdown != null ? (_sexDropdown.value == 1 ? "F" : "M") : (_sexIsFemale ? "F" : "M");

            // Show the values actually used, and remember them for this patient.
            if (_mmseInput != null) _mmseInput.text = mmse.ToString("0");
            if (_ageInput  != null) _ageInput.text  = age.ToString("0");
            if (_educInput != null) _educInput.text = educ.ToString("0");
            SaveDemographics();

            SetEvaluating(true);

            var req = new PredictRequest { Age = age, MF = sex, Educ = educ, MMSE = mmse };

            if (BackendClient.Instance != null)
            {
                BackendClient.Instance.PostPredict(req, (ok, resp) =>
                {
                    SetEvaluating(false);
                    if (ok && resp != null) DisplayOasisResults(resp, mmse);
                    else                   DisplayOfflineFallback(mmse);
                });
            }
            else
            {
                SetEvaluating(false);
                DisplayOfflineFallback(mmse);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // Result display — REDESIGNED presentation, same data
        // ══════════════════════════════════════════════════════════════════════

        private void DisplayOasisResults(PredictResponse resp, float mmse)
        {
            _resultsPanel?.SetActive(true);

            string title; Color accent; string strategy;

            if (resp.predicted_class == 0)
            {
                title    = "CDR 0 — No Dementia Pattern Detected";
                accent   = Cdr0Col;
                strategy = "The assessment indicates stable baseline cognitive functioning. Continue daily interactive reminiscence sessions with Carl. Engage with gentle problem-solving activities. Monitor weekly.";
            }
            else if (resp.predicted_class == 1)
            {
                title    = "CDR 0.5 — Very Mild Memory Variation";
                accent   = Cdr1Col;
                strategy = "Subtle cognitive hesitation noted. Recommend structured daily orientation prompts, a measured Carl speech rate, gentle memory cues, and a calm predictable daily routine.";
            }
            else
            {
                title    = "CDR 1+ — Mild to Moderate Support Indicated";
                accent   = Cdr2Col;
                strategy = "Noticeable memory variance detected. Enable Step-by-Step Guidance in Carl, simplify tasks to single choices, activate visual assistance, and limit cognitive fatigue with shorter sessions.";
            }

            if (_predictionTitleText != null)
            {
                _predictionTitleText.text  = title;
                _predictionTitleText.color = accent;
            }
            if (_predictionBadgeImage != null)
                _predictionBadgeImage.color = new Color(accent.r, accent.g, accent.b, 0.12f);

            // Probabilities — real values from backend
            float p0 = resp.class_probabilities?.class_0 ?? 0f;
            float p1 = resp.class_probabilities?.class_1 ?? 0f;
            float p2 = resp.class_probabilities?.class_2 ?? 0f;

            SetProbRow(_class0ProbText, _class0ProbBar, "No dementia (CDR 0)",       p0, Cdr0Col);
            SetProbRow(_class1ProbText, _class1ProbBar, "Very mild (CDR 0.5)",       p1, Cdr1Col);
            SetProbRow(_class2ProbText, _class2ProbBar, "Mild–moderate (CDR 1+)",   p2, Cdr2Col);

            if (_caregiverRecommendationText != null)
                _caregiverRecommendationText.text = strategy;

            if (_disclaimerText != null)
                _disclaimerText.text = $"Model: {resp.model_version}  ·  MMSE {mmse:F0}/30  ·  For clinical reference only — not a medical diagnosis.";
        }

        private static void SetProbRow(TextMeshProUGUI lbl, Image bar, string category, float prob, Color col)
        {
            if (lbl != null)
            {
                lbl.text  = $"{category}   <b>{prob * 100f:F0}%</b>";
                lbl.color = Charcoal;
            }
            if (bar != null)
            {
                bar.color = col;
                var rt = bar.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(Mathf.Clamp01(prob), 1f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }
        }

        private void DisplayOfflineFallback(float mmse)
        {
            DisplayOasisResults(new PredictResponse
            {
                model_version     = "oasis-practical-v1 (offline)",
                predicted_class   = mmse >= 27 ? 0 : (mmse >= 21 ? 1 : 2),
                class_probabilities = new ClassProbabilities
                {
                    class_0 = mmse >= 27 ? 0.75f : 0.10f,
                    class_1 = (mmse >= 21 && mmse < 27) ? 0.65f : 0.20f,
                    class_2 = mmse < 21 ? 0.70f : 0.10f
                }
            }, mmse);
        }

        private void SetEvaluating(bool on)
        {
            _evaluatingIndicator?.SetActive(on);
            if (_evaluateMmseButton != null) _evaluateMmseButton.interactable = !on;
        }

        // ══════════════════════════════════════════════════════════════════════
        // Chart — the patient's real flower activity results
        // ══════════════════════════════════════════════════════════════════════

        public void SwitchChartView(bool weekly)
        {
            _isWeeklyView = weekly;

            // Tab pill styling — forest green active, warm neutral inactive
            ApplyTabStyle(_weeklyTabBg,  _weeklyTabButton,  weekly);
            ApplyTabStyle(_monthlyTabBg, _monthlyTabButton, !weekly);

            RenderChart(weekly);
        }

        private static void ApplyTabStyle(Image bg, Button btn, bool active)
        {
            if (bg != null)
            {
                bg.color  = active ? TabActiveBg : TabInactiveBg;
                bg.sprite = null;
                bg.type   = Image.Type.Simple;
            }
            var t = btn?.GetComponentInChildren<TextMeshProUGUI>();
            if (t != null) t.color = active ? Color.white : Sage;
        }

        private int _chartRequest;

        private void RenderChart(bool weekly)
        {
            // Titles
            if (_chartTitleText != null)
            {
                _chartTitleText.color = Charcoal;
                _chartTitleText.text  = weekly
                    ? "Weekly Garden Activity Score"
                    : "Monthly Garden Activity Score";
            }
            SetSubtitle("Loading activity results...");

            // Clear previous bars
            ClearBars();
            SetKpiEmpty(_retentionMetricText, "Memory Retention", "No data yet");
            SetKpiEmpty(_hesitationMetricText, "Response Speed", "No data yet");
            SetKpiEmpty(_stabilityMetricText, "Stability", "No data yet");
            SetKpiEmpty(_sessionsMetricText, "Sessions", "0 recorded");
            if (_chartBarsContainer == null) return;

            if (!isActiveAndEnabled)
            {
                SetSubtitle("Activity results appear here once the dashboard is open.");
                return;
            }

            int request = ++_chartRequest;
            StartCoroutine(NeuroCompanion.Activities.Flower.ActivityResultsClient.LoadProgress(_patientId, weekly,
                progress => { if (request == _chartRequest && this != null) ShowProgress(weekly, progress); }));
        }

        // Real results from the patient's flower activities. Each flower scores 100 when named
        // first time, 75 after a clue, 0 when revealed; skipped flowers are not scored.
        private void ShowProgress(bool weekly, NeuroCompanion.Activities.Flower.ActivityResultsClient.Progress progress)
        {
            ClearBars();
            if (progress == null || progress.buckets == null)
            {
                SetSubtitle("Activity results unavailable: Carl's server is not reachable.");
                return;
            }
            if (progress.flowers_answered == 0)
            {
                SetSubtitle(weekly
                    ? "No garden activities recorded in the last 7 days."
                    : "No garden activities recorded in the last 4 weeks.");
                return;
            }

            string scoreLine = $"Flowers and birds named with Carl: {progress.named_correctly} of {progress.flowers_answered}  ·  100 = first try, 75 = after a clue, 0 = revealed";
            SetSubtitle(scoreLine);
            ShowAssistance(weekly, scoreLine);

            int n = progress.buckets.Length;
            var labels = new string[n];
            var values = new float?[n];
            for (int i = 0; i < n; i++)
            {
                labels[i] = progress.buckets[i].label;
                values[i] = progress.buckets[i].HasScore ? progress.buckets[i].Score : (float?)null;
            }
            DrawBars(weekly, labels, values);

            if (_retentionMetricText != null && float.TryParse(progress.overall_score,
                    System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float overall))
            {
                _retentionMetricText.text  = $"{overall:F0}%";
                _retentionMetricText.color = Forest;
            }
            if (_sessionsMetricText != null)
            {
                _sessionsMetricText.text  = $"{progress.flowers_answered} answered";
                _sessionsMetricText.color = Forest;
            }
        }

        // Adds the help Carl gave (decided by the AS01-AS10 assistance runtime) under the scores.
        private void ShowAssistance(bool weekly, string firstLine)
        {
            if (!isActiveAndEnabled) return;
            int request = _chartRequest;
            StartCoroutine(NeuroCompanion.Activities.Flower.AssistanceClient.LoadSummary(_patientId, weekly, summary =>
            {
                if (request != _chartRequest || this == null || summary == null) return;
                string help;
                if (summary.given.Count == 0)
                {
                    help = "Help from Carl: none needed";
                }
                else
                {
                    var parts = new List<string>();
                    foreach (var pair in summary.given)
                        parts.Add($"{NeuroCompanion.Activities.Flower.AssistanceClient.FriendlyName(pair.Key)} ×{pair.Value}");
                    help = "Help from Carl: " + string.Join("  ·  ", parts);
                }
                SetSubtitle(firstLine + System.Environment.NewLine + help);
            }));
        }

        private void SetSubtitle(string text)
        {
            if (_chartSubtitleText == null) return;
            _chartSubtitleText.color = Muted;
            _chartSubtitleText.text  = text;
        }

        private void DrawBars(bool weekly, string[] labels, float?[] scores)
        {
            if (_chartBarsContainer == null) return;

            int   count  = labels.Length;
            var   cRect  = _chartBarsContainer.GetComponent<RectTransform>();
            float cW     = (cRect != null && cRect.rect.width  > 100f) ? cRect.rect.width  : 760f;
            float cH     = (cRect != null && cRect.rect.height > 100f) ? cRect.rect.height : 260f;

            float barW   = weekly ? Mathf.Min(52f, (cW - 60f) / count - 12f)
                                  : Mathf.Min(90f, (cW - 60f) / count - 16f);
            float gap    = (cW - count * barW) / (count + 1);

            for (int i = 0; i < count; i++)
            {
                float xCenter = gap + i * (barW + gap) + barW * 0.5f;
                if (!scores[i].HasValue) { AddEmptyColumn(labels[i], xCenter, barW, cH); continue; }
                float score   = scores[i].Value;
                float barH    = (score / 100f) * (cH - 44f);

                var col = new GameObject($"Bar_{labels[i]}");
                col.transform.SetParent(_chartBarsContainer.transform, false);
                var colRT = col.AddComponent<RectTransform>();
                colRT.anchorMin        = Vector2.zero;
                colRT.anchorMax        = Vector2.zero;
                colRT.pivot            = new Vector2(0.5f, 0f);
                colRT.anchoredPosition = new Vector2(xCenter, 28f);
                colRT.sizeDelta        = new Vector2(barW, cH - 28f);

                // Bar fill — flat rect, forest-green family
                var fill = MakeChild(col, "Fill");
                var fRT  = fill.GetComponent<RectTransform>();
                fRT.anchorMin        = new Vector2(0f, 0f);
                fRT.anchorMax        = new Vector2(1f, 0f);
                fRT.pivot            = new Vector2(0.5f, 0f);
                fRT.anchoredPosition = Vector2.zero;
                fRT.sizeDelta        = new Vector2(0f, barH);
                var fImg  = fill.AddComponent<Image>();
                float shade = Mathf.Clamp01((score - 70f) / 30f);
                fImg.color = new Color(0.102f + shade * 0.07f,
                                       0.329f + shade * 0.09f,
                                       0.220f + shade * 0.04f, 1f);

                // Score label above bar
                var scoreLbl = MakeChild(col, "Score");
                var sRT  = scoreLbl.GetComponent<RectTransform>();
                sRT.anchorMin = new Vector2(0f, 0f); sRT.anchorMax = new Vector2(1f, 0f);
                sRT.pivot = new Vector2(0.5f, 0f);
                sRT.anchoredPosition = new Vector2(0f, barH + 2f);
                sRT.sizeDelta        = new Vector2(0f, 22f);
                var sTxt = AddTMP(scoreLbl, $"{score:F0}%", 13f, Forest, TextAlignmentOptions.Center);
                sTxt.fontStyle = FontStyles.Bold;

                // Day label below bar
                var dayLbl = MakeChild(col, "Day");
                var dRT = dayLbl.GetComponent<RectTransform>();
                dRT.anchorMin = new Vector2(0f, 0f); dRT.anchorMax = new Vector2(1f, 0f);
                dRT.pivot = new Vector2(0.5f, 1f);
                dRT.anchoredPosition = new Vector2(0f, -2f);
                dRT.sizeDelta        = new Vector2(0f, 20f);
                AddTMP(dayLbl, labels[i], 12f, Muted, TextAlignmentOptions.Center);

                _spawnedBars.Add(col);
            }

        }

        // A day or week with no scored flowers: label only, no bar.
        private void AddEmptyColumn(string label, float xCenter, float barW, float cH)
        {
            var col = new GameObject($"Bar_{label}");
            col.transform.SetParent(_chartBarsContainer.transform, false);
            var colRT = col.AddComponent<RectTransform>();
            colRT.anchorMin        = Vector2.zero;
            colRT.anchorMax        = Vector2.zero;
            colRT.pivot            = new Vector2(0.5f, 0f);
            colRT.anchoredPosition = new Vector2(xCenter, 28f);
            colRT.sizeDelta        = new Vector2(barW, cH - 28f);

            var dayLbl = MakeChild(col, "Day");
            var dRT = dayLbl.GetComponent<RectTransform>();
            dRT.anchorMin = new Vector2(0f, 0f); dRT.anchorMax = new Vector2(1f, 0f);
            dRT.pivot = new Vector2(0.5f, 1f);
            dRT.anchoredPosition = new Vector2(0f, -2f);
            dRT.sizeDelta        = new Vector2(0f, 20f);
            AddTMP(dayLbl, label, 12f, Muted, TextAlignmentOptions.Center);

            _spawnedBars.Add(col);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Patient details: age, sex, education (entered by the patient or caregiver)
        // ══════════════════════════════════════════════════════════════════════

        private void EnsureDemographicsInputs()
        {
            if (_demographicsBuilt || _mmseInput == null) return;
            _demographicsBuilt = true;
            if (_ageInput != null && _educInput != null) return;   // the scene already provides them

            Transform card = _mmseInput.transform.parent;
            Transform row = card.Find("PatientInfoRow");
            if (row != null) row.gameObject.SetActive(false);
            Transform sub = card.Find("Sub");
            var subText = sub != null ? sub.GetComponent<TextMeshProUGUI>() : null;
            if (subText != null) subText.text = "Enter the patient's age, sex, education level and MMSE score (0 – 30)";

            const float yMin = 0.825f, yMax = 0.875f;
            MakeRowLabel(card, "Lbl_Age", "Age", 0.06f, 0.12f, yMin, yMax);
            _ageInput = MakeNumberInput(card, "Input_Age", "74", 3, 0.12f, 0.24f, yMin, yMax);

            MakeRowLabel(card, "Lbl_Sex", "Sex", 0.27f, 0.33f, yMin, yMax);
            if (_weeklyTabButton != null)
            {
                _maleButton = MakeChoiceButton(card, "Btn_Male", "Male", 0.33f, 0.45f, yMin, yMax, false);
                _femaleButton = MakeChoiceButton(card, "Btn_Female", "Female", 0.46f, 0.60f, yMin, yMax, true);
            }

            MakeRowLabel(card, "Lbl_Education", "Education (1–5)", 0.63f, 0.83f, yMin, yMax);
            _educInput = MakeNumberInput(card, "Input_Education", "3", 1, 0.83f, 0.94f, yMin, yMax);

            _ageInput.onEndEdit.AddListener(_ => SaveDemographics());
            _educInput.onEndEdit.AddListener(_ => SaveDemographics());
            _mmseInput.onEndEdit.AddListener(_ => SaveDemographics());
            ApplySexStyle();
        }

        private void MakeRowLabel(Transform card, string name, string text, float xMin, float xMax, float yMin, float yMax)
        {
            var go = MakeChild(card.gameObject, name);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, yMin); rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            AddTMP(go, text, 16f, Charcoal, TextAlignmentOptions.MidlineLeft);
        }

        private TMP_InputField MakeNumberInput(Transform card, string name, string value, int maxChars,
            float xMin, float xMax, float yMin, float yMax)
        {
            var field = Instantiate(_mmseInput, card);
            field.name = name;
            var rt = (RectTransform)field.transform;
            rt.anchorMin = new Vector2(xMin, yMin); rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            field.onEndEdit.RemoveAllListeners();
            field.onValueChanged.RemoveAllListeners();
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.characterLimit = maxChars;
            field.text = value;
            if (field.placeholder is TMP_Text placeholder) placeholder.text = value;
            return field;
        }

        private Button MakeChoiceButton(Transform card, string name, string label, float xMin, float xMax,
            float yMin, float yMax, bool female)
        {
            var button = Instantiate(_weeklyTabButton, card);
            button.name = name;
            var rt = (RectTransform)button.transform;
            rt.anchorMin = new Vector2(xMin, yMin); rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                _sexIsFemale = female;
                ApplySexStyle();
                SaveDemographics();
            });
            var t = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t != null) t.text = label;
            return button;
        }

        private void ApplySexStyle()
        {
            if (_maleButton != null) ApplyTabStyle(ChoiceBackground(_maleButton), _maleButton, !_sexIsFemale);
            if (_femaleButton != null) ApplyTabStyle(ChoiceBackground(_femaleButton), _femaleButton, _sexIsFemale);
        }

        private static Image ChoiceBackground(Button button)
        {
            var img = button.GetComponent<Image>();
            return img != null ? img : button.GetComponentInChildren<Image>(true);
        }

        private string PrefKey(string field) => $"nc_patient_{_patientId}_{field}";

        // Remembered on this computer for each patient, so they are not entered every time.
        private void LoadDemographics()
        {
            _loadingDemographics = true;
            if (_ageInput != null && PlayerPrefs.HasKey(PrefKey("age"))) _ageInput.text = PlayerPrefs.GetString(PrefKey("age"));
            if (_educInput != null && PlayerPrefs.HasKey(PrefKey("educ"))) _educInput.text = PlayerPrefs.GetString(PrefKey("educ"));
            if (_mmseInput != null && PlayerPrefs.HasKey(PrefKey("mmse"))) _mmseInput.text = PlayerPrefs.GetString(PrefKey("mmse"));
            _sexIsFemale = PlayerPrefs.GetString(PrefKey("sex"), "M") == "F";
            if (_sexDropdown != null) _sexDropdown.value = _sexIsFemale ? 1 : 0;
            ApplySexStyle();
            _loadingDemographics = false;
        }

        private void SaveDemographics()
        {
            if (_loadingDemographics || string.IsNullOrEmpty(_patientId)) return;
            if (_ageInput != null && !string.IsNullOrWhiteSpace(_ageInput.text)) PlayerPrefs.SetString(PrefKey("age"), _ageInput.text.Trim());
            if (_educInput != null && !string.IsNullOrWhiteSpace(_educInput.text)) PlayerPrefs.SetString(PrefKey("educ"), _educInput.text.Trim());
            if (_mmseInput != null && !string.IsNullOrWhiteSpace(_mmseInput.text)) PlayerPrefs.SetString(PrefKey("mmse"), _mmseInput.text.Trim());
            PlayerPrefs.SetString(PrefKey("sex"), _sexIsFemale ? "F" : "M");
            PlayerPrefs.Save();
        }

        private static void SetKpiEmpty(TextMeshProUGUI t, string label, string val)
        {
            if (t == null) return;
            t.text  = val;
            t.color = Muted;
        }

        // ══════════════════════════════════════════════════════════════════════
        // Helpers
        // ══════════════════════════════════════════════════════════════════════

        private void HideLoginPanels()
        {
            if (_loginBackground != null) _loginBackground.SetActive(false);
            else { var b = GameObject.Find("Login_Background"); if (b != null) b.SetActive(false); }

            if (_loginCardPanel != null) _loginCardPanel.SetActive(false);
            else { var c = GameObject.Find("Login_Card_Panel"); if (c != null) c.SetActive(false); }
        }

        private void ClearBars()
        {
            if (_chartBarsContainer == null) return;
            for (int i = _chartBarsContainer.transform.childCount - 1; i >= 0; i--)
            {
                var c = _chartBarsContainer.transform.GetChild(i).gameObject;
                c.transform.SetParent(null);
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
            _spawnedBars.Clear();
        }

        private static GameObject MakeChild(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static TextMeshProUGUI AddTMP(GameObject go, string text, float size,
            Color col, TextAlignmentOptions align)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text      = text;
            t.fontSize  = size;
            t.color     = col;
            t.alignment = align;
            return t;
        }
    }
}
