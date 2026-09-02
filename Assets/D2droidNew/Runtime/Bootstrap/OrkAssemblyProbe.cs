using System;
using System.Reflection;

namespace D2droidNew.Bootstrap
{
    public static class OrkAssemblyProbe
    {
        public const string AssemblyName = "ORKFramework3";
        public const string ExpectedPackageVersion = "3.24.0";

        public static bool IsAvailable()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (string.Equals(assembly.GetName().Name, AssemblyName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            try
            {
                return Assembly.Load(AssemblyName) != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
