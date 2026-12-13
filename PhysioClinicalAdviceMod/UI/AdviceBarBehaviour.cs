using System.Reflection;
using PhysioAdviceCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Lives on the injected bar: polls the owning mod's telemetry ~10 Hz and repaints the advice.
    /// Two display modes:
    ///   • panel mode   — full text; grows to two lines when several findings coexist.
    ///   • monitor mode — compact two-line form for the narrow arterial-pressure monitor window,
    ///                    reading the examined body from PhysiologyMonitorOverlay._targetBody.
    /// Hidden entirely in unchipped (no-biochip) games.
    /// </summary>
    internal sealed class AdviceBarBehaviour : MonoBehaviour
    {
        private const float SingleLineHeight = 34f;
        private const float TwoLineHeight = 56f;
        private const float MonitorHeight = 40f;

        private PanelKind _kind;
        private Body? _body;
        private TextMeshProUGUI? _text;
        private Image? _background;
        private Image? _accent;
        private RectTransform? _rect;
        private float _timer;
        private bool _visible = true;

        private bool _monitorMode;
        private object? _overlay;
        private FieldInfo? _targetBodyField;

        public void Initialize(PanelKind kind, Body? body, TextMeshProUGUI text, Image background, Image accent)
        {
            _kind = kind;
            _body = body;
            _text = text;
            _background = background;
            _accent = accent;
            _rect = transform as RectTransform;
        }

        /// <summary>Attach to RealisticEcgMod.PhysiologyMonitorOverlay (draggable ABP monitor window).</summary>
        public void InitializeMonitor(PanelKind kind, object overlay, TextMeshProUGUI text, Image background, Image accent)
        {
            Initialize(kind, null, text, background, accent);
            _monitorMode = true;
            _overlay = overlay;
            _targetBodyField = Reflect.Field(overlay.GetType(), "_targetBody");
            _body = _targetBodyField?.GetValue(overlay) as Body;
        }

        private void Update()
        {
            // No biochip -> the whole advice UI stays hidden (but this component keeps ticking so
            // it comes back the moment a chip is implanted).
            bool allowed = !WorldGeneration.unchipped;
            SetVisible(allowed);
            if (!allowed) return;

            _timer += Time.unscaledDeltaTime;
            if (_timer < 0.10f) return;
            _timer = 0f;

            if (_monitorMode && _overlay != null && _targetBodyField != null)
            {
                // The monitor window follows whichever body the player is examining.
                if (_targetBodyField.GetValue(_overlay) is Body examined) _body = examined;
            }

            if (_body == null)
            {
                _body = PlayerCamera.main != null ? PlayerCamera.main.body : null;
                if (_body == null) return;
            }
            if (_text == null) return;

            if (!AdviceProvider.TryEvaluate(_kind, _body, out Advice advice)) return;

            float height;
            if (_monitorMode)
            {
                _text.text = advice.ToCompactString();
                height = MonitorHeight;
            }
            else
            {
                bool twoLines = advice.HasExtras;
                _text.text = twoLines ? advice.ToTwoLineString() : advice.ToDisplayString();
                height = twoLines ? TwoLineHeight : SingleLineHeight;
            }

            Color color = SeverityPalette.For(advice.Severity);
            _text.color = color;
            if (_accent != null) _accent.color = color;

            if (_rect != null && Mathf.Abs(_rect.sizeDelta.y - height) > 0.5f)
                _rect.sizeDelta = new Vector2(_rect.sizeDelta.x, height);
        }

        private void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;

            if (_background != null) _background.enabled = visible;
            if (_accent != null) _accent.enabled = visible;
            if (_text != null) _text.enabled = visible;
        }
    }
}
