using System.Text;
using PhysioAdviceCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Always-on top-right status HUD: one line per detected system, showing the *current* situation
    /// (e.g. 心电 心室颤动 / 呼吸 呼吸性酸中毒). Multiple systems are listed simultaneously so they
    /// never overwrite each other. Hidden while any medical panel / minigame is open, and hidden
    /// entirely in unchipped (no-biochip) games.
    /// </summary>
    internal sealed class CornerHud : MonoBehaviour
    {
        private const float RefreshInterval = 0.2f;
        private static CornerHud? _instance;
        private static GameObject? _canvasGo;

        private TextMeshProUGUI? _text;
        private Image? _background;
        private Image? _accent;
        private float _timer;
        private bool _visible = true;

        public static void Ensure()
        {
            if (_instance != null) return;
            Build();
        }

        private static void Build()
        {
            try
            {
                _canvasGo = new GameObject("PhysioAdviceHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                UnityEngine.Object.DontDestroyOnLoad(_canvasGo);

                var canvas = _canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 200;

                var scaler = _canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                var hudGo = new GameObject("PhysioAdviceHud", typeof(RectTransform), typeof(Image));
                hudGo.transform.SetParent(_canvasGo.transform, false);

                var rt = hudGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-16f, -16f);
                rt.sizeDelta = new Vector2(310f, 92f);

                var background = hudGo.GetComponent<Image>();
                background.color = new Color(0.03f, 0.055f, 0.07f, 0.78f);
                background.raycastTarget = false;

                // Thin left accent that takes the colour of the worst active finding.
                var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
                accentGo.transform.SetParent(hudGo.transform, false);
                var accentRt = accentGo.GetComponent<RectTransform>();
                accentRt.anchorMin = new Vector2(0f, 0f);
                accentRt.anchorMax = new Vector2(0f, 1f);
                accentRt.pivot = new Vector2(0f, 0.5f);
                accentRt.sizeDelta = new Vector2(3f, 0f);
                accentRt.anchoredPosition = Vector2.zero;
                var accent = accentGo.GetComponent<Image>();
                accent.color = SeverityPalette.For(AdviceSeverity.Normal);
                accent.raycastTarget = false;

                var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGo.transform.SetParent(hudGo.transform, false);
                var textRt = textGo.GetComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(11f, 6f);
                textRt.offsetMax = new Vector2(-8f, -6f);

                var tmp = textGo.GetComponent<TextMeshProUGUI>();
                var font = ResolveFont();
                if (font != null) tmp.font = font;
                tmp.fontSize = 14f;
                tmp.alignment = TextAlignmentOptions.TopLeft;
                tmp.color = Color.white;
                tmp.text = string.Empty;
                tmp.raycastTarget = false;
                tmp.enableWordWrapping = false;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.lineSpacing = 4f;

                var hud = hudGo.AddComponent<CornerHud>();
                hud._text = tmp;
                hud._background = background;
                hud._accent = accent;
                _instance = hud;
            }
            catch (System.Exception ex)
            {
                AdvicePlugin.Log.LogWarning($"右上角状态 HUD 创建失败：{ex.Message}");
            }
        }

        private static TMP_FontAsset? ResolveFont()
        {
            if (PlayerCamera.main != null && PlayerCamera.main.consciousnessText != null)
                return PlayerCamera.main.consciousnessText.font;
            if (WoundView.view != null && WoundView.view.bpmText != null)
                return WoundView.view.bpmText.font;
            return TMP_Settings.defaultFontAsset;
        }

        private void Update()
        {
            bool allowed = ShouldShow();
            SetVisible(allowed);
            if (!allowed) return;

            _timer += Time.unscaledDeltaTime;
            if (_timer < RefreshInterval) return;
            _timer = 0f;

            Body? body = PlayerCamera.main != null ? PlayerCamera.main.body : null;
            if (body == null) return;

            var builder = new StringBuilder(160);
            AdviceSeverity worst = AdviceSeverity.Normal;

            AppendLine(builder, PanelKind.Cardiac, "心电", body, ref worst);
            AppendLine(builder, PanelKind.Neuro, "神经", body, ref worst);
            AppendLine(builder, PanelKind.Respiration, "呼吸", body, ref worst);

            if (builder.Length == 0) { SetVisible(false); return; }

            if (_text != null) _text.text = builder.ToString();
            if (_accent != null) _accent.color = SeverityPalette.For(worst);
        }

        private static void AppendLine(StringBuilder builder, PanelKind kind, string label, Body body, ref AdviceSeverity worst)
        {
            if (!AdviceProvider.HasSystem(kind)) return;
            if (!AdviceProvider.TryEvaluate(kind, body, out Advice advice)) return;

            string color = SeverityPalette.Hex(advice.Severity);
            string tag = string.IsNullOrEmpty(advice.Tag) ? advice.Impression : advice.Tag;
            builder.Append("<color=#").Append(color).Append(">● ").Append(label).Append("  ").Append(tag);

            if (advice.HasExtras)
            {
                builder.Append(" +").Append(CountExtras(advice.Extras));
            }

            builder.Append("</color>\n");
            if (advice.Severity > worst) worst = advice.Severity;
        }

        private static int CountExtras(string extras)
        {
            if (string.IsNullOrEmpty(extras)) return 0;
            int count = 1;
            foreach (char c in extras)
                if (c == '，') count++;
            return count;
        }

        private void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (_background != null) _background.enabled = visible;
            if (_text != null) _text.enabled = visible;
            // accent is a child Image, keep it in sync with the background
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                if (image != _background) image.enabled = visible;
            }
        }

        /// <summary>Hidden while a medical panel / minigame is open, and in unchipped games.</summary>
        private static bool ShouldShow()
        {
            if (WorldGeneration.unchipped) return false;
            if (PlayerCamera.main == null) return false;

            Body? body = PlayerCamera.main.body;
            if (body == null || !body.alive) return false;

            if (WoundView.view != null && WoundView.view.gameObject.activeInHierarchy) return false;

            var minigames = MinigameBase.main;
            if (minigames != null && minigames.currentMinigame != null) return false;

            return true;
        }
    }
}
