using PhysioAdviceCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Lives on the injected bar: polls the owning mod's telemetry ~10 Hz and repaints the advice line.
    /// Destroyed together with the panel it was attached to, so no cleanup bookkeeping is required.
    /// </summary>
    internal sealed class AdviceBarBehaviour : MonoBehaviour
    {
        private PanelKind _kind;
        private Body? _body;
        private TextMeshProUGUI? _text;
        private Image? _accent;
        private float _timer;

        public void Initialize(PanelKind kind, Body? body, TextMeshProUGUI text, Image accent)
        {
            _kind = kind;
            _body = body;
            _text = text;
            _accent = accent;
        }

        private void Update()
        {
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

            _text.text = advice.ToDisplayString();
            Color color = SeverityPalette.For(advice.Severity);
            _text.color = color;
            if (_accent != null) _accent.color = color;
        }
    }
}
