# Physio Clinical Advice Mod（生理临床建议 · 独立注入版）

为 *Casualties Unknown* 打造的独立 BepInEx 5 插件：**自动检测**已安装的三个生理大修 Mod
（心电 / 神经 / 呼吸），并把对应系统的**「当前情况 + 计算得出的给药建议」**注入到它的仪器面板里。

三个大修 Mod **不需要任何源码改动、也不在编译期被引用**——本插件通过反射读取它们的面板与遥测数据，
只在检测到某个 Mod 时才为它注入一条建议横条；其它三个都缺失时插件保持待机，不影响游戏。

```
┌──────────────────────────────────────────────┐
│  六导联心电图仪 / 双通道脑电图仪 / 血气分析仪        │  ← 原 Mod 面板，完全未改动
├──────────────────────────────────────────────┤
│ ▎情况: 心室颤动：心脏无有效射血 (MAP 9, CO 0.2)  │  ← 本插件注入的建议条
│   ▶ 建议: 立即非同步除颤 200J；肾上腺素 20mL …    │
└──────────────────────────────────────────────┘
```

---

## 1. 检测与注入机制

启动时按 BepInEx 插件 GUID 检测，三者互不依赖、可任意组合（1~3 个）：

| 检测到的 Mod | GUID | 注入目标面板 | 建议来源 |
|---|---|---|---|
| RealisticCardiacEcgMod | `com.casualties.realistic.ecg` | 六导联心电图仪 `MultiLeadEcgMinigame` | `CardiacTelemetrySnapshot` |
| RealisticCardiacEcgMod | `com.casualties.realistic.ecg` | **动脉压实时监护窗** `PhysiologyMonitorOverlay`（紧凑两行） | `CardiacTelemetrySnapshot` |
| NeurologyOverhaulMod | `com.casualties.neurology.overhaul` | 双通道脑电图仪 `DualChannelEegMinigame` | `NeuroTelemetrySnapshot` |
| RealisticRespirationMod | `com.casualties.realistic.respiration` | 血气分析仪 `AbgAnalyzerMinigame` | `RespirationTelemetrySnapshot` |

监护窗只有 420px 宽，因此使用**紧凑两行**格式，并且跟随 `_targetBody`（你正在检查的那个病人），
窗口拖动时建议条一起移动：

```
情况: 心室颤动 +1
建议: 立即非同步除颤 200J
```

注入方式：Harmony 后置补丁命中面板的 `Start()`，读取面板私有字段 `_body`，再在面板根节点
（私有字段 `_rootGo`）底部追加一条横条（左侧色带 + 文字），条内挂一个 `MonoBehaviour`
以 10Hz 刷新，随面板一起销毁——不触碰面板内部任何布局、纹理或逻辑。

### 右上角常驻状态 HUD

屏幕右上角常驻一块三行状态牌，每个已安装系统一行（心电 / 神经 / 呼吸），显示**当前情况标签**
（如「心室颤动」「癫痫持续状态」「呼吸性酸中毒」），按危急程度着色，左侧色带取三者中最严重的一档。

- 三个系统**同时列出**，互不覆盖；某一系统读到并发情况时在该行追加 `+N`。
- **打开医疗面板（WoundView）或任意小游戏时自动隐藏**，关闭后自动恢复。
- **无芯片模式（`WorldGeneration.unchipped`）完全不显示**。
- 可在配置 `[Hud] CornerHud = false` 关闭。

### 多情况并列（不再相互覆盖）

同一系统可能同时存在多个异常（例如室颤 + 利多卡因中毒 + 心肌缺血）。主处置取最紧急的一条，
其余情况以「合并: …」的形式保留：

```
情况: 心室颤动：心脏无有效射血 (MAP 9, CO 0.1 L/min)　·　合并: 利多卡因中毒 6.4mg/L
▶ 建议: 立即非同步除颤 200J；肾上腺素 20mL 静推；3 次后胺碘酮 20mL(150mg)
```

有并发情况时建议条自动由 1 行增高为 2 行；没有时保持 1 行，不占用额外屏幕空间。

### 无芯片模式

`WorldGeneration.unchipped` 为真时：面板建议条与右上角 HUD **全部隐藏**（组件仍在运行，
装上芯片后立即恢复）。


每个面板的建议条都**只读取**该 Mod 公开的遥测快照（`GetOrCreate(body).Sim.LastTelemetry` 等），
不写入、不改状态，因此不会与 Mod 自身的存档/回放产生冲突。

## 2. 建议内容如何计算

建议不是固定文案，而是按临床优先级对遥测数值做判定后生成的，并附上判定所依据的数值：

**心电（ACLS 顺序）**：室颤 → 心室停搏 → 室速（按 MAP/CO 分稳定与不稳定）→ 利多卡因中毒 →
心动过缓（有神经大修时给阿托品，否则肾上腺素）→ MAP<65 → 收缩压>180 → 胺碘酮蓄积 → 室早+缺血 → 窦速 → 正常。

**神经（EEG 顺序）**：利多卡因中枢毒性 → 苯二氮平戒断 → 癫痫持续状态 → 全面性强直-阵挛 → 失神 →
发作间期棘波 → 发作后抑制 → 脑电等电位 → 弥漫性慢波脑病 → 正常。

**呼吸（ABG 顺序）**：循环骤停（跨 Mod 判定，优先于血气）→ 肺衰竭（建议引流而非用药）→
重度低氧 → 阿片/镇静抑制（纳洛酮 / 减停）→ 尼可刹米过量 → pH<7.20 → 各型酸碱失衡 → 延髓抑制 → 正常。

剂量按各 Mod 自身的药代参数给：胺碘酮 20mL=150mg、肾上腺素 20mL=100 单位、利多卡因 10mL=100mg、
咪达唑仑 3.5mL≈1 个治疗单位、尼可刹米 4mL≈1.0、碳酸氢钠 15mL≈6mmol/L。

## 3. 安装

1. 安装 [BepInEx 5](https://github.com/BepInEx/BepInEx)（Mono 版本）。
2. 把 Release 包里的 **`PhysioClinicalAdviceMod.dll` 和 `PhysioAdviceCore.dll`** 一起放进 `BepInEx/plugins/`。
3. 正常启动游戏即可；只有装了对应大修 Mod 的面板才会出现建议条。

> 三个大修 Mod 请使用**官方原版**，不要使用任何"已内置建议条"的改动版本，否则会出现两条重复建议。

## 4. 配置

首次运行后在 `BepInEx/config/com.casualties.physio.advice.cfg` 生成：

```ini
[Panels]
CardiacPanel = true      # 是否给心电面板注入
MonitorPanel = true      # 是否给动脉压实时监护窗注入（紧凑两行）
NeuroPanel = true        # 是否给脑电面板注入
RespirationPanel = true  # 是否给血气面板注入

[Hud]
CornerHud = true         # 右上角常驻状态 HUD
```

## 5. 目录结构

```
PhysioAdviceCore/         # 零 Unity 依赖的纯临床决策引擎（可离线测试）
PhysioClinicalAdviceMod/  # BepInEx 插件：GUID 检测 + Harmony 注入 + 反射遥测
PhysioAdviceVerifier/     # 离线回归测试（35 条分支断言）
```

## 6. 构建

```powershell
# 方式一：复制 Directory.Build.props.example 为 Directory.Build.props 并改成本机路径
dotnet build PhysioClinicalAdviceMod/PhysioClinicalAdviceMod.csproj -c Release

# 方式二：命令行覆盖路径
dotnet build PhysioClinicalAdviceMod/PhysioClinicalAdviceMod.csproj -c Release `
  -p:BepInExCoreDir="<游戏目录>\BepInEx\core" `
  -p:GameManagedDir="<游戏目录>\CasualtiesUnknown_Data\Managed"
```

离线验证（不需要游戏，CI 会自动跑）：

```powershell
dotnet run --project PhysioAdviceVerifier/PhysioAdviceVerifier.csproj
```

产物：`PhysioClinicalAdviceMod/bin/Release/netstandard2.1/PhysioClinicalAdviceMod.dll` + `PhysioAdviceCore.dll`。

## 7. 反射契约（大修 Mod 升级时请对照）

本插件依赖以下成员名（已对**游戏内实际安装的发行版 DLL** 逐项核对：心电 1.0.0 / 神经 1.0.0 / 呼吸 1.0.2）：

| 类型 | 依赖成员 | 说明 |
|---|---|---|
| `RealisticEcgMod.MultiLeadEcgMinigame` | `Start()`, `_rootGo`, `_body` | 必需 |
| `NeurologyOverhaulMod.DualChannelEegMinigame` | `Start()`, `_rootGo`, `_body` | 必需 |
| `RealisticRespirationMod.UI.AbgAnalyzerMinigame` | `Start()`, `_rootGo`, `_body` | 必需 |
| `…CardiacModManager` / `…BodyCardiacController` | `GetOrCreate(Body)`, `Worker`/`LastSnapshot`, `MyocardialIschemiaLevel` | 必需 |
| `…NeuroModManager` / `…BodyNeuroController` / `NeuroSimulator` | `GetOrCreate(Body)`, `Sim`, `LastTelemetry` | 必需 |
| `…RespirationModManager` / `…BodyRespirationController` / `BodyRespirationSimulator` | `GetOrCreate(Body)`, `Sim`, `LastTelemetry` | 必需 |
| `CardiacTelemetrySnapshot` | `Rhythm`, `HeartRateBpm`, `LeftVentricularCardiacOutputLpm`, `LidocaineConcentration`, `AmiodaroneConcentration`, `HasRecentPvc` | 必需 |
| `CardiacTelemetrySnapshot` | `SystolicBp5s`, `DiastolicBp5s`, `MeanArterialPressure5s` | **1.1.0+ 才有**；缺失时用本体 `Body.bloodPressure` 换算 |

任一必需成员被改名时，只有对应的建议条会静默跳过（日志里有 warning），不影响游戏与其它的面板。

### 加载顺序

插件声明了三个 `BepInDependency(SoftDependency)`，并把面板挂钩放在 `Start()`，因此即使 BepInEx
按字母序先加载本插件，也不会漏掉后加载的 `RealisticRespirationMod`（V1.0.1 修复）。
启动后日志应出现**三行**「检测到 … → … 面板已挂钩」。


## 8. 新旧版本兼容

同一份插件 DLL 同时兼容**旧发行版**与**新源码版**，运行时自动适配（不用重编译）：

| 已安装的大修 Mod | 本插件的处理 |
|---|---|
| 心电 **V1.0.0**（GitHub Release，`CardiacTelemetrySnapshot` 无 `SystolicBp5s/DiastolicBp5s/MeanArterialPressure5s`） | MAP/SBP/DBP 由本体 `Body.bloodPressure` 换算（93.333 mmHg == 120）；不推荐该版本尚未注册的 `dopamine` |
| 心电 **V1.1.0**（源码，含动脉压遥测 + 硝普钠/加压素/多巴胺剂量 PK） | 直接读取原生动脉压与药物浓度，正常推荐多巴胺 / 硝普钠 |
| 神经 **V1.0.0 / V1.0.1** | 遥测字段一致（已逐项核对），逻辑不变 |
| 呼吸 **V1.0.2** | 字段一致，逻辑不变 |

药品建议走运行时探测：读取游戏的 `Liquids.Registry`，只有**确实存在**的液体才会被写进建议。
例如旧心电 1.0.0 没有 `dopamine` 液体，灌注不足时会改推荐「肾上腺素 10mL 静推」。

## 9. 免责声明

本项目是单机游戏 Mod，全部"给药建议"仅用于游戏内拟真玩法，**不构成任何现实医疗建议**。
