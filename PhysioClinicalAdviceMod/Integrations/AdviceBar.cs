using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PhysioClinicalAdvice
{
    internal enum PanelKind
    {
        Cardiac = 0,
        Neuro = 1,
        Respiration = 2
    }

    /// <summary>
    /// Builds the advice strip under an instrument panel. Panels created by the overhaul mods are
    /// plain UI hierarchies parented under <c>minigameScreen</c>; we append a sibling bar at the
    /// bottom edge of the panel root, which requires touching nothing inside the panel itself.
    /// </summary>
    internal static class AdviceBar
    {
        internal const string BarName = "PhysioAdviceBar";

        private const float BarHeight = 34f;
        private const float BarGap = 4f;
        private const float AccentWidth = 4f;
        private const float FontSize = 11f;

        private static readonly Dictionary<Type, FieldInfo?> RootFieldCache = new Dictionary<Type, FieldInfo?>();
        private static readonly Dictionary<Type, FieldInfo?> BodyFieldCache = new Dictionary<Type, FieldInfo?>();
        private static readonly Dictionary<Type, FieldInfo?> WindowFieldCache = new Dictionary<Type, FieldInfo?>();

        public static void Attach(object? panel, PanelKind kind)
        {
            if (panel == null) return;

            Type type = panel.GetType();
            GameObject? root = GetObjectField(panel, type, "_rootGo", RootFieldCache) as GameObject;
            Body? body = GetObjectField(panel, type, "_body", BodyFieldCache) as Body;

            if (root == null)
            {
                AdvicePlugin.Log.LogWarning($"[{kind}] 未能解析面板根节点 (_rootGo)，跳过建议条注入。");
                return;
            }
            if (root.transform.Find(BarName) != null) return;
            if (body == null && PlayerCamera.main != null) body = PlayerCamera.main.body;

            BuildBar(root, body, kind);
        }

        private static void BuildBar(GameObject root, Body? body, PanelKind kind)
        {
            var barGo = new GameObject(BarName, typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(root.transform, false);

            var rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, BarHeight);
            rt.anchoredPosition = new Vector2(0f, -BarGap);
            rt.localScale = Vector3.one;

            var background = barGo.GetComponent<Image>();
            background.color = new Color(0.045f, 0.075f, 0.095f, 0.97f);
            background.raycastTarget = false;

            // Left-edge severity accent strip
            var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(barGo.transform, false);
            var accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.sizeDelta = new Vector2(AccentWidth, 0f);
            accentRt.anchoredPosition = Vector2.zero;
            var accent = accentGo.GetComponent<Image>();
            accent.color = SeverityPalette.For(PhysioAdviceCore.AdviceSeverity.Normal);
            accent.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(barGo.transform, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(12f, 3f);
            textRt.offsetMax = new Vector2(-8f, -3f);

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            var font = ResolveFont(root);
            if (font != null) tmp.font = font;
            tmp.fontSize = FontSize;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = SeverityPalette.For(PhysioAdviceCore.AdviceSeverity.Normal);
            tmp.text = string.Empty;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;

            var behaviour = barGo.AddComponent<AdviceBarBehaviour>();
            behaviour.Initialize(kind, body, tmp, background, accent);

            AdvicePlugin.Log.LogInfo($"[{kind}] 已在面板底部注入临床建议条。");
        }

        private static TMP_FontAsset? ResolveFont(GameObject root)
        {
            // Reuse whatever CJK-capable font the panel itself renders with.
            var existing = root.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existing != null && existing.font != null) return existing.font;

            if (WoundView.view != null && WoundView.view.bpmText != null)
                return WoundView.view.bpmText.font;

            return TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Attach to RealisticEcgMod.PhysiologyMonitorOverlay — the draggable real-time arterial
        /// pressure / multi-curve monitor window. The strip hangs just under that window and follows
        /// the body the player is currently examining (_targetBody).
        /// </summary>
        public static void AttachMonitor(object? overlay)
        {
            if (overlay == null) return;

            Type type = overlay.GetType();
            if (GetObjectField(overlay, type, "_windowGo", WindowFieldCache) is not GameObject window) return;
            if (window.transform.Find(BarName) != null) return;

            BuildMonitorBar(overlay, window);
        }

        private static void BuildMonitorBar(object overlay, GameObject window)
        {
            var barGo = new GameObject(BarName, typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(window.transform, false);

            var rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-8f, 40f);
            rt.anchoredPosition = new Vector2(0f, -3f);
            rt.localScale = Vector3.one;

            var background = barGo.GetComponent<Image>();
            background.color = new Color(0.045f, 0.075f, 0.095f, 0.97f);
            background.raycastTarget = false;

            var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(barGo.transform, false);
            var accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.sizeDelta = new Vector2(AccentWidth, 0f);
            accentRt.anchoredPosition = Vector2.zero;
            var accent = accentGo.GetComponent<Image>();
            accent.color = SeverityPalette.For(PhysioAdviceCore.AdviceSeverity.Normal);
            accent.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(barGo.transform, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(10f, 3f);
            textRt.offsetMax = new Vector2(-6f, -3f);

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            var font = ResolveFont(window);
            if (font != null) tmp.font = font;
            tmp.fontSize = 10.5f;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.color = SeverityPalette.For(PhysioAdviceCore.AdviceSeverity.Normal);
            tmp.text = string.Empty;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;

            var behaviour = barGo.AddComponent<AdviceBarBehaviour>();
            behaviour.InitializeMonitor(PanelKind.Cardiac, overlay, tmp, background, accent);

            AdvicePlugin.Log.LogInfo("[Monitor] 已在 动脉压实时监护窗 下方注入临床建议条。");
        }

        private static object? GetObjectField(object instance, Type type, string fieldName, Dictionary<Type, FieldInfo?> cache)
        {
            if (!cache.TryGetValue(type, out FieldInfo? info))
            {
                info = Reflect.Field(type, fieldName);
                cache[type] = info;
            }
            try
            {
                return info?.GetValue(instance);
            }
            catch
            {
                return null;
            }
        }
    }
}
