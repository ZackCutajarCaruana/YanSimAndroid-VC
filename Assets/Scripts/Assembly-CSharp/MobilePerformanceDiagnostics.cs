using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

internal sealed class MobilePerformanceDiagnostics : IDisposable
{
    private const int Capacity = 600;
    private readonly float[] samples = new float[Capacity];
    private readonly float[] sorted = new float[Capacity];
    private readonly FrameTiming[] timing = new FrameTiming[1];
    private ProfilerRecorder drawCalls;
    private int count, next;
    private float nextReport, nextThermalPoll;
    private string thermal = "n/a";
    public string Summary { get; private set; }

    public MobilePerformanceDiagnostics()
    {
        try
        {
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
        }
        catch (ArgumentException)
        {
            // The rendering counter is optional on player builds.
        }
    }

    public void AddFrame(float seconds, float now)
    {
        if (seconds <= 0f) return;
        samples[next] = seconds;
        next = (next + 1) % Capacity;
        count = Math.Min(count + 1, Capacity);
        if (FrameTimingManager.IsFeatureEnabled()) FrameTimingManager.CaptureFrameTimings();
        if (now < nextReport) return;
        nextReport = now + 1f;

        Array.Copy(samples, sorted, count);
        double total = 0;
        for (int i = 0; i < count; i++) total += sorted[i];
        Array.Sort(sorted, 0, count);
        int slowCount = Math.Max(1, (count + 99) / 100);
        double slowTotal = 0;
        for (int i = count - slowCount; i < count; i++) slowTotal += sorted[i];

        string cpu = "n/a", gpu = "n/a";
        if (FrameTimingManager.IsFeatureEnabled() && FrameTimingManager.GetLatestTimings(1, timing) > 0)
        {
            if (timing[0].cpuFrameTime > 0) cpu = timing[0].cpuFrameTime.ToString("0.0");
            if (timing[0].gpuFrameTime > 0) gpu = timing[0].gpuFrameTime.ToString("0.0");
        }
        if (now >= nextThermalPoll)
        {
            thermal = ReadThermalStatus();
            nextThermalPoll = now + 10f;
        }
        string draws = drawCalls.Valid && drawCalls.Count > 0 ? drawCalls.LastValue.ToString() : "n/a";
        string low = count >= 100 ? (slowCount / slowTotal).ToString("F1") : "warming up";
        Summary = $"Avg {count / total:F1} FPS · 1% low {low} · max {1000f * sorted[count - 1]:F1} ms"
            + $"\nCPU {cpu} / GPU {gpu} ms · {draws} draws · thermal {thermal}"
            + $"\n{Screen.width}×{Screen.height} · {SystemInfo.graphicsDeviceType} · cap {Application.targetFrameRate}"
            + $"\n{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MiB allocated";
    }

    public string CreateReport()
    {
        int renderers = 0, animators = 0, legacyAnimations = 0;
        // Only scan the scene when the user explicitly copies a report.
        var materials = new List<Material>(4);
        var unsupported = new HashSet<string>();
        foreach (var renderer in UnityEngine.Object.FindObjectsOfType<Renderer>())
        {
            if (!renderer.enabled) continue;
            renderers++;
            renderer.GetSharedMaterials(materials);
            foreach (Material material in materials)
            {
                if (material == null) continue;
                Shader shader = material.shader;
                if (shader == null || !shader.isSupported || shader.name == "Hidden/InternalErrorShader")
                {
                    if (unsupported.Count < 20)
                        unsupported.Add(material.name + " (" + (shader != null ? shader.name : "missing shader") + ")");
                }
            }
        }
        foreach (var animator in UnityEngine.Object.FindObjectsOfType<Animator>())
            if (animator.enabled) animators++;
        foreach (var animation in UnityEngine.Object.FindObjectsOfType<Animation>())
            if (animation.enabled) legacyAnimations++;

        return $"{Summary}\n{count} gameplay frames, up to {Capacity} in the rolling sample"
            + $"\nCurrent scene: {renderers} enabled renderers, {animators} animators, {legacyAnimations} legacy animations"
            + $"\nMSAA {QualitySettings.antiAliasing}, shadows {QualitySettings.shadows} ({QualitySettings.shadowDistance:F0} m)"
            + $"\nDraw distance {OptionGlobals.DrawDistance} m, texture mip limit {QualitySettings.globalTextureMipmapLimit}"
            + "\nUnsupported shaders on enabled renderers (up to 20): "
            + (unsupported.Count > 0 ? string.Join(", ", unsupported) : "none detected");
    }

    public void Reset()
    {
        count = next = 0;
        nextReport = 0f;
        Summary = null;
    }

    public void Dispose()
    {
        if (drawCalls.Valid) drawCalls.Dispose();
    }

    private static string ReadThermalStatus()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") < 29) return "n/a";
            }
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var power = activity.Call<AndroidJavaObject>("getSystemService", "power"))
            {
                switch (power.Call<int>("getCurrentThermalStatus"))
                {
                    case 0: return "normal";
                    case 1: return "light";
                    case 2: return "moderate";
                    case 3: return "severe";
                    case 4: return "critical";
                    case 5: return "emergency";
                    case 6: return "shutdown";
                }
            }
        }
        catch (AndroidJavaException) { }
#endif
        return "n/a";
    }
}
