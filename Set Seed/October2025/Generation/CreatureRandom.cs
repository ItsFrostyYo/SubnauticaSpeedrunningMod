using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    internal static class CreatureRandom
    {
        public static float NextCreatureAIValue(Component instance)
        {
            if (!SeedRuntime.Active) return UnityEngine.Random.value;
            return SeedRuntime.NextCreatureAIValue(instance);
        }

        public static Vector3 NextCreatureAIOnUnitSphere(Component instance)
        {
            if (!SeedRuntime.Active) return UnityEngine.Random.onUnitSphere;
            Vector3 value = SeedRuntime.InsideUnitSphere(SeedRuntime.NextCreatureAISeed(instance));
            return value.sqrMagnitude > 0f ? value.normalized : Vector3.up;
        }

        public static Vector3 NextCreatureAIInsideUnitSphere(Component instance)
        {
            if (!SeedRuntime.Active) return UnityEngine.Random.insideUnitSphere;
            return SeedRuntime.InsideUnitSphere(SeedRuntime.NextCreatureAISeed(instance));
        }

        public static Vector2 NextCreatureAIInsideUnitCircle(Component instance)
        {
            if (!SeedRuntime.Active) return UnityEngine.Random.insideUnitCircle;
            return SeedRuntime.InsideUnitCircle(SeedRuntime.NextCreatureAISeed(instance));
        }

        public static float NextCreatureAIRangeFloat(float minimum, float maximum, Component instance)
        {
            if (!SeedRuntime.Active) return UnityEngine.Random.Range(minimum, maximum);
            return Mathf.Lerp(minimum, maximum, SeedRuntime.NextCreatureAIValue(instance));
        }

        public static int NextCreatureAIRangeInt(int minimum, int maximum, Component instance)
        {
            if (!SeedRuntime.Active) return UnityEngine.Random.Range(minimum, maximum);
            if (maximum <= minimum)
            {
                return minimum;
            }
            int value = minimum + (int)(SeedRuntime.NextCreatureAIValue(instance) * (maximum - minimum));
            return value < maximum ? value : maximum - 1;
        }
    }
}
