using System;
using System.Reflection;

namespace PhysioClinicalAdvice
{
    /// <summary>Null-safe, exception-safe field readers for boxed telemetry structs.</summary>
    internal static class TelemetryRead
    {
        public static float F(object boxed, FieldInfo? info, float fallback = 0f)
        {
            if (info == null || boxed == null) return fallback;
            try
            {
                object? value = info.GetValue(boxed);
                return value == null ? fallback : Convert.ToSingle(value);
            }
            catch
            {
                return fallback;
            }
        }

        public static int I(object boxed, FieldInfo? info, int fallback = 0)
        {
            if (info == null || boxed == null) return fallback;
            try
            {
                object? value = info.GetValue(boxed);
                return value == null ? fallback : Convert.ToInt32(value);
            }
            catch
            {
                return fallback;
            }
        }

        public static bool B(object boxed, FieldInfo? info)
        {
            if (info == null || boxed == null) return false;
            try
            {
                object? value = info.GetValue(boxed);
                return value != null && Convert.ToBoolean(value);
            }
            catch
            {
                return false;
            }
        }
    }
}
