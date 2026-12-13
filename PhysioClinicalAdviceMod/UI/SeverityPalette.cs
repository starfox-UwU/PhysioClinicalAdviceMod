using PhysioAdviceCore;
using UnityEngine;

namespace PhysioClinicalAdvice
{
    internal static class SeverityPalette
    {
        public static Color For(AdviceSeverity severity) => severity switch
        {
            AdviceSeverity.Critical => new Color(1f, 0.36f, 0.32f, 1f),
            AdviceSeverity.Warning => new Color(1f, 0.62f, 0.26f, 1f),
            AdviceSeverity.Caution => new Color(1f, 0.85f, 0.38f, 1f),
            _ => new Color(0.55f, 1f, 0.72f, 1f)
        };

        /// <summary>TMP rich-text colour without the leading '#'.</summary>
        public static string Hex(AdviceSeverity severity) => severity switch
        {
            AdviceSeverity.Critical => "ff5a52",
            AdviceSeverity.Warning => "ff9e3f",
            AdviceSeverity.Caution => "ffd85f",
            _ => "8cf5b8"
        };
    }
}
