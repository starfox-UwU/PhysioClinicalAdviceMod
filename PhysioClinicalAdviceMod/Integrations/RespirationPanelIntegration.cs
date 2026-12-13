using System;
using HarmonyLib;

namespace PhysioClinicalAdvice
{
    /// <summary>Hooks RealisticRespirationMod.UI.AbgAnalyzerMinigame (arterial blood gas panel).</summary>
    internal static class RespirationPanelIntegration
    {
        private static bool _installed;

        public static bool TryInstall(Harmony harmony)
        {
            if (_installed) return true;

            bool declaredByGuid = AdvicePlugin.IsPluginLoaded(AdvicePlugin.RespirationModGuid);
            Type? panelType = Reflect.TypeByName("RealisticRespirationMod.UI.AbgAnalyzerMinigame");
            if (panelType == null)
            {
                if (declaredByGuid)
                    AdvicePlugin.Log.LogWarning("检测到呼吸大修，但未找到 AbgAnalyzerMinigame（版本可能已变更），跳过。");
                return false;
            }

            try
            {
                var start = Reflect.Method(panelType, "Start", Type.EmptyTypes);
                if (start == null)
                {
                    AdvicePlugin.Log.LogWarning("AbgAnalyzerMinigame.Start 未找到，跳过面板注入。");
                    return false;
                }

                harmony.Patch(start, postfix: new HarmonyMethod(typeof(RespirationPanelIntegration), nameof(StartPostfix)));
                _installed = true;
                AdvicePlugin.Log.LogInfo($"检测到 RealisticRespirationMod（{(declaredByGuid ? "GUID 匹配" : "按类型识别")}）→ 血气分析仪面板已挂钩。");
                return true;
            }
            catch (Exception ex)
            {
                AdvicePlugin.Log.LogWarning($"血气面板挂钩失败：{ex.Message}");
                return false;
            }
        }

        private static void StartPostfix(object __instance) => AdviceBar.Attach(__instance, PanelKind.Respiration);
    }
}
