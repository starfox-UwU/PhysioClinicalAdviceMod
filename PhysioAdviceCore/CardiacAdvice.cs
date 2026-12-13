using System;

namespace PhysioAdviceCore
{
    /// <summary>Snapshot of RealisticCardiacEcgMod's CardiacTelemetrySnapshot, flattened to plain values.</summary>
    public struct CardiacState
    {
        public CardiacRhythm Rhythm;
        public float HeartRateBpm;
        public float SystolicBp;
        public float DiastolicBp;
        public float MeanArterialPressure;
        public float CardiacOutputLpm;
        public float EjectionFraction;
        public float AmiodaroneMgL;
        public float LidocaineMgL;
        public bool HasRecentPvc;
    }

    public struct CardiacContext
    {
        public bool Alive;
        /// <summary>Injectable atropine present (NeurologyOverhaulMod, or a liquid named "atropine").</summary>
        public bool AtropineAvailable;
        /// <summary>The cardiac mod registers a dose-staged "dopamine" liquid starting with V1.1.0.</summary>
        public bool DopamineAvailable;
        /// <summary>Vanilla "sodiumnitroprusside" liquid present.</summary>
        public bool NitroprussideAvailable;
        /// <summary>"vasopressin" liquid present (renamed 抗利尿激素 by cardiac V1.1.0).</summary>
        public bool VasopressinAvailable;
        public float MyocardialIschemia;

        /// <summary>Everything available (used by the offline verifier as the modern-build baseline).</summary>
        public static CardiacContext Default => new CardiacContext
        {
            Alive = true,
            AtropineAvailable = true,
            DopamineAvailable = true,
            NitroprussideAvailable = true,
            VasopressinAvailable = true,
            MyocardialIschemia = 0f
        };

        /// <summary>Legacy cardiac 1.0.x: no dose-staged dopamine liquid.</summary>
        public static CardiacContext LegacyBuild => new CardiacContext
        {
            Alive = true,
            AtropineAvailable = true,
            DopamineAvailable = false,
            NitroprussideAvailable = true,
            VasopressinAvailable = true,
            MyocardialIschemia = 0f
        };
    }

    /// <summary>
    /// ACLS-ordered bedside decision support for the 6-lead ECG panel:
    /// lethal rhythm -> drug toxicity -> rate -> perfusion -> afterload -> ischemia -> baseline.
    /// </summary>
    public static class CardiacAdvice
    {
        public static Advice Evaluate(in CardiacState s, in CardiacContext ctx)
        {
            if (!ctx.Alive)
                return new Advice("无生命体征", "停止给药，记录死亡时间", AdviceSeverity.Critical);

            float map = s.MeanArterialPressure;
            float sbp = s.SystolicBp;
            float hr = s.HeartRateBpm;
            float co = s.CardiacOutputLpm;
            float ef = s.EjectionFraction;
            float amio = s.AmiodaroneMgL;
            float lido = s.LidocaineMgL;

            // ---------------- 1. Lethal rhythms ----------------
            if (s.Rhythm == CardiacRhythm.VentricularFibrillation)
                return new Advice(
                    $"心室颤动：心脏无有效射血 (MAP {map:0}, CO {co:0.0} L/min)",
                    "立即非同步除颤 200J；肾上腺素 20mL 静推；3 次后胺碘酮 20mL(150mg)",
                    AdviceSeverity.Critical);

            if (s.Rhythm == CardiacRhythm.Asystole)
                return new Advice(
                    $"心室停搏：无电活动，除颤无效 (MAP {map:0}, CO {co:0.0})",
                    "持续 CPR ＋肾上腺素 20mL 静推；纠正缺氧/高钾/低温/张力性气胸",
                    AdviceSeverity.Critical);

            if (s.Rhythm == CardiacRhythm.VentricularTachycardia)
            {
                bool unstable = map < 65f || co < 2.5f;
                if (unstable)
                    return new Advice(
                        $"室性心动过速：血流动力学不稳定 (MAP {map:0}, CO {co:0.0})",
                        "同步电复律 100J；复律后胺碘酮 20mL(150mg) 静推",
                        AdviceSeverity.Critical);

                return new Advice(
                    $"室性心动过速：血流暂稳定 (HR {hr:0}, CO {co:0.0})",
                    "胺碘酮 20mL(150mg) 静推；无效改利多卡因 10mL(100mg)",
                    AdviceSeverity.Warning);
            }

            // ---------------- 2. Drug toxicity overrides ----------------
            if (lido > 5.0f)
                return new Advice(
                    $"利多卡因中枢毒性：血药浓度 {lido:0.0} mg/L（治疗窗 1.5-4.5）",
                    "立即停药；抽搐时咪达唑仑 2mL 静注，保持通气",
                    AdviceSeverity.Warning);

            // ---------------- 3. Rate problems ----------------
            if (hr > 0f && hr < 50f)
            {
                if (map < 65f)
                    return new Advice(
                        $"心动过缓伴低灌注：HR {hr:0}, MAP {map:0}",
                        ctx.AtropineAvailable
                            ? "阿托品 3mL 静注；无效改肾上腺素 2mL 静推"
                            : "肾上腺素 2mL 静推；准备起搏",
                        AdviceSeverity.Warning);

                return new Advice(
                    $"窦性心动过缓：HR {hr:0}，灌注尚可耐受",
                    ctx.AtropineAvailable ? "阿托品 3mL 静注（备而不用亦可观察）" : "观察为主，备肾上腺素",
                    AdviceSeverity.Caution);
            }

            // ---------------- 4. Perfusion ----------------
            if (map < 65f)
                return new Advice(
                    $"组织灌注不足：MAP {map:0} < 65 (HR {hr:0}, CO {co:0.0})",
                    BuildPressorAdvice(ctx),
                    AdviceSeverity.Warning);

            // ---------------- 5. Afterload crisis ----------------
            if (sbp > 180f || map > 140f)
                return new Advice(
                    $"高血压危象：SBP {sbp:0} / MAP {map:0}",
                    ctx.NitroprussideAvailable
                        ? "硝普钠 10mL 静推（半衰期 50s），5 分钟后复测血压"
                        : "停用所有升压药；镇静、镇痛、降温并复测血压",
                    AdviceSeverity.Warning);

            // ---------------- 6. Amiodarone load / QT ----------------
            if (amio > 2.5f)
                return new Advice(
                    $"胺碘酮蓄积：{amio:0.0} mg/L，QT 延展风险",
                    "暂停追加胺碘酮；监测 QTc 与心率，勿联用其他延长 QT 药",
                    AdviceSeverity.Caution);

            // ---------------- 7. Ischemia / ectopy ----------------
            if (s.HasRecentPvc && ctx.MyocardialIschemia > 0.35f)
                return new Advice(
                    $"室性早搏＋心肌缺血 {ctx.MyocardialIschemia * 100f:0}%",
                    "利多卡因 10mL(100mg) 静推；同时纠正缺氧与低血压",
                    AdviceSeverity.Caution);

            if (ctx.MyocardialIschemia > 0.60f)
                return new Advice(
                    $"透壁性心肌缺血 {ctx.MyocardialIschemia * 100f:0}%：ST 段抬高/压低",
                    "提高供氧、纠正贫血与低血压；避免过量肾上腺素加重耗氧",
                    AdviceSeverity.Caution);

            // ---------------- 8. Sinus tachycardia ----------------
            if (hr > 130f)
                return new Advice(
                    $"窦性心动过速：HR {hr:0}（每分输出 {co:0.0} L/min）",
                    "先纠病因（疼痛/低容/缺氧/发热）；MAP 偏低时优先补容",
                    AdviceSeverity.Caution);

            // ---------------- 9. Baseline ----------------
            return new Advice(
                $"窦性心律，灌注良好 (MAP {map:0}, CO {co:0.0} L/min, EF {ef:0.00})",
                "无需血管活性药物；维持容量、供氧与体温",
                AdviceSeverity.Normal);
        }

        /// <summary>
        /// Pressor choice must follow the installed drug set: the dose-staged dopamine liquid only
        /// exists in cardiac V1.1.0+, while vanilla epinephrine / vasopressin exist in both builds.
        /// </summary>
        private static string BuildPressorAdvice(in CardiacContext ctx)
        {
            if (ctx.DopamineAvailable)
                return ctx.VasopressinAvailable
                    ? "多巴胺 10mL 静推（β1 强心）；无效加抗利尿激素 10mL 收缩血管"
                    : "多巴胺 10mL 静推（β1 强心）；无效加肾上腺素 10mL";

            return ctx.VasopressinAvailable
                ? "肾上腺素 10mL 静推；无效加抗利尿激素 10mL 收缩血管"
                : "肾上腺素 10mL 静推；无效时快速补容并复测";
        }
    }
}
