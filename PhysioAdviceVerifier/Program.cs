using System;
using PhysioAdviceCore;

namespace PhysioAdviceVerifier
{
    /// <summary>
    /// Offline regression suite for the clinical decision-support engine.
    /// Runs without Unity / the game: `dotnet run --project PhysioAdviceVerifier`.
    /// </summary>
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Assert(string name, bool condition, string detail)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine($"[PASS] {name}: {detail}");
            }
            else
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {detail}");
            }
        }

        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== Physio Clinical Advice — decision engine verifier ===\n");

            VerifyCardiac();
            VerifyNeuro();
            VerifyRespiration();
            VerifyConcurrentFindings();
            VerifyDisplayContract();

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------------ cardiac
        private static void VerifyCardiac()
        {
            var withAtropine = CardiacContext.Default;
            var noAtropine = new CardiacContext { Alive = true, AtropineAvailable = false, MyocardialIschemia = 0f };

            Check("VF", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.VentricularFibrillation,
                    MeanArterialPressure = 9f,
                    CardiacOutputLpm = 0.2f,
                    HeartRateBpm = 0f
                }, in withAtropine), AdviceSeverity.Critical, "心室颤动", "除颤");

            Check("Asystole", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.Asystole,
                    MeanArterialPressure = 0f,
                    CardiacOutputLpm = 0f
                }, in withAtropine), AdviceSeverity.Critical, "心室停搏", "CPR");

            Check("Unstable VT", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.VentricularTachycardia,
                    MeanArterialPressure = 42f,
                    CardiacOutputLpm = 1.4f,
                    HeartRateBpm = 210f
                }, in withAtropine), AdviceSeverity.Critical, "室性心动过速", "同步电复律");

            Check("Stable VT", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.VentricularTachycardia,
                    MeanArterialPressure = 88f,
                    CardiacOutputLpm = 4.6f,
                    HeartRateBpm = 165f
                }, in withAtropine), AdviceSeverity.Warning, "室性心动过速", "胺碘酮");

            Check("Brady + hypoperfusion (atropine available)", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.SinusBradycardia,
                    HeartRateBpm = 38f,
                    MeanArterialPressure = 58f,
                    CardiacOutputLpm = 3.1f
                }, in withAtropine), AdviceSeverity.Warning, "心动过缓", "阿托品");

            Check("Brady + hypoperfusion (no neuro mod)", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.SinusBradycardia,
                    HeartRateBpm = 38f,
                    MeanArterialPressure = 58f,
                    CardiacOutputLpm = 3.1f
                }, in noAtropine), AdviceSeverity.Warning, "心动过缓", "肾上腺素");

            Check("Hypoperfusion", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 96f,
                    MeanArterialPressure = 48f,
                    CardiacOutputLpm = 2.8f
                }, in withAtropine), AdviceSeverity.Warning, "灌注不足", "多巴胺");

            Check("Hypertensive crisis", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 104f,
                    SystolicBp = 205f,
                    DiastolicBp = 122f,
                    MeanArterialPressure = 150f,
                    CardiacOutputLpm = 7.2f
                }, in withAtropine), AdviceSeverity.Warning, "高血压危象", "硝普钠");

            Check("Lidocaine toxicity", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 88f,
                    MeanArterialPressure = 92f,
                    CardiacOutputLpm = 5.6f,
                    LidocaineMgL = 6.4f
                }, in withAtropine), AdviceSeverity.Warning, "利多卡因", "停药");

            Check("Amiodarone load", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 92f,
                    MeanArterialPressure = 96f,
                    CardiacOutputLpm = 5.9f,
                    AmiodaroneMgL = 3.1f
                }, in withAtropine), AdviceSeverity.Caution, "胺碘酮蓄积", "暂停");

            Check("Normal sinus", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 72f,
                    SystolicBp = 120f,
                    DiastolicBp = 80f,
                    MeanArterialPressure = 93.3f,
                    CardiacOutputLpm = 5.78f,
                    EjectionFraction = 0.62f
                }, in withAtropine), AdviceSeverity.Normal, "窦性心律", "无需血管活性药物");

            var dead = new CardiacContext { Alive = false };
            Check("Dead patient", CardiacAdvice.Evaluate(default, in dead), AdviceSeverity.Critical, "无生命体征", "停止给药");

            // ---- old/new build compatibility: cardiac 1.0.x has no dose-staged dopamine liquid ----
            var legacy = CardiacContext.LegacyBuild;
            var legacyHypoperfusion = CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 96f,
                    MeanArterialPressure = 48f,
                    CardiacOutputLpm = 2.8f
                }, in legacy);
            Check("Legacy 1.0.x hypoperfusion uses epinephrine", legacyHypoperfusion,
                AdviceSeverity.Warning, "灌注不足", "肾上腺素");
            Assert("Legacy 1.0.x advice never names the missing dopamine liquid",
                !legacyHypoperfusion.Action.Contains("多巴胺"), legacyHypoperfusion.Action);

            var noNitro = CardiacContext.Default;
            noNitro.NitroprussideAvailable = false;
            Check("Crisis without nitroprusside falls back", CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 104f,
                    SystolicBp = 205f,
                    MeanArterialPressure = 150f,
                    CardiacOutputLpm = 7.2f
                }, in noNitro), AdviceSeverity.Warning, "高血压危象", "停用所有升压药");
        }

        // ------------------------------------------------------------------ neuro
        private static void VerifyNeuro()
        {
            var ctx = NeuroContext.Default;

            Check("Status epilepticus", NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.StatusEpilepticusContinuous,
                    TotalStatusDurationSec = 420f,
                    CorticalExcitability = 46f,
                    SeizureThreshold = 26f
                }, in ctx), AdviceSeverity.Critical, "癫痫持续状态", "咪达唑仑");

            Check("GTCS clonic", NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.GTCSClonicSpikeBursts,
                    Phase = SeizurePhase.Clonic,
                    PhaseElapsedSec = 34f
                }, in ctx), AdviceSeverity.Critical, "全面性强直-阵挛发作", "咪达唑仑");

            Check("Absence 3Hz", NeuroAdvice.Evaluate(
                new NeuroState { Pattern = EegPattern.AbsenceSpikeAndWave3Hz },
                in ctx), AdviceSeverity.Warning, "失神发作", "氯硝西泮");

            Check("Interictal spikes", NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.InterictalEpileptiformSpikes,
                    CorticalExcitability = 33f,
                    SeizureThreshold = 29f,
                    KindlingFactor = 1.4f
                }, in ctx), AdviceSeverity.Caution, "发作间期棘波", "左乙拉西坦");

            Check("Isoelectric EEG", NeuroAdvice.Evaluate(
                new NeuroState { Pattern = EegPattern.IsoelectricFlatline },
                in ctx), AdviceSeverity.Critical, "脑电等电位", "血压");

            Check("Postictal suppression", NeuroAdvice.Evaluate(
                new NeuroState { Pattern = EegPattern.PostictalSuppression },
                in ctx), AdviceSeverity.Caution, "发作后抑制", "无需");

            Check("BZD withdrawal", NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.DrowsyTheta,
                    BzdWithdrawalSeverity = 0.62f,
                    BzdAdaptation = 1.35f
                }, in ctx), AdviceSeverity.Warning, "苯二氮平戒断", "氯硝西泮");

            Check("Lidocaine overrides ictal advice", NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.GTCSTonicPolyspikes,
                    LidocaineMgL = 7.2f
                }, in ctx), AdviceSeverity.Warning, "利多卡因", "停药");

            Check("Normal EEG", NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.NormalAlphaBeta,
                    CorticalExcitability = 12f,
                    SeizureThreshold = 40f
                }, in ctx), AdviceSeverity.Normal, "脑电正常", "无需神经科用药");

            var dead = new NeuroContext { Alive = false, Conscious = false, BrainHealth = 0f };
            Check("Dead patient (neuro)", NeuroAdvice.Evaluate(default, in dead), AdviceSeverity.Critical, "无生命体征", "停止给药");
        }

        // ------------------------------------------------------------------ respiration
        private static void VerifyRespiration()
        {
            var ctx = RespContext.Default;
            var arrest = new RespContext { Alive = true, CardiacArrest = true };

            Check("Cardiac arrest triage", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 20f,
                    PaCO2MmHg = 82f,
                    BloodPh = 7.05f,
                    AcidBase = AcidBaseStatus.RespiratoryAcidosis
                }, in arrest), AdviceSeverity.Critical, "循环骤停", "除颤");

            Check("Pulmonary failure -> drainage", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 52f,
                    PaCO2MmHg = 68f,
                    BloodPh = 7.18f,
                    AlveolarVentilationEff = 0f,
                    FailureReason = PulmonaryFailureReason.SevereHemothorax,
                    AcidBase = AcidBaseStatus.RespiratoryAcidosis
                }, in ctx), AdviceSeverity.Critical, "肺衰竭", "胸腔引流");

            Check("Severe hypoxaemia", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 44f,
                    PaCO2MmHg = 38f,
                    BloodPh = 7.44f,
                    SpO2Percent = 78f,
                    AcidBase = AcidBaseStatus.Normal
                }, in ctx), AdviceSeverity.Critical, "重度低氧血症", "吸入氧浓度");

            Check("Opioid hypoventilation", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 68f,
                    PaCO2MmHg = 58f,
                    BloodPh = 7.24f,
                    OpiateSuppressionFactor = 0.72f,
                    ActualRpm = 4f,
                    AcidBase = AcidBaseStatus.RespiratoryAcidosis
                }, in ctx), AdviceSeverity.Warning, "阿片抑制呼吸中枢", "纳洛酮");

            Check("Sedative suppression", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 74f,
                    PaCO2MmHg = 52f,
                    BloodPh = 7.28f,
                    BzdSuppressionFactor = 0.55f,
                    ActualRpm = 6f,
                    AcidBase = AcidBaseStatus.RespiratoryAcidosis
                }, in ctx), AdviceSeverity.Warning, "镇静药抑制呼吸", "减量");

            Check("Nikethamide overdose", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 96f,
                    PaCO2MmHg = 30f,
                    BloodPh = 7.52f,
                    NikethamideConc = 2.1f,
                    AcidBase = AcidBaseStatus.RespiratoryAlkalosis
                }, in ctx), AdviceSeverity.Warning, "尼可刹米过量", "停药");

            Check("Respiratory acidosis", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 70f,
                    PaCO2MmHg = 58f,
                    BloodPh = 7.28f,
                    BicarbonateMmolL = 26f,
                    AcidBase = AcidBaseStatus.RespiratoryAcidosis
                }, in ctx), AdviceSeverity.Warning, "呼吸性酸中毒", "尼可刹米");

            Check("Metabolic acidosis (low HCO3-)", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 92f,
                    PaCO2MmHg = 32f,
                    BloodPh = 7.24f,
                    BicarbonateMmolL = 14f,
                    BaseExcessMmolL = -11f,
                    AcidBase = AcidBaseStatus.MetabolicAcidosis
                }, in ctx), AdviceSeverity.Warning, "代谢性酸中毒", "碳酸氢钠");

            Check("Severe acidemia pH < 7.20", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 88f,
                    PaCO2MmHg = 36f,
                    BloodPh = 7.12f,
                    BicarbonateMmolL = 11f,
                    AcidBase = AcidBaseStatus.MetabolicAcidosis
                }, in ctx), AdviceSeverity.Critical, "重度酸血症", "碳酸氢钠");

            Check("Hyperventilation alkalosis", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 104f,
                    PaCO2MmHg = 28f,
                    BloodPh = 7.52f,
                    ActualRpm = 32f,
                    AcidBase = AcidBaseStatus.RespiratoryAlkalosis
                }, in ctx), AdviceSeverity.Caution, "呼吸性碱中毒", "无需用药");

            Check("Normal blood gas", RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 97f,
                    PaCO2MmHg = 40f,
                    BloodPh = 7.40f,
                    BicarbonateMmolL = 24f,
                    SpO2Percent = 98f,
                    MedullaryExcitability = 1.0f,
                    AlveolarVentilationEff = 1.0f,
                    AcidBase = AcidBaseStatus.Normal
                }, in ctx), AdviceSeverity.Normal, "酸碱平衡正常", "无需气血药物");

            var dead = new RespContext { Alive = false };
            Check("Dead patient (resp)", RespirationAdvice.Evaluate(default, in dead), AdviceSeverity.Critical, "无生命体征", "停止给药");
        }

        // ------------------------------------------------------------------ concurrent findings
        private static void VerifyConcurrentFindings()
        {
            var ctx = CardiacContext.Default;

            // VF + lidocaine toxicity: the VF action must stay primary, but toxicity must not vanish.
            var vfPlusTox = CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.VentricularFibrillation,
                    MeanArterialPressure = 8f,
                    CardiacOutputLpm = 0.1f,
                    LidocaineMgL = 6.4f
                }, in ctx);
            Assert("VF keeps lidocaine toxicity visible", vfPlusTox.Tag == "心室颤动" && vfPlusTox.Extras.Contains("利多卡因中毒"),
                vfPlusTox.ToTwoLineString());

            // VF + amiodarone load.
            var vfPlusAmio = CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.VentricularFibrillation,
                    MeanArterialPressure = 8f,
                    AmiodaroneMgL = 3.1f
                }, in ctx);
            Assert("VF keeps amiodarone load visible", vfPlusAmio.Extras.Contains("胺碘酮蓄积"),
                vfPlusAmio.ToTwoLineString());

            // Two findings must both be rendered (no overwrite).
            var twoLine = vfPlusTox.ToTwoLineString();
            Assert("Two findings render on two lines", twoLine.Contains("心室颤动") && twoLine.Contains("利多卡因中毒") && twoLine.Contains("\n▶ 建议: "),
                twoLine.Replace("\n", " ⏎ "));

            // Stable sinus + hypotension: MAP note belongs to the primary line, not duplicated.
            var perfusing = CardiacAdvice.Evaluate(
                new CardiacState
                {
                    Rhythm = CardiacRhythm.NormalSinus,
                    HeartRateBpm = 88f,
                    MeanArterialPressure = 58f,
                    CardiacOutputLpm = 3.6f
                }, in ctx);
            Assert("Hypotension not duplicated in extras", perfusing.Tag == "灌注不足" && !perfusing.HasExtras,
                perfusing.ToDisplayString());

            // Neuro: status epilepticus + benzodiazepine withdrawal.
            var sePlusWithdrawal = NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.StatusEpilepticusContinuous,
                    TotalStatusDurationSec = 360f,
                    CorticalExcitability = 50f,
                    SeizureThreshold = 28f,
                    BzdWithdrawalSeverity = 0.55f
                }, NeuroContext.Default);
            Assert("Status epilepticus keeps BZD withdrawal visible", sePlusWithdrawal.Extras.Contains("BZD 戒断"),
                sePlusWithdrawal.ToTwoLineString());

            // Neuro: pre-ictal excitability flagged next to a normal EEG.
            var preIctal = NeuroAdvice.Evaluate(
                new NeuroState
                {
                    Pattern = EegPattern.NormalAlphaBeta,
                    CorticalExcitability = 38f,
                    SeizureThreshold = 40f
                }, NeuroContext.Default);
            Assert("Pre-ictal excitability flagged on normal EEG", preIctal.Extras.Contains("兴奋"),
                preIctal.ToTwoLineString());

            // Respiration: pulmonary failure + hypoxaemia -> drainage stays primary, hypoxaemia visible.
            var failPlusHypox = RespirationAdvice.Evaluate(
                new RespState
                {
                    PaO2MmHg = 48f,
                    PaCO2MmHg = 62f,
                    BloodPh = 7.19f,
                    FailureReason = PulmonaryFailureReason.SevereHemothorax,
                    AcidBase = AcidBaseStatus.RespiratoryAcidosis
                }, RespContext.Default);
            Assert("Pulmonary failure keeps hypoxaemia visible",
                failPlusHypox.Tag == "肺衰竭" && failPlusHypox.Extras.Contains("PaO2") && !failPlusHypox.Extras.Contains("肺衰竭"),
                failPlusHypox.ToTwoLineString());
        }

        // ------------------------------------------------------------------ display
        private static void VerifyDisplayContract()
        {
            var advice = new Advice("心室颤动：心脏无有效射血 (MAP 9)", "立即除颤 200J", AdviceSeverity.Critical);
            string line = advice.ToDisplayString();
            Assert("Display line shape", line.StartsWith("情况: ") && line.Contains("▶ 建议: "), line);

            // Compact form used by the narrow (420 px) arterial-pressure monitor window.
            var compact = new Advice(
                "心室颤动：心脏无有效射血 (MAP 9, CO 0.1 L/min)",
                "立即非同步除颤 200J；肾上腺素 20mL 静推；3 次后胺碘酮 20mL(150mg)",
                AdviceSeverity.Critical, "心室颤动", "利多卡因中毒 6.4mg/L");
            string compactText = compact.ToCompactString();
            Assert("Compact monitor line keeps tag + extras count",
                compactText.Contains("情况: 心室颤动 +1") && compactText.Contains("建议: 立即非同步除颤 200J"),
                compactText.Replace("\n", " ⏎ "));
            Assert("Compact monitor line drops later clauses",
                !compactText.Contains("肾上腺素") && compactText.Split('\n').Length == 2,
                compactText.Replace("\n", " ⏎ "));

            var plainCompact = new Advice("窦性心律，灌注良好", "无需血管活性药物；维持容量", AdviceSeverity.Normal, "窦性心律");
            Assert("Compact monitor line without extras",
                plainCompact.ToCompactString() == "情况: 窦性心律\n建议: 无需血管活性药物",
                plainCompact.ToCompactString().Replace("\n", " ⏎ "));
        }

        private static void Check(string label, Advice advice, AdviceSeverity expectedSeverity, string expectedImpression, string expectedAction)
        {
            bool severityOk = advice.Severity == expectedSeverity;
            bool impressionOk = advice.Impression.Contains(expectedImpression);
            bool actionOk = advice.Action.Contains(expectedAction);
            Assert(label, severityOk && impressionOk && actionOk, advice.ToDisplayString());
        }
    }
}
