using System;
using System.Reflection;
using HarmonyLib;
using PhysioAdviceCore;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Reads RealisticRespirationMod's RespirationTelemetrySnapshot through reflection
    /// (RespirationModManager.GetOrCreate(body).Sim.LastTelemetry).
    /// </summary>
    internal sealed class RespirationTelemetryReader
    {
        private readonly MethodInfo _getOrCreate;
        private readonly FieldInfo? _sim;
        private readonly FieldInfo? _lastTelemetry;
        private readonly FieldInfo? _pao2;
        private readonly FieldInfo? _paco2;
        private readonly FieldInfo? _ph;
        private readonly FieldInfo? _hco3;
        private readonly FieldInfo? _baseExcess;
        private readonly FieldInfo? _spo2;
        private readonly FieldInfo? _medExcitability;
        private readonly FieldInfo? _targetRpm;
        private readonly FieldInfo? _actualRpm;
        private readonly FieldInfo? _ventEff;
        private readonly FieldInfo? _opiateSupp;
        private readonly FieldInfo? _bzdSupp;
        private readonly FieldInfo? _nikethamide;
        private readonly FieldInfo? _failureReason;
        private readonly FieldInfo? _acidBase;

        private RespirationTelemetryReader(
            MethodInfo getOrCreate,
            FieldInfo? sim,
            FieldInfo? lastTelemetry,
            FieldInfo? pao2,
            FieldInfo? paco2,
            FieldInfo? ph,
            FieldInfo? hco3,
            FieldInfo? baseExcess,
            FieldInfo? spo2,
            FieldInfo? medExcitability,
            FieldInfo? targetRpm,
            FieldInfo? actualRpm,
            FieldInfo? ventEff,
            FieldInfo? opiateSupp,
            FieldInfo? bzdSupp,
            FieldInfo? nikethamide,
            FieldInfo? failureReason,
            FieldInfo? acidBase)
        {
            _getOrCreate = getOrCreate;
            _sim = sim;
            _lastTelemetry = lastTelemetry;
            _pao2 = pao2;
            _paco2 = paco2;
            _ph = ph;
            _hco3 = hco3;
            _baseExcess = baseExcess;
            _spo2 = spo2;
            _medExcitability = medExcitability;
            _targetRpm = targetRpm;
            _actualRpm = actualRpm;
            _ventEff = ventEff;
            _opiateSupp = opiateSupp;
            _bzdSupp = bzdSupp;
            _nikethamide = nikethamide;
            _failureReason = failureReason;
            _acidBase = acidBase;
        }

        public static RespirationTelemetryReader? TryCreate()
        {
            try
            {
                Type? managerType = AccessTools.TypeByName("RealisticRespirationMod.RespirationModManager");
                Type? controllerType = AccessTools.TypeByName("RealisticRespirationMod.BodyRespirationController");
                Type? simulatorType = AccessTools.TypeByName("RespirationSimCore.BodyRespirationSimulator");
                Type? snapshotType = AccessTools.TypeByName("RespirationSimCore.RespirationTelemetrySnapshot");
                if (managerType == null || controllerType == null || simulatorType == null || snapshotType == null)
                    return null;

                MethodInfo? getOrCreate = AccessTools.Method(managerType, "GetOrCreate", new[] { typeof(Body) });
                if (getOrCreate == null) return null;

                return new RespirationTelemetryReader(
                    getOrCreate,
                    AccessTools.Field(controllerType, "Sim"),
                    AccessTools.Field(simulatorType, "LastTelemetry"),
                    AccessTools.Field(snapshotType, "PaO2MmHg"),
                    AccessTools.Field(snapshotType, "PaCO2MmHg"),
                    AccessTools.Field(snapshotType, "BloodPh"),
                    AccessTools.Field(snapshotType, "BicarbonateMmolL"),
                    AccessTools.Field(snapshotType, "BaseExcessMmolL"),
                    AccessTools.Field(snapshotType, "SpO2Percent"),
                    AccessTools.Field(snapshotType, "MedullaryExcitability"),
                    AccessTools.Field(snapshotType, "MedullaryTargetRpm"),
                    AccessTools.Field(snapshotType, "ActualRpm"),
                    AccessTools.Field(snapshotType, "AlveolarVentilationEff"),
                    AccessTools.Field(snapshotType, "OpiateSuppressionFactor"),
                    AccessTools.Field(snapshotType, "BzdSuppressionFactor"),
                    AccessTools.Field(snapshotType, "NikethamideConc"),
                    AccessTools.Field(snapshotType, "FailureReason"),
                    AccessTools.Field(snapshotType, "AcidBase"));
            }
            catch
            {
                return null;
            }
        }

        public bool TryRead(Body body, out RespState state)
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

                state = new RespState
                {
                    PaO2MmHg = TelemetryRead.F(snapshot, _pao2),
                    PaCO2MmHg = TelemetryRead.F(snapshot, _paco2),
                    BloodPh = TelemetryRead.F(snapshot, _ph),
                    BicarbonateMmolL = TelemetryRead.F(snapshot, _hco3),
                    BaseExcessMmolL = TelemetryRead.F(snapshot, _baseExcess),
                    SpO2Percent = TelemetryRead.F(snapshot, _spo2),
                    MedullaryExcitability = TelemetryRead.F(snapshot, _medExcitability),
                    MedullaryTargetRpm = TelemetryRead.F(snapshot, _targetRpm),
                    ActualRpm = TelemetryRead.F(snapshot, _actualRpm),
                    AlveolarVentilationEff = TelemetryRead.F(snapshot, _ventEff),
                    OpiateSuppressionFactor = TelemetryRead.F(snapshot, _opiateSupp),
                    BzdSuppressionFactor = TelemetryRead.F(snapshot, _bzdSupp),
                    NikethamideConc = TelemetryRead.F(snapshot, _nikethamide),
                    FailureReason = (PulmonaryFailureReason)TelemetryRead.I(snapshot, _failureReason),
                    AcidBase = (AcidBaseStatus)TelemetryRead.I(snapshot, _acidBase)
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
