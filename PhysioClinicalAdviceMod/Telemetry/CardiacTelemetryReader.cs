using System;
using System.Reflection;
using HarmonyLib;
using PhysioAdviceCore;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Reads RealisticCardiacEcgMod's per-body telemetry (CardiacSimCore.CardiacTelemetrySnapshot)
    /// through reflection so this add-on keeps zero compile-time dependency on that mod.
    /// </summary>
    internal sealed class CardiacTelemetryReader
    {
        private readonly MethodInfo _getOrCreate;
        private readonly FieldInfo _lastSnapshot;
        private readonly FieldInfo? _ischemia;
        private readonly FieldInfo? _rhythm;
        private readonly FieldInfo? _hr;
        private readonly FieldInfo? _sbp;
        private readonly FieldInfo? _dbp;
        private readonly FieldInfo? _map;
        private readonly FieldInfo? _co;
        private readonly FieldInfo? _ef;
        private readonly FieldInfo? _amio;
        private readonly FieldInfo? _lido;
        private readonly FieldInfo? _pvc;

        private CardiacTelemetryReader(
            MethodInfo getOrCreate,
            FieldInfo lastSnapshot,
            FieldInfo? ischemia,
            FieldInfo? rhythm,
            FieldInfo? hr,
            FieldInfo? sbp,
            FieldInfo? dbp,
            FieldInfo? map,
            FieldInfo? co,
            FieldInfo? ef,
            FieldInfo? amio,
            FieldInfo? lido,
            FieldInfo? pvc)
        {
            _getOrCreate = getOrCreate;
            _lastSnapshot = lastSnapshot;
            _ischemia = ischemia;
            _rhythm = rhythm;
            _hr = hr;
            _sbp = sbp;
            _dbp = dbp;
            _map = map;
            _co = co;
            _ef = ef;
            _amio = amio;
            _lido = lido;
            _pvc = pvc;
        }

        public static CardiacTelemetryReader? TryCreate()
        {
            try
            {
                Type? managerType = AccessTools.TypeByName("RealisticEcgMod.CardiacModManager");
                Type? controllerType = AccessTools.TypeByName("RealisticEcgMod.BodyCardiacController");
                Type? snapshotType = AccessTools.TypeByName("CardiacSimCore.CardiacTelemetrySnapshot");
                if (managerType == null || controllerType == null || snapshotType == null) return null;

                MethodInfo? getOrCreate = AccessTools.Method(managerType, "GetOrCreate", new[] { typeof(Body) });
                FieldInfo? lastSnapshot = AccessTools.Field(controllerType, "LastSnapshot");
                if (getOrCreate == null || lastSnapshot == null) return null;

                return new CardiacTelemetryReader(
                    getOrCreate,
                    lastSnapshot,
                    AccessTools.Field(controllerType, "MyocardialIschemiaLevel"),
                    AccessTools.Field(snapshotType, "Rhythm"),
                    AccessTools.Field(snapshotType, "HeartRateBpm"),
                    AccessTools.Field(snapshotType, "SystolicBp5s"),
                    AccessTools.Field(snapshotType, "DiastolicBp5s"),
                    AccessTools.Field(snapshotType, "MeanArterialPressure5s"),
                    AccessTools.Field(snapshotType, "LeftVentricularCardiacOutputLpm"),
                    AccessTools.Field(snapshotType, "LeftVentricularEjectionFraction"),
                    AccessTools.Field(snapshotType, "AmiodaroneConcentration"),
                    AccessTools.Field(snapshotType, "LidocaineConcentration"),
                    AccessTools.Field(snapshotType, "HasRecentPvc"));
            }
            catch
            {
                return null;
            }
        }

        public bool TryRead(Body body, out CardiacState state, out float ischemia)
        {
            state = default;
            ischemia = 0f;
            if (body == null) return false;

            try
            {
                object? controller = _getOrCreate.Invoke(null, new object[] { body });
                if (controller == null) return false;

                object? snapshot = _lastSnapshot.GetValue(controller);
                if (snapshot == null) return false;

                state = new CardiacState
                {
                    Rhythm = (CardiacRhythm)TelemetryRead.I(snapshot, _rhythm),
                    HeartRateBpm = TelemetryRead.F(snapshot, _hr),
                    SystolicBp = TelemetryRead.F(snapshot, _sbp),
                    DiastolicBp = TelemetryRead.F(snapshot, _dbp),
                    MeanArterialPressure = TelemetryRead.F(snapshot, _map),
                    CardiacOutputLpm = TelemetryRead.F(snapshot, _co),
                    EjectionFraction = TelemetryRead.F(snapshot, _ef),
                    AmiodaroneMgL = TelemetryRead.F(snapshot, _amio),
                    LidocaineMgL = TelemetryRead.F(snapshot, _lido),
                    HasRecentPvc = TelemetryRead.B(snapshot, _pvc)
                };
                ischemia = TelemetryRead.F(controller, _ischemia);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
