using System;
using HarmonyLib;

namespace PhysioClinicalAdvice
{
    /// <summary>Hooks NeuroOverhaulMod.DualChannelEegMinigame (dual-channel EEG panel).</summary>
    internal static class NeuroPanelIntegration
    {
        private static bool _installed;

        public static bool TryInstall(Harmony harmony)
        {
            if (_installed) return true;

            bool declaredByGuid = AdvicePlugin.IsPluginLoaded(AdvicePlugin.NeuroModGuid);
            Type? panelType = Reflect.TypeByName("NeuroOverhaulMod.DualChannelEegMinigame");
            if (panelType == null)
            {
                if (declaredByGuid)
                    AdvicePlugin.Log.LogWarning("检测到神经大修，但未找到 DualChannelEegMinigame（版本可能已变更），跳过。");
                return false;
            }

            try
            {
                var start = Reflect.Method(panelType, "Start", Type.EmptyTypes);
                if (start == null)
                {
                    AdvicePlugin.Log.LogWarning("DualChannelEegMinigame.Start 未找到，跳过面板注入。");
                    return false;
                }

                harmony.Patch(start, postfix: new HarmonyMethod(typeof(NeuroPanelIntegration), nameof(StartPostfix)));
                _installed = true;
                AdvicePlugin.Log.LogInfo($"检测到 NeurologyOverhaulMod（{(declaredByGuid ? "GUID 匹配" : "按类型识别")}）→ 双通道脑电图面板已挂钩。");
                return true;
            }
            catch (Exception ex)
            {
                AdvicePlugin.Log.LogWarning($"脑电图面板挂钩失败：{ex.Message}");
                return false;
            }
        }

        private static void StartPostfix(object __instance) => AdviceBar.Attach(__instance, PanelKind.Neuro);
    }
}
