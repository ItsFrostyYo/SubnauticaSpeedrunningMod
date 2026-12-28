using System;

namespace ItsFrosti.SpeedrunningMod.RunTracking
{
    internal static class TimerText
    {
        internal static string Format(double elapsedSeconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(elapsedSeconds);
            int totalHours = (int)span.TotalHours;
            if (totalHours > 0)
            {
                return string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "{0}:{1:00}:{2:00}.{3:000}",
                    totalHours,
                    span.Minutes,
                    span.Seconds,
                    span.Milliseconds);
            }

            if (span.TotalMinutes >= 1d)
            {
                return string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "{0}:{1:00}.{2:000}",
                    (int)span.TotalMinutes,
                    span.Seconds,
                    span.Milliseconds);
            }

            return string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "{0}.{1:000}",
                span.Seconds,
                span.Milliseconds);
        }
        internal static string WithSeed(string category, string seed)
        {
            return category + ", Seed = " + seed;
        }
    }
}
