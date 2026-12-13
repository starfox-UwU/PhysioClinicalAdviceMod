using System;
using System.Reflection;
using PhysioAdviceCore;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Reads RealisticCardiacEcgMod's per-body telemetry (CardiacSimCore.CardiacTelemetrySnapshot)
    /// through reflection so this add-on keeps zero compile-time dependency on that mod.
    ///
    /// Version tolerance: the 1.0.x releases have no arterial-pressure telemetry
    /// (SystolicBp5s / DiastolicBp5s / MeanArterialPressure5s arrived with 1.1.0), so when those
    /// fields are absent the values are reconstructed from the vanilla Body.bloodPressure that the
    /// cardiac mod itself drives. That keeps the advice identical in meaning on old and new builds.
    /// </summary>
    internal sealed class CardiacTelemetryReader
    {
        private static bool _fallbackLogged;

        private readonly MethodInfo? _getOrCreate;
        private readonly FieldInfo? _lastSnapshot;
        private readonly FieldInfo? _worker;
        private readonly MethodInfo? _getTelemetrySnapshot;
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
            FieldInfo? lastSnapshot,
            FieldInfo? worker,
            MethodInfo? getTelemetrySnapshot,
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
            _worker = worker;
            _getTelemetrySnapshot = getTelemetrySnapshot;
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
                Type? managerType = Reflect.TypeByName("RealisticEcgMod.CardiacModManager");
                Type? controllerType = Reflect.TypeByName("RealisticEcgMod.BodyCardiacController");
                Type? snapshotType = Reflect.TypeByName("CardiacSimCore.CardiacTelemetrySnapshot");
                if (managerType == null || controllerType == null || snapshotType == null) return null;

                MethodInfo? getOrCreate = Reflect.Method(managerType, "GetOrCreate", new[] { typeof(Body) });
                if (getOrCreate == null) return null;

                FieldInfo? lastSnapshot = Reflect.Field(controllerType, "LastSnapshot");
                FieldInfo? worker = Reflect.Field(controllerType, "Worker");
                Type? workerType = Reflect.TypeByName("CardiacSimCore.CardiacWorkerRunner");
                MethodInfo? getTelemetry = Reflect.Method(workerType, "GetTelemetrySnapshot", Type.EmptyTypes);
                if (lastSnapshot == null && worker == null) return null;

                var reader = new CardiacTelemetryReader(
                    getOrCreate,
                    lastSnapshot,
                    worker,
                    getTelemetry,
                    Reflect.Field(controllerType, "MyocardialIschemiaLevel"),
                    Reflect.Field(snapshotType, "Rhythm"),
                    Reflect.Field(snapshotType, "HeartRateBpm"),
                    Reflect.Field(snapshotType, "SystolicBp5s"),
                    Reflect.Field(snapshotType, "DiastolicBp5s"),
                    Reflect.Field(snapshotType, "MeanArterialPressure5s"),
                    Reflect.Field(snapshotType, "LeftVentricularCardiacOutputLpm"),
                    Reflect.Field(snapshotType, "LeftVentricularEjectionFraction"),
                    Reflect.Field(snapshotType, "AmiodaroneConcentration"),
                    Reflect.Field(snapshotType, "LidocaineConcentration"),
                    Reflect.Field(snapshotType, "HasRecentPvc"));

                if (reader._rhythm == null) return null;
                return reader;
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
                object? controller = _getOrCreate!.Invoke(null, new object[] { body });
                if (controller == null) return false;

                object? snapshot = ReadFreshSnapshot(controller);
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

                // V1.0.x has no arterial-pressure telemetry -> rebuild it from the vanilla BP that
                // the cardiac mod drives (93.333 mmHg MAP == vanilla 120).
                if (_map == null || _sbp == null || _dbp == null)
                {
                    float vanillaBp = Math.Max(0f, body.bloodPressure);
                    if (_map == null) state.MeanArterialPressure = vanillaBp * (93.333f / 120f);
                    if (_sbp == null) state.SystolicBp = vanillaBp;
                    if (_dbp == null) state.DiastolicBp = vanillaBp * 0.66f;

                    if (!_fallbackLogged)
                    {
                        _fallbackLogged = true;
                        AdvicePlugin.Log.LogInfo("心电大修版本较旧（无动脉压遥测），MAP/SBP/DBP 改用本体血压换算，建议仍然有效。");
                    }
                }

                ischemia = TelemetryRead.F(controller, _ischemia);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Prefer a freshly pulled worker snapshot so the bar never reads a stale one.</summary>
        private object? ReadFreshSnapshot(object controller)
        {
            if (_worker != null && _getTelemetrySnapshot != null)
            {
                try
                {
                    object? worker = _worker.GetValue(controller);
                    if (worker != null)
                    {
                        object? fresh = _getTelemetrySnapshot.Invoke(worker, null);
                        if (fresh != null) return fresh;
                    }
                }
                catch
                {
                    // fall through to the cached field
                }
            }
            return _lastSnapshot?.GetValue(controller);
        }
    }
}
