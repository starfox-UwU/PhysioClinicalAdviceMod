# Changelog

All notable changes to **Physio Clinical Advice Mod** will be documented in this file.

## [V1.0.4] - 2026-12-13

### Added
- **动脉压实时监护窗（`PhysiologyMonitorOverlay`）也注入建议条**：挂在窗口下方，随窗口一起拖动；
  使用紧凑两行格式（`情况: 标签 +并发数` / `建议: 首段处置`），因为该窗口只有 420px 宽。
  监护窗会跟随 `_targetBody`（当前正在检查的病人），所以换人检查时建议同步切换；
  配置项 `[Panels] MonitorPanel`。
- `Advice.ToCompactString()`：把完整建议压缩为两行（标签 + 首段处置），供窄面板复用；
  验证器新增 3 条断言（共 **48** 条）。

## [V1.0.3] - 2026-12-13

### Added
- **右上角常驻状态 HUD**：屏幕右上角三行状态牌（心电 / 神经 / 呼吸），显示当前情况标签并按
  危急程度着色，左侧色带取三者最严重值；三个系统同时列出、互不覆盖。
  打开医疗面板（WoundView）或任意小游戏时自动隐藏，无芯片模式不显示；配置项 `[Hud] CornerHud`。
- **多情况并列显示**：新增 `Advice.Tag` 与 `Advice.Extras`。同一系统同时存在多个异常时，主处置
  取最紧急一条，其余以「合并: …」保留（如室颤 + 利多卡因中毒 + 心肌缺血），建议条自动由 1 行
  增高为 2 行，不再互相覆盖。三个决策引擎均补充了并发情况采集：
  心电（利多卡因/胺碘酮/心肌缺血/MAP/室早）、神经（利多卡因/BZD 戒断/癫痫前兴奋）、
  呼吸（肺衰竭/pH/低氧/CO2 潴留/阿片抑制）。
- **无芯片模式全隐藏**：`WorldGeneration.unchipped` 为真时面板建议条与 HUD 全部隐藏，
  组件保持运行、装芯片后自动恢复。

### Changed
- 神经判定顺序调整：**癫痫持续状态 / 全面性强直-阵挛 / 失神** 现在优先于「苯二氮平戒断」
  （戒断转为并列的「合并」项），避免把正在发作的病人判成单纯戒断。

## [V1.0.2] - 2026-12-13

### Added
- **新旧版本双兼容（旧发行版 + 新源码版）**：新增运行时药品探测 `DrugAvailability`，直接读游戏的
  `Liquids.Registry`，按"玩家实际能拿到的药"给出建议，切换 DLL 版本无需重新编译本插件。
  - 心肌灌注不足：只有当 `dopamine` 液体存在（心电 **V1.1.0+** 才注册）时才推荐
    「多巴胺 10mL」，否则改为「肾上腺素 10mL 静推；无效加抗利尿激素 10mL」。
  - 高血压危象：`sodiumnitroprusside` 缺失时不再推荐硝普钠，改为「停用升压药 + 镇静镇痛降温」。
  - 心动过缓：阿托品改为「液体注册表探测 + 神经大修 GUID」双判定。
- `PhysioAdviceVerifier` 新增 3 条兼容性断言（共 **38** 条）：旧版推荐不含多巴胺、硝普钠缺失回退等。

### Compatibility matrix

| 已安装的大修 Mod | 本插件的处理 |
|---|---|
| 心电 **1.0.0**（GitHub Release，无动脉压遥测） | MAP/SBP/DBP 由本体 `Body.bloodPressure` 换算；不推荐未注册的 dopamine |
| 心电 **1.1.0**（源码，含 ABP + 硝普钠/加压素/多巴胺 PK） | 直接读取原生动脉压与药物浓度，推荐 dopamine / 硝普钠 |
| 神经 **1.0.0 / 1.0.1** | 遥测字段完全一致，逻辑不变 |
| 呼吸 **1.0.2** | 字段一致，逻辑不变 |

## [V1.0.1] - 2026-12-13

### Fixed
- **加载顺序导致漏挂面板**：插件的检测原本在 `Awake()` 里执行，而 BepInEx 按字母序加载，
  `Physio…` 排在 `RealisticRespiration…` 之前，检测时呼吸模组尚未加载 → 只注入了 2 个面板
  （游戏日志：`已为 2 个面板注入`）。现在声明 3 个 `BepInDependency(SoftDependency)` 强制三个大修
  先加载，并把挂钩从 `Awake()` 推迟到 `Start()` 作为双保险；检测也改为「GUID 或面板类型存在」二者其一即可。
- **旧版心电模组（1.0.x）动脉压遥测缺失**：`CardiacTelemetrySnapshot` 在 1.0.x 没有
  `SystolicBp5s` / `DiastolicBp5s` / `MeanArterialPressure5s`（1.1.0 才加入），MAP 被读成 0，
  正常病人也会被判成「组织灌注不足」。现在缺失时改用本体 `Body.bloodPressure` 换算
  （93.333 mmHg MAP == 120），SBP/DBP 同源推算，首次生效时写一条日志说明。
- **陈旧快照**：心电建议条改为优先从 `Worker.GetTelemetrySnapshot()` 拉取实时快照，
  `LastSnapshot` 仅作回退，避免面板未刷新时读到上一帧/初始值。
- **日志噪音**：可选的反射成员改用原生反射查找，不再触发 HarmonyX 的
  `Could not find field for type CardiacSimCore.CardiacTelemetrySnapshot and name SystolicBp5s` 警告。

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
