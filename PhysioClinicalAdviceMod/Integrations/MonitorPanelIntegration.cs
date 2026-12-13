using System;
using HarmonyLib;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Hooks RealisticEcgMod.PhysiologyMonitorOverlay — the draggable real-time arterial-pressure /
    /// multi-curve monitor window shown next to the biochip medical panel.
    /// </summary>
    internal static class MonitorPanelIntegration
    {
        private static bool _installed;

        public static bool TryInstall(Harmony harmony)
        {
            if (_installed) return true;
            if (!AdvicePlugin.IsPluginLoaded(AdvicePlugin.CardiacModGuid)) return false;

            Type? overlayType = Reflect.TypeByName("RealisticEcgMod.PhysiologyMonitorOverlay");
            if (overlayType == null) return false; // very old build without the monitor window

            try
            {
                var buildWindow = Reflect.Method(overlayType, "BuildWindowUi", Type.EmptyTypes);
                if (buildWindow != null)
                {
                    harmony.Patch(buildWindow,
                        postfix: new HarmonyMethod(typeof(MonitorPanelIntegration), nameof(AttachPostfix)));
                }
                else
                {
                    // Fallback for builds that build the window inline: attach lazily from Update.
                    var update = Reflect.Method(overlayType, "Update", Type.EmptyTypes);
                    if (update == null)
                    {
                        AdvicePlugin.Log.LogWarning("未找到 PhysiologyMonitorOverlay 的构建入口，跳过监护窗注入。");
                        return false;
                    }
                    harmony.Patch(update,
                        postfix: new HarmonyMethod(typeof(MonitorPanelIntegration), nameof(UpdatePostfix)));
                }

                _installed = true;
                AdvicePlugin.Log.LogInfo("检测到 动脉压实时监护窗（PhysiologyMonitorOverlay）→ 已挂钩。");
                return true;
            }
            catch (Exception ex)
            {
                AdvicePlugin.Log.LogWarning($"监护窗挂钩失败：{ex.Message}");
                return false;
            }
        }

        private static void AttachPostfix(object __instance) => AdviceBar.AttachMonitor(__instance);

        private static void UpdatePostfix(object __instance) => AdviceBar.AttachMonitor(__instance);
    }
}
