using System;
using System.Reflection;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.RunTracking
{
    internal static class RunVerification
    {
        internal static readonly Color ValidColor = new Color(0.35f, 1f, 0.45f, 1f);
        internal static readonly Color InvalidColor = new Color(1f, 0.4f, 0.4f, 1f);

        internal static string FindIssue()
        {
            try
            {
                // Use the loader's overall decision, including every loaded
                // plugin. Do not maintain a separate allowlist or scan folders.
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    if (assembly.GetName().Name == "SNSRModLoader.Runtime")
                        return ReadLoaderIssue(assembly.GetType("SNSRModLoader.Runtime.LoaderRuntime", false));
                return "SNSRModLoader verification unavailable";
            }
            catch (Exception error)
            {
                Plugin.Logger.Warning("Could not read SNSRModLoader verification: " + error.Message);
                return "SNSRModLoader verification unavailable";
            }
        }

        internal static string ReadLoaderIssue(Type loader)
        {
            if (loader == null) return "SNSRModLoader verification unavailable";
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
            var main = loader.GetProperty("Eligible", flags);
            var uce = loader.GetProperty("UCEEligible", flags);
            if (main == null || uce == null || main.PropertyType != typeof(bool) || uce.PropertyType != typeof(bool))
                return "SNSRModLoader verification unavailable";
            bool approved = (bool)main.GetValue(null, null) || (bool)uce.GetValue(null, null);
            return approved ? string.Empty : "Not verified for Main or UCE leaderboards";
        }
    }
}
