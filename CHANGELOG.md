# Changelog

All notable changes to **Physio Clinical Advice Mod** will be documented in this file.

## [V1.0.0] - 2026-12-13

### Added
- **独立注入式临床建议条**：本 Mod 不修改三个大修 Mod 的源码，启动时按 BepInEx GUID 检测
  `RealisticCardiacEcgMod` / `NeurologyOverhaulMod` / `RealisticRespirationMod`，命中后通过
  Harmony 后置补丁挂在对应面板的 `Start()` 上，在面板底部追加一条建议横条（左侧色带 + 单行文字），
  支持三者任意组合（1~3 个），缺失时自动跳过并写日志。
- **零编译期依赖的反射遥测**：面板私有字段 `_rootGo` / `_body`、各 Mod 的
  `GetOrCreate(body)`、`Sim.LastTelemetry` / `LastController.LastSnapshot` 全部走反射，
  建议条以 10Hz 读取遥测并随面板一起销毁，不写入、不改变原 Mod 状态。
- **心电决策引擎 (`CardiacAdvice`)**：室颤/心室停搏/室速（按 MAP、CO 分不稳定与稳定）→
  利多卡因中毒 → 心动过缓（自动判断是否安装神经大修以决定阿托品/肾上腺素）→ MAP<65 →
  高血压危象 → 胺碘酮蓄积 → 室早+缺血 → 窦速 → 正常，并附判定所用数值。
- **神经决策引擎 (`NeuroAdvice`)**：利多卡因中枢毒性 → 苯二氮平戒断 → 癫痫持续状态 →
  全面性强直-阵挛 → 失神 → 发作间期棘波 → 发作后抑制 → 脑电等电位 → 慢波脑病 → 正常。
- **呼吸决策引擎 (`RespirationAdvice`)**：循环骤停（跨 Mod 判定）→ 肺衰竭（提示引流而非用药）→
  重度低氧 → 阿片/镇静抑制 → 尼可刹米过量 → pH<7.20 → 各型酸碱失衡 → 延髓抑制 → 正常。
- **配置项**：三个面板的注入开关（`BepInEx/config/com.casualties.physio.advice.cfg`）。
- **离线验证**：`PhysioAdviceVerifier` 覆盖三个系统共 35 条分支断言，GitHub Actions 自动执行。
