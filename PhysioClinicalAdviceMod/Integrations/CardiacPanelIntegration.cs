using System;
using HarmonyLib;

namespace PhysioClinicalAdvice
{
    /// <summary>Hooks RealisticEcgMod.MultiLeadEcgMinigame (6-lead ECG panel).</summary>
    internal static class CardiacPanelIntegration
    {
        private static bool _installed;

        public static bool TryInstall(Harmony harmony)
        {
            if (_installed) return true;

            bool declaredByGuid = AdvicePlugin.IsPluginLoaded(AdvicePlugin.CardiacModGuid);
            Type? panelType = Reflect.TypeByName("RealisticEcgMod.MultiLeadEcgMinigame");
            if (panelType == null)
            {
                if (declaredByGuid)
                    AdvicePlugin.Log.LogWarning("检测到心电大修，但未找到 MultiLeadEcgMinigame（版本可能已变更），跳过。");
                return false;
            }

            try
            {
                var start = Reflect.Method(panelType, "Start", Type.EmptyTypes);
                if (start == null)
                {
                    AdvicePlugin.Log.LogWarning("MultiLeadEcgMinigame.Start 未找到，跳过面板注入。");
                    return false;
                }

                harmony.Patch(start, postfix: new HarmonyMethod(typeof(CardiacPanelIntegration), nameof(StartPostfix)));
                _installed = true;
                AdvicePlugin.Log.LogInfo($"检测到 RealisticCardiacEcgMod（{(declaredByGuid ? "GUID 匹配" : "按类型识别")}）→ 六导联心电图面板已挂钩。");
                return true;
            }
            catch (Exception ex)
            {
                AdvicePlugin.Log.LogWarning($"心电面板挂钩失败：{ex.Message}");
                return false;
            }
        }

        private static void StartPostfix(object __instance) => AdviceBar.Attach(__instance, PanelKind.Cardiac);
    }
}
