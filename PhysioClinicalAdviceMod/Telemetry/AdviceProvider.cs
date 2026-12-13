using PhysioAdviceCore;

namespace PhysioClinicalAdvice
{
    /// <summary>Picks the right advisor for a panel and feeds it freshly reflected telemetry.</summary>
    internal static class AdviceProvider
    {
        private static CardiacTelemetryReader? _cardiac;
        private static NeuroTelemetryReader? _neuro;
        private static RespirationTelemetryReader? _respiration;
        private static bool _cardiacResolved;
        private static bool _neuroResolved;
        private static bool _respirationResolved;

        /// <summary>True when the matching overhaul mod is installed and its telemetry is readable.</summary>
        public static bool HasSystem(PanelKind kind)
        {
            switch (kind)
            {
                case PanelKind.Cardiac:
                    EnsureCardiac();
                    return _cardiac != null;
                case PanelKind.Neuro:
                    EnsureNeuro();
                    return _neuro != null;
                case PanelKind.Respiration:
                    EnsureRespiration();
                    return _respiration != null;
                default:
                    return false;
            }
        }

        public static bool TryEvaluate(PanelKind kind, Body body, out Advice advice)
        {
            advice = default;
            if (body == null) return false;

            switch (kind)
            {
                case PanelKind.Cardiac:
                {
                    EnsureCardiac();
                    if (_cardiac == null || !_cardiac.TryRead(body, out CardiacState state, out float ischemia))
                        return false;

                    var ctx = new CardiacContext
                    {
                        Alive = body.alive,
                        // Atropine exists in every NeurologyOverhaulMod build (it registers the
                        // "atropine" liquid); fall back to the plugin GUID when the registry is unreadable.
                        AtropineAvailable = DrugAvailability.Has("atropine")
                                            || AdvicePlugin.IsPluginLoaded(AdvicePlugin.NeuroModGuid),
                        // Cardiac V1.1.0+ only; V1.0.0 has no dose-staged dopamine liquid.
                        DopamineAvailable = DrugAvailability.Has("dopamine"),
                        NitroprussideAvailable = DrugAvailability.Has("sodiumnitroprusside"),
                        VasopressinAvailable = DrugAvailability.Has("vasopressin"),
                        MyocardialIschemia = ischemia
                    };
                    advice = CardiacAdvice.Evaluate(in state, in ctx);
                    return true;
                }

                case PanelKind.Neuro:
                {
                    EnsureNeuro();
                    if (_neuro == null || !_neuro.TryRead(body, out NeuroState state))
                        return false;

                    var ctx = new NeuroContext
                    {
                        Alive = body.alive,
                        Conscious = body.conscious,
                        BrainHealth = body.brainHealth
                    };
                    advice = NeuroAdvice.Evaluate(in state, in ctx);
                    return true;
                }

                case PanelKind.Respiration:
                {
                    EnsureRespiration();
                    if (_respiration == null || !_respiration.TryRead(body, out RespState state))
                        return false;

                    var ctx = new RespContext
                    {
                        Alive = body.alive,
                        CardiacArrest = IsCardiacArrest(body)
                    };
                    advice = RespirationAdvice.Evaluate(in state, in ctx);
                    return true;
                }
            }

            return false;
        }

        private static void EnsureCardiac()
        {
            if (_cardiacResolved) return;
            _cardiac = CardiacTelemetryReader.TryCreate();
            _cardiacResolved = true;
        }

        private static void EnsureNeuro()
        {
            if (_neuroResolved) return;
            _neuro = NeuroTelemetryReader.TryCreate();
            _neuroResolved = true;
        }

        private static void EnsureRespiration()
        {
            if (_respirationResolved) return;
            _respiration = RespirationTelemetryReader.TryCreate();
            _respirationResolved = true;
        }

        /// <summary>Cross-mod triage: respiration advice defers to a stopped heart.</summary>
        private static bool IsCardiacArrest(Body body)
        {
            EnsureCardiac();
            if (_cardiac == null) return false;
            if (!_cardiac.TryRead(body, out CardiacState state, out _)) return false;

            return state.Rhythm == CardiacRhythm.VentricularFibrillation
                || state.Rhythm == CardiacRhythm.Asystole;
        }
    }
}
