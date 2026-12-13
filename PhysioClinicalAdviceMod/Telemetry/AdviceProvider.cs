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

        public static bool TryEvaluate(PanelKind kind, Body body, out Advice advice)
        {
            advice = default;
            if (body == null) return false;

            switch (kind)
            {
                case PanelKind.Cardiac:
                {
                    if (!_cardiacResolved)
                    {
                        _cardiac = CardiacTelemetryReader.TryCreate();
                        _cardiacResolved = true;
                    }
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
                    if (!_neuroResolved)
                    {
                        _neuro = NeuroTelemetryReader.TryCreate();
                        _neuroResolved = true;
                    }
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
                    if (!_respirationResolved)
                    {
                        _respiration = RespirationTelemetryReader.TryCreate();
                        _respirationResolved = true;
                    }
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

        /// <summary>Cross-mod triage: respiration advice defers to a stopped heart.</summary>
        private static bool IsCardiacArrest(Body body)
        {
            if (!_cardiacResolved)
            {
                _cardiac = CardiacTelemetryReader.TryCreate();
                _cardiacResolved = true;
            }
            if (_cardiac == null) return false;
            if (!_cardiac.TryRead(body, out CardiacState state, out _)) return false;

            return state.Rhythm == CardiacRhythm.VentricularFibrillation
                || state.Rhythm == CardiacRhythm.Asystole;
        }
    }
}
