using System;
using System.Reflection;
using HarmonyLib;
using PhysioAdviceCore;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Reads NeurologyOverhaulMod's NeuroTelemetrySnapshot through reflection
    /// (NeuroModManager.GetOrCreate(body).Sim.LastTelemetry).
    /// </summary>
    internal sealed class NeuroTelemetryReader
    {
        private readonly MethodInfo _getOrCreate;
        private readonly FieldInfo? _sim;
        private readonly FieldInfo? _lastTelemetry;
        private readonly FieldInfo? _pattern;
        private readonly FieldInfo? _phase;
        private readonly FieldInfo? _phaseElapsed;
        private readonly FieldInfo? _statusDuration;
        private readonly FieldInfo? _excitability;
        private readonly FieldInfo? _threshold;
        private readonly FieldInfo? _kindling;
        private readonly FieldInfo? _bzdWithdrawal;
        private readonly FieldInfo? _bzdAdaptation;
        private readonly FieldInfo? _lidocaine;

        private NeuroTelemetryReader(
            MethodInfo getOrCreate,
            FieldInfo? sim,
            FieldInfo? lastTelemetry,
            FieldInfo? pattern,
            FieldInfo? phase,
            FieldInfo? phaseElapsed,
            FieldInfo? statusDuration,
            FieldInfo? excitability,
            FieldInfo? threshold,
            FieldInfo? kindling,
            FieldInfo? bzdWithdrawal,
            FieldInfo? bzdAdaptation,
            FieldInfo? lidocaine)
        {
            _getOrCreate = getOrCreate;
            _sim = sim;
            _lastTelemetry = lastTelemetry;
            _pattern = pattern;
            _phase = phase;
            _phaseElapsed = phaseElapsed;
            _statusDuration = statusDuration;
            _excitability = excitability;
            _threshold = threshold;
            _kindling = kindling;
            _bzdWithdrawal = bzdWithdrawal;
            _bzdAdaptation = bzdAdaptation;
            _lidocaine = lidocaine;
        }

        public static NeuroTelemetryReader? TryCreate()
        {
            try
            {
                Type? managerType = AccessTools.TypeByName("NeuroOverhaulMod.NeuroModManager");
                Type? controllerType = AccessTools.TypeByName("NeuroOverhaulMod.BodyNeuroController");
                Type? simulatorType = AccessTools.TypeByName("NeuroSimCore.NeuroSimulator");
                Type? snapshotType = AccessTools.TypeByName("NeuroSimCore.NeuroTelemetrySnapshot");
                if (managerType == null || controllerType == null || simulatorType == null || snapshotType == null)
                    return null;

                MethodInfo? getOrCreate = AccessTools.Method(managerType, "GetOrCreate", new[] { typeof(Body) });
                if (getOrCreate == null) return null;

                return new NeuroTelemetryReader(
                    getOrCreate,
                    AccessTools.Field(controllerType, "Sim"),
                    AccessTools.Field(simulatorType, "LastTelemetry"),
                    AccessTools.Field(snapshotType, "EegPattern"),
                    AccessTools.Field(snapshotType, "Phase"),
                    AccessTools.Field(snapshotType, "PhaseElapsedSec"),
                    AccessTools.Field(snapshotType, "TotalStatusDurationSec"),
                    AccessTools.Field(snapshotType, "CorticalExcitability"),
                    AccessTools.Field(snapshotType, "SeizureThreshold"),
                    AccessTools.Field(snapshotType, "KindlingFactor"),
                    AccessTools.Field(snapshotType, "BzdWithdrawalSeverity"),
                    AccessTools.Field(snapshotType, "BzdAdaptation"),
                    AccessTools.Field(snapshotType, "LidocaineTotalConc"));
            }
            catch
            {
                return null;
            }
        }

        public bool TryRead(Body body, out NeuroState state)
        {
            state = default;
            if (body == null) return false;

            try
            {
                object? controller = _getOrCreate.Invoke(null, new object[] { body });
                if (controller == null) return false;

                object? simulator = _sim?.GetValue(controller);
                if (simulator == null) return false;

                object? snapshot = _lastTelemetry?.GetValue(simulator);
                if (snapshot == null) return false;

                state = new NeuroState
                {
                    Pattern = (EegPattern)TelemetryRead.I(snapshot, _pattern),
                    Phase = (SeizurePhase)TelemetryRead.I(snapshot, _phase),
                    PhaseElapsedSec = TelemetryRead.F(snapshot, _phaseElapsed),
                    TotalStatusDurationSec = TelemetryRead.F(snapshot, _statusDuration),
                    CorticalExcitability = TelemetryRead.F(snapshot, _excitability),
                    SeizureThreshold = TelemetryRead.F(snapshot, _threshold),
                    KindlingFactor = TelemetryRead.F(snapshot, _kindling),
                    BzdWithdrawalSeverity = TelemetryRead.F(snapshot, _bzdWithdrawal),
                    BzdAdaptation = TelemetryRead.F(snapshot, _bzdAdaptation),
                    LidocaineMgL = TelemetryRead.F(snapshot, _lidocaine)
                };
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
