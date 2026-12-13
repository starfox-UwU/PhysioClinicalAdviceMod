using System;

namespace PhysioAdviceCore
{
    /// <summary>Clinical urgency used to colour the advice bar / corner HUD.</summary>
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
    ///
    /// Tag    : 4-8 character label for the corner HUD (e.g. 心室颤动).
    /// Extras : additional *concurrently present* findings that must not be hidden by the primary
    ///          one (e.g. VF + lidocaine toxicity), joined by "，".
    /// </summary>
    public readonly struct Advice
    {
        public readonly string Tag;
        public readonly string Impression;
        public readonly string Action;
        public readonly AdviceSeverity Severity;
        public readonly string Extras;

        public Advice(string impression, string action, AdviceSeverity severity, string tag = "", string extras = "")
        {
            Impression = impression ?? string.Empty;
            Action = action ?? string.Empty;
            Severity = severity;
            Tag = tag ?? string.Empty;
            Extras = extras ?? string.Empty;
        }

        public bool HasExtras => Extras.Length > 0;

        public int ExtrasCount
        {
            get
            {
                if (Extras.Length == 0) return 0;
                int count = 1;
                foreach (char c in Extras)
                    if (c == '，') count++;
                return count;
            }
        }

        /// <summary>
        /// Compact two-line form for the narrow (420 px) arterial-pressure monitor window:
        /// tag + merged-finding count, then only the first clause of the action.
        /// </summary>
        public string ToCompactString()
        {
            string head = Tag.Length > 0 ? Tag : Impression;
            string line = "情况: " + head;
            if (HasExtras) line += " +" + ExtrasCount;
            return line + "\n建议: " + FirstClause(Action);
        }

        private static string FirstClause(string action)
        {
            if (string.IsNullOrEmpty(action)) return string.Empty;
            int index = action.IndexOf('；');
            if (index > 0) return action.Substring(0, index);
            index = action.IndexOf('，');
            if (index > 0) return action.Substring(0, index);
            return action;
        }

        /// <summary>Single rendered line (bar without concurrent findings, verifier output).</summary>
        public string ToDisplayString()
        {
            string line = "情况: " + Impression;
            if (HasExtras) line += "　·　合并: " + Extras;
            return line + "   ▶ 建议: " + Action;
        }

        /// <summary>Two rendered lines, used when concurrent findings exist.</summary>
        public string ToTwoLineString()
        {
            string line = "情况: " + Impression;
            if (HasExtras) line += "　·　合并: " + Extras;
            return line + "\n▶ 建议: " + Action;
        }

        public Advice WithExtras(string? extras) => new Advice(Impression, Action, Severity, Tag, extras);

        public Advice WithTag(string? tag) => new Advice(Impression, Action, Severity, tag, Extras);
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
