using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ItsFrosti.SpeedrunningMod.Seeds
{
    internal static class EmbeddedSeedPool
    {
        internal static string[] ReadText(string resource) { return Read(resource, false); }
        internal static string[] ReadNumeric(string resource) { return Read(resource, true); }

        private static string[] Read(string resource, bool numeric)
        {
            var values = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            using (var stream = typeof(EmbeddedSeedPool).Assembly.GetManifestResourceStream(resource))
            using (var reader = new StreamReader(stream))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string value = line.Trim();
                    if (numeric)
                    {
                        long number;
                        if (!long.TryParse(value.TrimStart('\ufeff'), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) continue;
                        value = number.ToString(CultureInfo.InvariantCulture);
                    }
                    else if (value.Length == 0 || value.Length > 128) continue;
                    if (seen.Add(value)) values.Add(value);
                }
            }
            return values.ToArray();
        }
    }
}
