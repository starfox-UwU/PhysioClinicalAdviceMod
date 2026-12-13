using System;

namespace PhysioAdviceCore
{
    /// <summary>Clinical urgency used to colour the advice bar.</summary>
    public enum AdviceSeverity : byte
    {
        Normal = 0,
        Caution = 1,
        Warning = 2,
        Critical = 3
    }

    /// <summary>
    /// One-line bedside impression ("what is happening right now") plus the recommended
    /// drug / instrument action, with mL dosing matched to each overhaul mod's pharmacokinetics.
    /// </summary>
    public readonly struct Advice
    {
        public readonly string Impression;
        public readonly string Action;
        public readonly AdviceSeverity Severity;

        public Advice(string impression, string action, AdviceSeverity severity)
        {
            Impression = impression ?? string.Empty;
            Action = action ?? string.Empty;
            Severity = severity;
        }

        public string ToDisplayString() => "情况: " + Impression + "   ▶ 建议: " + Action;
    }

    // ---------------------------------------------------------------------------------------
    // Plain mirror types. Numeric values are identical to the enums inside the overhaul mods,
    // so the plugin can copy a raw int out of the mod's telemetry struct and cast it here
    // without referencing those assemblies at compile time.
    // ---------------------------------------------------------------------------------------

    /// <summary>Mirrors CardiacSimCore.RhythmType.</summary>
    public enum CardiacRhythm : byte
    {
        NormalSinus = 0,
        SinusBradycardia = 1,
        SinusTachycardia = 2,
        VentricularTachycardia = 3,
        VentricularFibrillation = 4,
        Asystole = 5
    }

    /// <summary>Mirrors NeuroSimCore.EegPatternType.</summary>
    public enum EegPattern : byte
    {
        NormalAlphaBeta = 0,
        DrowsyTheta = 1,
        SlowDeltaEncephalopathy = 2,
        InterictalEpileptiformSpikes = 3,
        AbsenceSpikeAndWave3Hz = 4,
        GTCSTonicPolyspikes = 5,
        GTCSClonicSpikeBursts = 6,
        StatusEpilepticusContinuous = 7,
        PostictalSuppression = 8,
        IsoelectricFlatline = 9
    }

    /// <summary>Mirrors NeuroSimCore.SeizurePhase.</summary>
    public enum SeizurePhase : byte
    {
        None = 0,
        Aura = 1,
        Absence = 2,
        Tonic = 3,
        Clonic = 4,
        Postictal = 5,
        StatusCompensated = 6,
        StatusDecompensated = 7
    }

    /// <summary>Mirrors RespirationSimCore.AcidBaseStatus.</summary>
    public enum AcidBaseStatus : byte
    {
        Normal = 0,
        RespiratoryAcidosis = 1,
        RespiratoryAlkalosis = 2,
        MetabolicAcidosis = 3,
        MetabolicAlkalosis = 4,
        MixedAcidosis = 5,
        MixedAlkalosis = 6,
        CompensatedAcidBase = 7
    }

    /// <summary>Mirrors RespirationSimCore.PulmonaryFailureReason (flag values are identical).</summary>
    [Flags]
    public enum PulmonaryFailureReason : byte
    {
        None = 0,
        ThoraxDestroyed = 1 << 0,
        SevereHemothorax = 1 << 1,
        FatalPulmonaryEmbolism = 1 << 2,
        ExternalOverride = 1 << 3
    }
}
