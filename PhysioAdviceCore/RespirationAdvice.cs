using System;
using System.Collections.Generic;

namespace PhysioAdviceCore
{
    /// <summary>Snapshot of RealisticRespirationMod's RespirationTelemetrySnapshot, flattened.</summary>
    public struct RespState
    {
        public float PaO2MmHg;
        public float PaCO2MmHg;
        public float BloodPh;
        public float BicarbonateMmolL;
        public float BaseExcessMmolL;
        public float SpO2Percent;
        public float MedullaryExcitability;
        public float MedullaryTargetRpm;
        public float ActualRpm;
        public float AlveolarVentilationEff;
        public float OpiateSuppressionFactor;
        public float BzdSuppressionFactor;
        public float NikethamideConc;
        public PulmonaryFailureReason FailureReason;
        public AcidBaseStatus AcidBase;
    }

    public struct RespContext
    {
        public bool Alive;
        /// <summary>True when the cardiac mod reports VF/asystole (cross-mod triage).</summary>
        public bool CardiacArrest;

        public static RespContext Default => new RespContext
        {
            Alive = true,
            CardiacArrest = false
        };
    }

    /// <summary>
    /// ABG-ordered bedside decision support:
    /// arrest -> mechanical pump failure -> oxygenation -> central depression -> toxicity -> acid-base.
    /// Concurrent gas-exchange problems are appended to Extras.
    /// </summary>
    public static class RespirationAdvice
    {
        public static string GetFailureReasonDisplayName(PulmonaryFailureReason reason)
        {
            if (reason == PulmonaryFailureReason.None) return "无";
            string text = "";
            if ((reason & PulmonaryFailureReason.ThoraxDestroyed) != 0) text += "胸廓/肺实质毁损 ";
            if ((reason & PulmonaryFailureReason.SevereHemothorax) != 0) text += "重度血胸压陷 ";
            if ((reason & PulmonaryFailureReason.FatalPulmonaryEmbolism) != 0) text += "致命肺栓塞梗死 ";
            if ((reason & PulmonaryFailureReason.ExternalOverride) != 0) text += "外源性肺衰竭 ";
            return text.Trim();
        }

        public static string GetAcidBaseDisplayName(AcidBaseStatus status) => status switch
        {
            AcidBaseStatus.RespiratoryAcidosis => "呼吸性酸中毒",
            AcidBaseStatus.RespiratoryAlkalosis => "呼吸性碱中毒",
            AcidBaseStatus.MetabolicAcidosis => "代谢性酸中毒",
            AcidBaseStatus.MetabolicAlkalosis => "代谢性碱中毒",
            AcidBaseStatus.MixedAcidosis => "混合性酸中毒",
            AcidBaseStatus.MixedAlkalosis => "混合性碱中毒",
            AcidBaseStatus.CompensatedAcidBase => "代偿期酸碱偏移",
            _ => "酸碱平衡正常"
        };

        public static Advice Evaluate(in RespState s, in RespContext ctx)
        {
            Advice primary = EvaluatePrimary(s, ctx);
            string extras = BuildExtras(s, ctx, primary.Tag);
            return extras.Length > 0 ? primary.WithExtras(extras) : primary;
        }

        private static Advice EvaluatePrimary(in RespState s, in RespContext ctx)
        {
            if (!ctx.Alive)
                return new Advice("无生命体征", "停止给药，记录死亡时间", AdviceSeverity.Critical, "无生命体征");

            // ---------------- 1. No perfusion -> gas exchange is meaningless ----------------
            if (ctx.CardiacArrest)
                return new Advice(
                    $"循环骤停：肺已无血流灌注 (PaO2 {s.PaO2MmHg:0}, PaCO2 {s.PaCO2MmHg:0})",
                    "先 CPR/除颤恢复循环；此时呼吸兴奋剂无效",
                    AdviceSeverity.Critical, "循环骤停");

            // ---------------- 2. Mechanical pump failure ----------------
            if (s.FailureReason != PulmonaryFailureReason.None)
                return new Advice(
                    $"肺衰竭：{GetFailureReasonDisplayName(s.FailureReason)}（通气效率 {s.AlveolarVentilationEff * 100f:0}%）",
                    "机械性障碍——胸腔穿刺/胸腔引流，药物无效",
                    AdviceSeverity.Critical, "肺衰竭");

            // ---------------- 3. Oxygenation ----------------
            if (s.PaO2MmHg < 55f)
                return new Advice(
                    $"重度低氧血症：PaO2 {s.PaO2MmHg:0} mmHg (SpO2 {s.SpO2Percent:0}%)",
                    "提高吸入氧浓度；排查张力性气胸/肺栓塞/肺不张",
                    AdviceSeverity.Critical, "重度低氧血症");

            // ---------------- 4. Central respiratory depression ----------------
            if (s.OpiateSuppressionFactor > 0.35f)
                return new Advice(
                    $"阿片抑制呼吸中枢：{s.OpiateSuppressionFactor * 100f:0}%（实际 {s.ActualRpm:0.0}/min）",
                    "纳洛酮 10mL 静注拮抗；必要时辅助通气",
                    AdviceSeverity.Warning, "阿片抑制");

            if (s.BzdSuppressionFactor > 0.30f)
                return new Advice(
                    $"镇静药抑制呼吸：{s.BzdSuppressionFactor * 100f:0}%（实际 {s.ActualRpm:0.0}/min）",
                    "停用/减量镇静药——无特效拮抗剂，必要时辅助通气",
                    AdviceSeverity.Warning, "镇静药抑制");

            // ---------------- 5. Drug toxicity ----------------
            if (s.NikethamideConc > 1.55f)
                return new Advice(
                    $"尼可刹米过量：{s.NikethamideConc:0.00}（治疗窗上限 1.55）",
                    "立即停药；警惕肌颤、抽搐与过度通气",
                    AdviceSeverity.Warning, "尼可刹米过量");

            // ---------------- 6. Severe acidemia (bicarbonate territory) ----------------
            if (s.BloodPh < 7.20f)
                return new Advice(
                    $"重度酸血症：pH {s.BloodPh:0.00}，HCO3- {s.BicarbonateMmolL:0} mmol/L",
                    "碳酸氢钠 15mL 静注；必须先保证通气，否则 CO2 蓄积",
                    AdviceSeverity.Critical, "重度酸血症");

            // ---------------- 7. Acid-base pattern ----------------
            switch (s.AcidBase)
            {
                case AcidBaseStatus.RespiratoryAcidosis:
                    return new Advice(
                        $"呼吸性酸中毒：PaCO2 {s.PaCO2MmHg:0} mmHg（CO2 潴留，pH {s.BloodPh:0.00}）",
                        "尼可刹米 4mL 静注兴奋延髓；无效则机械通气",
                        AdviceSeverity.Warning, "呼吸性酸中毒");

                case AcidBaseStatus.MetabolicAcidosis:
                    if (s.BicarbonateMmolL < 16f)
                        return new Advice(
                            $"代谢性酸中毒：HCO3- {s.BicarbonateMmolL:0} mmol/L，BE {s.BaseExcessMmolL:+0.0;-0.0;0.0}",
                            "碳酸氢钠 15mL 静注；同时纠因（休克/酮症/肾衰）",
                            AdviceSeverity.Warning, "代谢性酸中毒");
                    return new Advice(
                        $"轻度代谢性酸中毒：HCO3- {s.BicarbonateMmolL:0} mmol/L，pH {s.BloodPh:0.00}",
                        "暂不补碱；补液与纠因观察即可",
                        AdviceSeverity.Caution, "代谢性酸中毒");

                case AcidBaseStatus.MixedAcidosis:
                    return new Advice(
                        $"混合性酸中毒：pH {s.BloodPh:0.00}，PaCO2 {s.PaCO2MmHg:0} + HCO3- {s.BicarbonateMmolL:0}",
                        "先通气管（尼可刹米 4mL），再小量碳酸氢钠 10mL",
                        AdviceSeverity.Warning, "混合性酸中毒");

                case AcidBaseStatus.RespiratoryAlkalosis:
                    return new Advice(
                        $"呼吸性碱中毒：PaCO2 {s.PaCO2MmHg:0} mmHg（过度通气，实际 {s.ActualRpm:0.0}/min）",
                        "无需用药；镇痛镇静减慢呼吸，纠正缺氧诱因",
                        AdviceSeverity.Caution, "呼吸性碱中毒");

                case AcidBaseStatus.MetabolicAlkalosis:
                    return new Advice(
                        $"代谢性碱中毒：HCO3- {s.BicarbonateMmolL:0} mmol/L，pH {s.BloodPh:0.00}",
                        "停用排钾/碱性药物；补液（生理盐水）即可",
                        AdviceSeverity.Caution, "代谢性碱中毒");

                case AcidBaseStatus.MixedAlkalosis:
                    return new Advice(
                        $"混合性碱中毒：pH {s.BloodPh:0.00}，PaCO2 {s.PaCO2MmHg:0} + HCO3- {s.BicarbonateMmolL:0}",
                        "无需特殊药物；纠正过度通气与呕吐/低钾病因",
                        AdviceSeverity.Caution, "混合性碱中毒");

                case AcidBaseStatus.CompensatedAcidBase:
                    return new Advice(
                        $"代偿期酸碱偏移：pH {s.BloodPh:0.00}（PaCO2 {s.PaCO2MmHg:0} / HCO3- {s.BicarbonateMmolL:0}）",
                        "针对原发病因处理，不必强行补碱/酸化",
                        AdviceSeverity.Caution, "代偿期酸碱偏移");
            }

            // ---------------- 8. Ventilation drive sanity checks ----------------
            if (s.MedullaryExcitability < 0.55f)
                return new Advice(
                    $"延髓呼吸中枢抑制：兴奋度 {s.MedullaryExcitability * 100f:0}%（目标 {s.MedullaryTargetRpm:0.0}/min，实际 {s.ActualRpm:0.0}/min）",
                    "尼可刹米 4mL 静注；排查阿片/镇静/颅内压升高",
                    AdviceSeverity.Warning, "延髓抑制");

            if (s.PaCO2MmHg > 50f)
                return new Advice(
                    $"通气不足：PaCO2 {s.PaCO2MmHg:0} mmHg（通气效率 {s.AlveolarVentilationEff * 100f:0}%）",
                    "尼可刹米 4mL 静注；必要时机械通气",
                    AdviceSeverity.Caution, "通气不足");

            // ---------------- 9. Baseline ----------------
            return new Advice(
                $"{GetAcidBaseDisplayName(s.AcidBase)}：pH {s.BloodPh:0.00}, PaO2 {s.PaO2MmHg:0}, PaCO2 {s.PaCO2MmHg:0}",
                "无需气血药物；维持气道通畅与吸入氧浓度",
                AdviceSeverity.Normal, "呼吸正常");
        }

        private static string BuildExtras(in RespState s, in RespContext ctx, string tag)
        {
            var parts = new List<string>(4);

            if (s.FailureReason != PulmonaryFailureReason.None && tag != "肺衰竭")
                parts.Add("肺衰竭");

            if (s.BloodPh < 7.20f && tag != "重度酸血症")
                parts.Add($"pH {s.BloodPh:0.00}");

            if (!ctx.CardiacArrest && s.PaO2MmHg > 0f && s.PaO2MmHg < 60f && tag != "重度低氧血症")
                parts.Add($"PaO2 {s.PaO2MmHg:0} 低氧");

            if (s.PaCO2MmHg > 50f && tag != "呼吸性酸中毒" && tag != "重度酸血症")
                parts.Add($"PaCO2 {s.PaCO2MmHg:0} 潴留");

            if (s.OpiateSuppressionFactor > 0.35f && tag != "阿片抑制")
                parts.Add("阿片抑制");

            return string.Join("，", parts);
        }
    }
}
