using HarmonyLib;
using SNSRModLoader;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Optimizations
{
    internal static class FrameRateSettings
    {
        private const int DefaultFrameRate = 144;
        private const int MinFrameRate = 30;
        private const int MaxFrameRate = 500;
        private const int UnlimitedSliderValue = MaxFrameRate + 1;
        private const int UnlimitedFrameRate = -1;
        private static SettingsFile settings;
        internal static int FrameRateCap { get; private set; }
        private static GameObject frameRateOption;

        internal static void Initialize(SettingsFile file)
        {
            settings = file;
            int savedCap = settings.Get("FrameRateCap", DefaultFrameRate);
            if (settings.Get("UncappedFPS", false))
            {
                savedCap = UnlimitedFrameRate;
                settings.Set("FrameRateCap", savedCap);
                settings.Set("UncappedFPS", false);
            }
            FrameRateCap = savedCap == UnlimitedFrameRate
                ? UnlimitedFrameRate
                : Mathf.Clamp(savedCap, MinFrameRate, MaxFrameRate);
            settings.Save();
        }

        internal static void AddOptions(uGUI_OptionsPanel __instance, int tab)
        {
            __instance.AddHeading(tab, "Display");
            frameRateOption = __instance.AddItem(tab, __instance.sliderOptionPrefab);
            var translation = frameRateOption.GetComponentInChildren<TranslationLiveUpdate>();
            var label = translation.textComponent;
            translation.enabled = false;
            label.text = "FPS cap";

            var nativeReadout = frameRateOption.GetComponentInChildren<uGUI_SliderWithLabel>(true);
            nativeReadout.enabled = false;
            var valueLabel = nativeReadout.label;
            // The stock readout is sized for numbers. Make room on the left
            // so the value stays inside the right edge of the options panel.
            valueLabel.alignment = TextAnchor.MiddleRight;
            valueLabel.text = "None";
            var valueRect = valueLabel.rectTransform;
            float extraWidth = Mathf.Max(0f, valueLabel.preferredWidth + 4f - valueRect.rect.width);
            valueRect.offsetMin -= new Vector2(extraWidth, 0f);
            valueLabel.text = FormatFrameRateCap();

            var slider = frameRateOption.GetComponentInChildren<uGUI_SnappingSlider>();
            slider.wholeNumbers = true;
            slider.minValue = MinFrameRate;
            slider.maxValue = UnlimitedSliderValue;
            slider.defaultValue = DefaultFrameRate;
            slider.value = FrameRateCap == UnlimitedFrameRate ? UnlimitedSliderValue : FrameRateCap;
            slider.onValueChanged.AddListener(value =>
            {
                int cap = Mathf.RoundToInt(value);
                if (cap == UnlimitedSliderValue) cap = UnlimitedFrameRate;
                if (cap == FrameRateCap) return;
                FrameRateCap = cap;
                valueLabel.text = FormatFrameRateCap();
                FrameRate.Apply();
                settings.Set("FrameRateCap", cap);
                settings.Save();
            });
            RefreshFrameRateOptions();
        }

        private static string FormatFrameRateCap() => FrameRateCap == UnlimitedFrameRate ? "None" : FrameRateCap.ToString();

        private static void RefreshFrameRateOptions()
        {
            if (frameRateOption != null) frameRateOption.SetActive(QualitySettings.vSyncCount == 0);
        }

        [HarmonyPatch(typeof(uGUI_OptionsPanel), "OnVSyncChanged")]
        private static class SyncFrameRateOptions
        {
            private static void Postfix() => RefreshFrameRateOptions();
        }

    }
}
