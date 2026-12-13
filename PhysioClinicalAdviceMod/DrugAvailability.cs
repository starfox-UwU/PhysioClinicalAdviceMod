using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Runtime drug availability probe, so one build of this add-on stays correct on BOTH the old
    /// release binaries and the new source builds.
    ///
    /// Example: cardiac V1.1.0 registers a dose-staged "dopamine" liquid while V1.0.0 does not,
    /// and V1.1.0 renames "vasopressin" to 抗利尿激素 — the advice must not recommend a drug the
    /// player cannot actually obtain.
    /// </summary>
    internal static class DrugAvailability
    {
        private static readonly Dictionary<string, bool> Cache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private static IDictionary? _registry;
        private static bool _registryResolved;

        /// <summary>Unknown registry = assume available (never advise "missing drug" on a guess).</summary>
        public static bool Has(string liquidId)
        {
            if (string.IsNullOrEmpty(liquidId)) return false;
            if (Cache.TryGetValue(liquidId, out bool cached)) return cached;

            IDictionary? registry = ResolveRegistry();
            if (registry == null) return true; // registry unavailable -> do not degrade the advice

            bool present;
            try
            {
                present = registry.Contains(liquidId);
            }
            catch
            {
                present = true;
            }

            Cache[liquidId] = present;
            return present;
        }

        /// <summary>Re-probe on the next query (e.g. after a mod registers liquids late).</summary>
        public static void Invalidate()
        {
            Cache.Clear();
            _registry = null;
            _registryResolved = false;
        }

        private static IDictionary? ResolveRegistry()
        {
            if (_registryResolved && _registry != null) return _registry;

            try
            {
                Type? liquidsType = Reflect.TypeByName("Liquids");
                if (liquidsType == null) return null;

                object? registry = Reflect.Field(liquidsType, "Registry")?.GetValue(null);
                if (registry == null)
                {
                    PropertyInfo? property = liquidsType.GetProperty(
                        "Registry",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    registry = property?.GetValue(null);
                }

                _registry = registry as IDictionary;
                _registryResolved = _registry != null;

                if (_registry == null && !_registryResolved)
                    return null; // retry next time (mod may register during its own Start)

                return _registry;
            }
            catch
            {
                return null;
            }
        }
    }
}
