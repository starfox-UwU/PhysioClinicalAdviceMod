using System;
using System.Reflection;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Plain-reflection lookups (no HarmonyX "could not find member" warning spam for the
    /// optional members of older mod builds).
    /// </summary>
    internal static class Reflect
    {
        private const BindingFlags InstanceAndStatic =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static Type? TypeByName(string fullName)
        {
            return Type.GetType(fullName) ?? FindInLoadedAssemblies(fullName);
        }

        private static Type? FindInLoadedAssemblies(string fullName)
        {
            try
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type? type = assembly.GetType(fullName, throwOnError: false);
                    if (type != null) return type;
                }
            }
            catch
            {
                // ignored - missing assembly must never break plugin loading
            }
            return null;
        }

        public static FieldInfo? Field(Type? type, string name)
        {
            if (type == null) return null;
            try
            {
                return type.GetField(name, InstanceAndStatic);
            }
            catch
            {
                return null;
            }
        }

        public static MethodInfo? Method(Type? type, string name, Type[] parameters)
        {
            if (type == null) return null;
            try
            {
                return type.GetMethod(name, InstanceAndStatic, binder: null, types: parameters, modifiers: null);
            }
            catch
            {
                return null;
            }
        }
    }
}
