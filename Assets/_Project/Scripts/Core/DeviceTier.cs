// DeviceTier.cs — بيصنّف الجهاز ويظبط الجودة والـfps.
using UnityEngine;

public static class DeviceTier
{
    public enum Tier { Low = 0, Mid = 1, High = 2 }

    public static Tier Current { get; private set; } = Tier.Mid;
    public static int Score { get; private set; }
    public static bool Applied { get; private set; }
    public static bool FpsApplied { get; private set; }

    /// <summary>
    /// مرة واحدة بعد أول مشهد: ٦٠ للقادر و٣٠ للضعيف. ما بتلمسش الجودة ولا SettingsManager.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyFrameRateOnce()
    {
        if (FpsApplied) return;
        FpsApplied = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Current == Tier.Low ? 30 : 60;
        Debug.Log($"DEVICE_FPS tier={Current} targetFps={Application.targetFrameRate} vsync={QualitySettings.vSyncCount}");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Detect()
    {
        int cores = SystemInfo.processorCount;
        int ramMb = SystemInfo.systemMemorySize;
        int gpuMb = SystemInfo.graphicsMemorySize;
        int shader = SystemInfo.graphicsShaderLevel;

        int score = 0;
        score += ramMb >= 6000 ? 40 : ramMb >= 4000 ? 30 : ramMb >= 3000 ? 20 : 10;
        score += cores >= 8 ? 30 : cores >= 6 ? 22 : cores >= 4 ? 14 : 6;
        score += gpuMb >= 2000 ? 20 : gpuMb >= 1000 ? 14 : 6;
        score += shader >= 45 ? 10 : 4;

        Score = score;
        Current = score >= 70 ? Tier.High : score >= 40 ? Tier.Mid : Tier.Low;

        Debug.Log($"DEVICE_TIER tier={Current} score={score} ram={ramMb}MB cores={cores} gpu={gpuMb}MB shader={shader} device={SystemInfo.deviceModel}");
    }

    public static void Apply(bool force = false)
    {
        if (Applied && !force) return;
        Applied = true;

        int quality = Current == Tier.High ? 2 : Current == Tier.Mid ? 1 : 0;
        int fps = Current == Tier.High ? 60 : Current == Tier.Mid ? 60 : 30;

        QualitySettings.SetQualityLevel(quality, true);
        Application.targetFrameRate = fps;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (SettingsManager.Instance != null && !force)
            SettingsManager.Instance.GraphicsQuality = quality;

        Debug.Log($"DEVICE_APPLIED tier={Current} quality={quality} targetFps={fps}");
    }
}
