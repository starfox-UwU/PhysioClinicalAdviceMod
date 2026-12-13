using System;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Stand-alone add-on that detects any of the three physiology overhaul mods
    /// (RealisticCardiacEcgMod / NeurologyOverhaulMod / RealisticRespirationMod) and injects
    ///   1) a one-line (two-line when several findings coexist) advice bar under the matching panel,
    ///   2) an always-on top-right HUD summarising the current situation,
    /// both hidden in unchipped games and while a medical panel / minigame is open.
    ///
    /// The three mods are NOT referenced at compile time and are NOT modified: panel types and
    /// telemetry structs are resolved through reflection, so the add-on loads fine with 0-3 of them
    /// installed and simply stays dormant for the missing ones.
    ///
    /// Soft dependencies guarantee BepInEx loads those mods BEFORE this add-on, and panel hooking is
    /// deferred to Start() as a second safety net.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(CardiacModGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(NeuroModGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(RespirationModGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class AdvicePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.casualties.physio.advice";
        public const string PluginName = "Physio Clinical Advice";
        public const string PluginVersion = "1.0.4";

        internal const string CardiacModGuid = "com.casualties.realistic.ecg";
        internal const string NeuroModGuid = "com.casualties.neurology.overhaul";
        internal const string RespirationModGuid = "com.casualties.realistic.respiration";

        internal static ManualLogSource Log = null!;

        private Harmony? _harmony;
        private bool _enableCardiac;
        private bool _enableMonitor;
        private bool _enableNeuro;
        private bool _enableRespiration;
        private bool _enableHud;

        private void Awake()
        {
            Log = Logger;

            _enableCardiac = Config.Bind("Panels", "CardiacPanel", true,
                "检测到 RealisticCardiacEcgMod 时，在六导联心电图仪面板下方追加临床建议条").Value;
            _enableMonitor = Config.Bind("Panels", "MonitorPanel", true,
                "检测到 RealisticCardiacEcgMod 时，在动脉压实时监护窗下方追加紧凑建议条").Value;
            _enableNeuro = Config.Bind("Panels", "NeuroPanel", true,
                "检测到 NeurologyOverhaulMod 时，在双通道脑电图仪面板下方追加临床建议条").Value;
            _enableRespiration = Config.Bind("Panels", "RespirationPanel", true,
                "检测到 RealisticRespirationMod 时，在血气分析仪面板下方追加临床建议条").Value;

            _enableHud = Config.Bind("Hud", "CornerHud", true,
                "在屏幕右上角常驻显示当前情况（打开医疗面板/小游戏时自动隐藏，无芯片模式不显示）").Value;
        }

        /// <summary>
        /// Hook panels only after every plugin finished loading, so a mod that happens to load
        /// after us (e.g. RealisticRespirationMod) is still detected.
        /// </summary>
        private void Start()
        {
            _harmony = new Harmony(PluginGuid);

            int installed = 0;
            if (_enableCardiac && CardiacPanelIntegration.TryInstall(_harmony)) installed++;
            if (_enableMonitor && MonitorPanelIntegration.TryInstall(_harmony)) installed++;
            if (_enableNeuro && NeuroPanelIntegration.TryInstall(_harmony)) installed++;
            if (_enableRespiration && RespirationPanelIntegration.TryInstall(_harmony)) installed++;

            if (installed == 0)
                Log.LogWarning("未检测到心电/神经/呼吸三个大修 Mod（或面板类型不匹配），本插件保持待机。");
            else
                Log.LogInfo($"已为 {installed} 个面板注入临床建议条（情况说明 + 计算给药建议）。");

            if (_enableHud && installed > 0)
                StartCornerHud();
        }

        private void StartCornerHud()
        {
            try
            {
                var driverGo = new GameObject("PhysioAdviceHudDriver");
                DontDestroyOnLoad(driverGo);
                driverGo.AddComponent<AdviceHudDriver>();
                CornerHud.Ensure();
                Log.LogInfo("右上角常驻状态 HUD 已启用（无芯片或打开面板时自动隐藏）。");
            }
            catch (Exception ex)
            {
                Log.LogWarning($"右上角状态 HUD 启动失败：{ex.Message}");
            }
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
