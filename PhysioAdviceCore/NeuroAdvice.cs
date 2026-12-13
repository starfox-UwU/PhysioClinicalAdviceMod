using System;
using System.Collections.Generic;

namespace PhysioAdviceCore
{
    /// <summary>Snapshot of NeuroOverhaulMod's NeuroTelemetrySnapshot, flattened to plain values.</summary>
    public struct NeuroState
    {
        public EegPattern Pattern;
        public SeizurePhase Phase;
        public float PhaseElapsedSec;
        public float TotalStatusDurationSec;
        public float CorticalExcitability;
        public float SeizureThreshold;
        public float KindlingFactor;
        public float BzdWithdrawalSeverity;
        public float BzdAdaptation;
        public float LidocaineMgL;
    }

    public struct NeuroContext
    {
        public bool Alive;
        public bool Conscious;
        public float BrainHealth;

        public static NeuroContext Default => new NeuroContext
        {
            Alive = true,
            Conscious = true,
            BrainHealth = 100f
        };
    }

    /// <summary>
    /// EEG-ordered bedside decision support:
    /// toxicity -> BZD withdrawal -> ictal -> interictal -> encephalopathy -> baseline.
    /// Concurrent findings (toxicity, withdrawal, pre-ictal excitability) are appended to Extras.
    /// </summary>
    public static class NeuroAdvice
    {
        public static Advice Evaluate(in NeuroState s, in NeuroContext ctx)
        {
            Advice primary = EvaluatePrimary(s, ctx);
            string extras = BuildExtras(s, primary.Tag);
            return extras.Length > 0 ? primary.WithExtras(extras) : primary;
        }

        private static Advice EvaluatePrimary(in NeuroState s, in NeuroContext ctx)
        {
            if (!ctx.Alive)
                return new Advice("无生命体征", "停止给药，记录死亡时间", AdviceSeverity.Critical, "无生命体征");

            // ---------------- 1. Lidocaine CNS toxicity ----------------
            if (s.LidocaineMgL > 5.0f)
                return new Advice(
                    $"利多卡因中枢毒性：{s.LidocaineMgL:0.0} mg/L（治疗窗 1.5-4.5）",
                    "立即停药；抽搐时咪达唑仑 2mL 静注，保持通气",
                    AdviceSeverity.Warning, "利多卡因中毒");

            // ---------------- 2. Ictal patterns (status epilepticus outranks withdrawal) ----------------
            if (s.Pattern == EegPattern.StatusEpilepticusContinuous)
                return new Advice(
                    $"癫痫持续状态：已持续 {s.TotalStatusDurationSec / 60f:0.0} min，皮层兴奋 {s.CorticalExcitability:0}/阈值 {s.SeizureThreshold:0}",
                    "一线咪达唑仑 4mL 静注；2 min 无效加左乙拉西坦 5mL",
                    AdviceSeverity.Critical, "癫痫持续状态");

            if (s.Pattern == EegPattern.GTCSTonicPolyspikes || s.Pattern == EegPattern.GTCSClonicSpikeBursts)
                return new Advice(
                    $"全面性强直-阵挛发作：{(s.Phase == SeizurePhase.Tonic ? "强直期" : "阵挛期")} {s.PhaseElapsedSec:0}s",
                    "咪达唑仑 3mL 静注止惊；侧卧防误吸与舌咬伤",
                    AdviceSeverity.Critical, "全面性强直-阵挛");

            if (s.Pattern == EegPattern.AbsenceSpikeAndWave3Hz)
                return new Advice(
                    "失神发作：3Hz 棘慢复合波，意识短暂中断",
                    "氯硝西泮 3mL 口服；避免卡马西平（可加重失神）",
                    AdviceSeverity.Warning, "失神发作");

            // ---------------- 3. Benzodiazepine withdrawal ----------------
            if (s.BzdWithdrawalSeverity > 0.40f)
                return new Advice(
                    $"苯二氮平戒断：严重度 {s.BzdWithdrawalSeverity * 100f:0}%，受体已适应 {s.BzdAdaptation:0.00}",
                    "氯硝西泮 3mL 口服桥接（长效），切勿骤停短效咪达唑仑",
                    AdviceSeverity.Warning, "苯二氮平戒断");

            // ---------------- 4. Remaining / interictal / encephalopathy patterns ----------------
            switch (s.Pattern)
            {
                case EegPattern.InterictalEpileptiformSpikes:
                    return new Advice(
                        $"发作间期棘波：皮层兴奋 {s.CorticalExcitability:0}，阈值 {s.SeizureThreshold:0}（点燃 {s.KindlingFactor:0.0}×）",
                        "维持左乙拉西坦 5mL 口服；纠正缺氧、低钠与睡眠剥夺",
                        AdviceSeverity.Caution, "发作间期棘波");

                case EegPattern.PostictalSuppression:
                    return new Advice(
                        "发作后抑制：脑电广泛低平，神经元能量耗竭",
                        "无需再给抗癫痫药；供氧、侧卧监护，等待自行恢复",
                        AdviceSeverity.Caution, "发作后抑制");

                case EegPattern.IsoelectricFlatline:
                    return new Advice(
                        "脑电等电位：皮层电活动消失（脑灌注/供氧衰竭）",
                        "非神经科用药——立即查血压、血氧、体温与血糖",
                        AdviceSeverity.Critical, "脑电等电位");

                case EegPattern.SlowDeltaEncephalopathy:
                    return new Advice(
                        $"弥漫性慢波脑病：δ 活动占优，脑健康 {ctx.BrainHealth:0}%",
                        "纠因：缺氧/低钠/感染/药物；美可巴林 5mL 口服辅助修复",
                        AdviceSeverity.Caution, "弥漫性慢波");

                case EegPattern.DrowsyTheta:
                    return new Advice(
                        $"嗜睡 θ 节律：觉醒度下降 ({(ctx.Conscious ? "有意识" : "无意识")})",
                        "无需给药；排查镇静药过量与颅内压升高",
                        AdviceSeverity.Normal, "嗜睡 θ");
            }

            // ---------------- 5. Baseline ----------------
            return new Advice(
                $"脑电正常：α/β 节律，兴奋 {s.CorticalExcitability:0} 远低于阈值 {s.SeizureThreshold:0}",
                "无需神经科用药；维持血氧、血压与体温",
                AdviceSeverity.Normal, "脑电正常");
        }

        private static string BuildExtras(in NeuroState s, string tag)
        {
            var parts = new List<string>(3);

            if (s.LidocaineMgL > 5.0f && tag != "利多卡因中毒")
                parts.Add($"利多卡因中毒 {s.LidocaineMgL:0.0}mg/L");

            if (s.BzdWithdrawalSeverity > 0.40f && tag != "苯二氮平戒断")
                parts.Add($"BZD 戒断 {s.BzdWithdrawalSeverity * 100f:0}%");

            // Pre-ictal state worth flagging next to a non-seizure primary finding.
            if (!IsIctalTag(tag) && s.SeizureThreshold > 1f && s.CorticalExcitability > s.SeizureThreshold * 0.90f)
                parts.Add($"兴奋 {s.CorticalExcitability:0}/阈值 {s.SeizureThreshold:0}");

            return string.Join("，", parts);
        }

        private static bool IsIctalTag(string tag)
        {
            return tag == "癫痫持续状态"
                || tag == "全面性强直-阵挛"
                || tag == "失神发作"
                || tag == "发作后抑制"
                || tag == "发作间期棘波"   // its impression already carries 兴奋/阈值
                || tag == "无生命体征";
        }
    }
}
