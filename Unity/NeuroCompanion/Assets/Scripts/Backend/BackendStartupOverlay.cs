// ============================================================
// BackendStartupOverlay.cs — Unity 6.3 LTS
// Windows desktop build only. While the packaged backend starts
// (see BackendAutoStarter), a calm full-screen panel covers the
// login screen so nothing can be used before the services are
// ready. If startup fails it shows a plain message with
// "Try again" and "Close" buttons. Built at runtime; the scene is
// not changed. Does nothing in the Editor.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

namespace NeuroCompanion.Backend
{
    public class BackendStartupOverlay : MonoBehaviour
    {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (BackendAutoStarter.State == BackendAutoStarter.StartupState.Ready) return;
            var go = new GameObject("BackendStartupOverlay");
            DontDestroyOnLoad(go);
            go.AddComponent<BackendStartupOverlay>();
        }
#endif

        private static readonly Color Background = new Color(0.10f, 0.16f, 0.13f, 1f);
        private static readonly Color Soft = new Color(0.93f, 0.96f, 0.92f, 1f);
        private static readonly Color Button = new Color(0.33f, 0.55f, 0.40f, 1f);

        private Text _title;
        private Text _message;
        private GameObject _buttons;
        private float _shownAt;

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;                       // above every other UI
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            var panel = NewChild("Panel", transform);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = Background; // also blocks clicks underneath

            _title = NewText("Title", panel, "NeuroCompanion", 72, FontStyle.Bold);
            Place(_title.rectTransform, 0, 90, 1400, 110);

            _message = NewText("Message", panel, "Getting the garden ready…", 40, FontStyle.Normal);
            Place(_message.rectTransform, 0, -30, 1300, 200);

            _buttons = NewChild("Buttons", panel).gameObject;
            NewButton("Try again", _buttons.transform, -190, () =>
            {
                _buttons.SetActive(false);
                BackendAutoStarter.StartPackagedBackend();
            });
            NewButton("Close", _buttons.transform, 190, Application.Quit);
            _buttons.SetActive(false);
            _shownAt = Time.realtimeSinceStartup;
        }

        private void Update()
        {
            switch (BackendAutoStarter.State)
            {
                case BackendAutoStarter.StartupState.Ready:
                    Destroy(gameObject);
                    return;

                case BackendAutoStarter.StartupState.Failed:
                    _title.text = "Something went wrong";
                    _message.text = BackendAutoStarter.FailureMessage;
                    _buttons.SetActive(true);
                    return;

                default:
                    _title.text = "NeuroCompanion";
                    int dots = (int)((Time.realtimeSinceStartup - _shownAt) * 2f) % 4;
                    _message.text = "Getting the garden ready" + new string('.', dots) +
                                    (Time.realtimeSinceStartup - _shownAt > 20f ? "\nThis can take a minute." : "");
                    return;
            }
        }

        // ---- small UI helpers ----

        private static Font _font;
        private static Font UiFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        private static RectTransform NewChild(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
        }

        private static Text NewText(string name, Transform parent, string value, int size, FontStyle style)
        {
            var text = NewChild(name, parent).gameObject.AddComponent<Text>();
            text.font = UiFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = Soft;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = value;
            return text;
        }

        private static void NewButton(string label, Transform parent, float x, UnityEngine.Events.UnityAction onClick)
        {
            var rt = NewChild(label, parent);
            Place(rt, x, -230, 320, 90);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = Button;
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            var text = NewText("Label", rt, label, 36, FontStyle.Bold);
            Stretch(text.rectTransform);
        }
    }
}
