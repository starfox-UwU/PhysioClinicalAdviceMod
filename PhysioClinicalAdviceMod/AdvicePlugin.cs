using System;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Stand-alone add-on that detects any of the three physiology overhaul mods
    /// (RealisticCardiacEcgMod / NeurologyOverhaulMod / RealisticRespirationMod) and injects a
    /// one-line "situation + suggested drugs" bar under the matching instrument panel.
    ///
    /// The three mods are NOT referenced at compile time and are NOT modified: panel types and
    /// telemetry structs are resolved through reflection, so the add-on loads fine with 0-3 of them
    /// installed and simply stays dormant for the missing ones.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class AdvicePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.casualties.physio.advice";
        public const string PluginName = "Physio Clinical Advice";
        public const string PluginVersion = "1.0.0";

        internal const string CardiacModGuid = "com.casualties.realistic.ecg";
        internal const string NeuroModGuid = "com.casualties.neurology.overhaul";
        internal const string RespirationModGuid = "com.casualties.realistic.respiration";

        internal static ManualLogSource Log = null!;

        private Harmony? _harmony;

        private void Awake()
        {
            Log = Logger;

            bool enableCardiac = Config.Bind("Panels", "CardiacPanel", true,
                "检测到 RealisticCardiacEcgMod 时，在六导联心电图仪面板下方追加临床建议条").Value;
            bool enableNeuro = Config.Bind("Panels", "NeuroPanel", true,
                "检测到 NeurologyOverhaulMod 时，在双通道脑电图仪面板下方追加临床建议条").Value;
            bool enableRespiration = Config.Bind("Panels", "RespirationPanel", true,
                "检测到 RealisticRespirationMod 时，在血气分析仪面板下方追加临床建议条").Value;

            _harmony = new Harmony(PluginGuid);

            int installed = 0;
            if (enableCardiac && CardiacPanelIntegration.TryInstall(_harmony)) installed++;
            if (enableNeuro && NeuroPanelIntegration.TryInstall(_harmony)) installed++;
            if (enableRespiration && RespirationPanelIntegration.TryInstall(_harmony)) installed++;

            if (installed == 0)
                Log.LogWarning("未检测到心电/神经/呼吸三个大修 Mod（或其面板类型不匹配），本插件保持待机。");
            else
                Log.LogInfo($"已为 {installed} 个面板注入临床建议条（情况说明 + 计算给药建议）。");
        }

        private void OnDestroy()
        {
            try { _harmony?.UnpatchSelf(); } catch { }
        }

        internal static bool IsPluginLoaded(string guid)
        {
            try
            {
                return Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(guid);
            }
            catch
            {
                return false;
            }
        }
    }
}
