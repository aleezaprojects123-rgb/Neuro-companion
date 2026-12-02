// ============================================================
// ExitAppButton.cs — Unity 6.3 LTS
// A small "Exit" button in the top-right corner so NeuroCompanion
// can be closed with the mouse (the desktop app runs full screen).
// It first asks "Close NeuroCompanion?" (Yes / No), so it cannot be
// closed by accident. Closing also stops the app's own backend
// (BackendAutoStarter, Application.quitting).
// Built at runtime; the scene is not changed.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

namespace NeuroCompanion.Desktop
{
    public class ExitAppButton : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<ExitAppButton>() != null) return;
            var go = new GameObject("ExitAppButton");
            DontDestroyOnLoad(go);
            go.AddComponent<ExitAppButton>();
        }

        private static readonly Color Green = new Color(0.10f, 0.29f, 0.22f, 0.92f);
        private static readonly Color Light = new Color(0.97f, 0.97f, 0.95f, 1f);
        private static readonly Color Shade = new Color(0f, 0f, 0f, 0.55f);

        private GameObject _confirm;

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;              // above the app, below the startup screen
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Corner button
            var exit = NewButton("Exit", transform, "Exit", 24, Green, Light, ShowConfirm);
            exit.anchorMin = exit.anchorMax = exit.pivot = new Vector2(1f, 1f);
            exit.sizeDelta = new Vector2(110, 46);
            exit.anchoredPosition = new Vector2(-14, -12);

            // Confirmation
            _confirm = NewRect("Confirm", transform).gameObject;
            Stretch((RectTransform)_confirm.transform);
            _confirm.AddComponent<Image>().color = Shade;   // blocks clicks behind it

            var box = NewRect("Box", _confirm.transform);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(640, 300);
            box.gameObject.AddComponent<Image>().color = Light;

            var question = NewText("Question", box, "Close NeuroCompanion?", 40, FontStyle.Bold, Green);
            question.rectTransform.anchorMin = question.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            question.rectTransform.sizeDelta = new Vector2(600, 90);
            question.rectTransform.anchoredPosition = new Vector2(0, 60);

            var yes = NewButton("Yes", box, "Yes, close", 30, Green, Light, Quit);
            yes.anchorMin = yes.anchorMax = new Vector2(0.5f, 0.5f);
            yes.sizeDelta = new Vector2(240, 80);
            yes.anchoredPosition = new Vector2(-135, -60);

            var no = NewButton("No", box, "No, stay", 30, new Color(0.85f, 0.90f, 0.86f, 1f), Green, HideConfirm);
            no.anchorMin = no.anchorMax = new Vector2(0.5f, 0.5f);
            no.sizeDelta = new Vector2(240, 80);
            no.anchoredPosition = new Vector2(135, -60);

            _confirm.SetActive(false);
        }

        private void ShowConfirm() => _confirm.SetActive(true);

        private void HideConfirm() => _confirm.SetActive(false);

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- small UI helpers ----

        private static Font _font;
        private static Font UiFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        private static RectTransform NewRect(string name, Transform parent)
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

        private static Text NewText(string name, Transform parent, string value, int size, FontStyle style, Color color)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<Text>();
            text.font = UiFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            return text;
        }

        private static RectTransform NewButton(string name, Transform parent, string label, int size,
            Color background, Color textColor, UnityEngine.Events.UnityAction onClick)
        {
            var rt = NewRect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = background;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            var text = NewText("Label", rt, label, size, FontStyle.Bold, textColor);
            Stretch(text.rectTransform);
            return rt;
        }
    }
}
