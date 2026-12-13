using PhysioAdviceCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Lives on the injected bar: polls the owning mod's telemetry ~10 Hz and repaints the advice.
    /// Grows to two lines when several findings are present at once (e.g. VF + lidocaine toxicity)
    /// and hides itself entirely in unchipped (no-biochip) games.
    /// </summary>
    internal sealed class AdviceBarBehaviour : MonoBehaviour
    {
        private const float SingleLineHeight = 34f;
        private const float TwoLineHeight = 56f;

        private PanelKind _kind;
        private Body? _body;
        private TextMeshProUGUI? _text;
        private Image? _background;
        private Image? _accent;
        private RectTransform? _rect;
        private float _timer;
        private bool _visible = true;

        public void Initialize(PanelKind kind, Body? body, TextMeshProUGUI text, Image background, Image accent)
        {
            _kind = kind;
            _body = body;
            _text = text;
            _background = background;
            _accent = accent;
            _rect = transform as RectTransform;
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

            if (_body == null)
            {
                _body = PlayerCamera.main != null ? PlayerCamera.main.body : null;
                if (_body == null) return;
            }
            if (_text == null) return;

            if (!AdviceProvider.TryEvaluate(_kind, _body, out Advice advice)) return;

            bool twoLines = advice.HasExtras;
            _text.text = twoLines ? advice.ToTwoLineString() : advice.ToDisplayString();

            Color color = SeverityPalette.For(advice.Severity);
            _text.color = color;
            if (_accent != null) _accent.color = color;

            if (_rect != null)
            {
                float height = twoLines ? TwoLineHeight : SingleLineHeight;
                if (Mathf.Abs(_rect.sizeDelta.y - height) > 0.5f)
                    _rect.sizeDelta = new Vector2(_rect.sizeDelta.x, height);
            }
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
