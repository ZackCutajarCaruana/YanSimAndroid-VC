using UnityEngine;

internal static class FrameRateSettings
{
    internal static readonly string[] MobileLabels = { "30", "60", "90", "120", "Display" };
    private static readonly int[] MobileRates = { 30, 60, 90, 120 };
    private static readonly int[] DesktopRates = { int.MaxValue, 30, 60, 120 };
    private static readonly int[] LegacyMobileIndices = { 4, 0, 1, 3 };
    private const string CapKey = "Mobile.Cap";
    private const string BatteryKey = "Mobile.BatterySaver";

    internal static int MobileIndex => PlayerPrefs.HasKey(CapKey)
        ? Mathf.Clamp(PlayerPrefs.GetInt(CapKey), 0, MobileLabels.Length - 1)
        : LegacyMobileIndices[Mathf.Clamp(OptionGlobals.FPSIndex, 0, DesktopRates.Length - 1)];

    internal static bool BatterySaver => PlayerPrefs.GetInt(BatteryKey) != 0;

    internal static void SetMobile(int index, bool batterySaver)
    {
        PlayerPrefs.SetInt(CapKey, Mathf.Clamp(index, 0, MobileLabels.Length - 1));
        PlayerPrefs.SetInt(BatteryKey, batterySaver ? 1 : 0);
        Apply();
    }

    internal static void Step(int direction)
    {
        if (Application.isMobilePlatform)
        {
            int count = MobileLabels.Length;
            SetMobile((MobileIndex + direction + count) % count, BatterySaver);
            PlayerPrefs.Save();
        }
        else
        {
            OptionGlobals.FPSIndex += direction;
            Apply();
        }
    }

    internal static void Apply()
    {
        if (Application.isMobilePlatform)
        {
            int index = MobileIndex;
            Application.targetFrameRate = BatterySaver ? 30 : index < MobileRates.Length
                ? MobileRates[index]
                : Mathf.Max(30, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
        }
        else
        {
            int index = OptionGlobals.FPSIndex;
            if (index < 0) index = DesktopRates.Length - 1;
            if (index >= DesktopRates.Length) index = 0;
            if (index != OptionGlobals.FPSIndex) OptionGlobals.FPSIndex = index;
            Application.targetFrameRate = DesktopRates[index];
        }
    }

    // Some sequences have their own desktop cap. Mobile uses the same cap across scenes.
    internal static void ApplySequenceCap(int desktopRate)
    {
        if (Application.isMobilePlatform) Apply();
        else Application.targetFrameRate = desktopRate;
    }
}
