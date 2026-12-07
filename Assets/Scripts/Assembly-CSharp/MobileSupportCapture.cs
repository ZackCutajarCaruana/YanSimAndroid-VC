using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class MobileSupportCapture
{
    private const string Preference = "Mobile.SupportCapture";
    private const float BenchmarkSeconds = 60f;
    private static readonly Queue<string> errors = new Queue<string>(12);
    private static readonly Queue<string> loads = new Queue<string>(8);
    private static readonly List<float> benchmarkFrames = new List<float>();

    private static bool enabled, running, discardNextFrame;
    private static float elapsed;
    private static double schoolLoadStart = -1;
    private static string benchmarkResult;
    private static string benchmarkStatus = "Benchmark idle";
    private static int previousSecond;

    public static bool Enabled => enabled;
    public static string BenchmarkStatus => benchmarkStatus;
    public static string LatestError { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreSetting()
    {
        if (Application.isMobilePlatform) SetEnabled(PlayerPrefs.GetInt(Preference, 0) != 0, false);
    }

    public static void SetEnabled(bool value, bool save = true)
    {
        if (enabled == value) return;
        enabled = value;
        if (value)
        {
            Application.logMessageReceived += CollectError;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Application.logMessageReceived -= CollectError;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            errors.Clear();
            loads.Clear();
            LatestError = null;
            schoolLoadStart = -1;
            CancelBenchmark("Benchmark idle");
            benchmarkResult = null;
        }
        if (save)
        {
            PlayerPrefs.SetInt(Preference, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private static void CollectError(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (errors.Count == 12) errors.Dequeue();
        LatestError = type + " · " + Limit(message, 320);
        errors.Enqueue(DateTime.UtcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " UTC · "
            + LatestError + "\n" + Limit(stack, 900));
    }

    private static string Limit(string text, int length) =>
        string.IsNullOrEmpty(text) || text.Length <= length ? text : text.Substring(0, length) + "…";

    // Unity offers a load completion event for all scenes. Only the school
    // loader supplies a known request start, so timings are labelled accordingly.
    public static void BeginSchoolLoad()
    {
        if (enabled) schoolLoadStart = Time.realtimeSinceStartupAsDouble;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (running) CancelBenchmark("Benchmark cancelled after a scene change");
        if (loads.Count == 8) loads.Dequeue();
        if (scene.name == "SchoolScene" && schoolLoadStart >= 0)
        {
            double seconds = Time.realtimeSinceStartupAsDouble - schoolLoadStart;
            loads.Enqueue(scene.name + " loaded in " + seconds.ToString("F2", CultureInfo.InvariantCulture)
                + " s (from loading screen, including preload wait)");
            schoolLoadStart = -1;
        }
        else
        {
            loads.Enqueue(scene.name + " activated (" + mode + ")");
            if (scene.name != "LoadingScene") schoolLoadStart = -1;
        }
    }

    public static void StartBenchmark()
    {
        if (!enabled) return;
        benchmarkFrames.Clear();
        if (benchmarkFrames.Capacity < 9600) benchmarkFrames.Capacity = 9600;
        benchmarkResult = null;
        elapsed = 0f;
        previousSecond = -1;
        running = true;
        discardNextFrame = true;
        benchmarkStatus = "Close the phone to begin 60 seconds of gameplay";
    }

    public static void CancelBenchmark(string message)
    {
        running = false;
        benchmarkFrames.Clear();
        benchmarkStatus = message;
    }

    public static void AddGameplayFrame(float seconds, bool gameplay)
    {
        if (!running) return;
        if (!gameplay || seconds <= 0f)
        {
            discardNextFrame = true;
            return;
        }
        if (discardNextFrame)
        {
            discardNextFrame = false;
            return;
        }

        benchmarkFrames.Add(seconds);
        elapsed += seconds;
        int remaining = Mathf.CeilToInt(BenchmarkSeconds - elapsed);
        if (remaining > 0)
        {
            if (remaining != previousSecond)
            {
                benchmarkStatus = "Benchmark · " + remaining + " s remaining";
                previousSecond = remaining;
            }
            return;
        }

        benchmarkFrames.Sort();
        int n = benchmarkFrames.Count;
        int slowCount = Math.Max(1, (n + 99) / 100);
        double slowTotal = 0;
        for (int i = n - slowCount; i < n; i++) slowTotal += benchmarkFrames[i];
        benchmarkResult = $"60-second gameplay benchmark\n{n} frames over {elapsed:F2} s · {n / elapsed:F1} FPS average"
            + $" · {slowCount / slowTotal:F1} FPS 1% low · {benchmarkFrames[n - 1] * 1000f:F1} ms worst frame";
        CancelBenchmark("Benchmark complete · open the phone to copy the report");
    }

    public static string CreateReport(string performance)
    {
        var report = new StringBuilder(2400);
        report.AppendLine("Android support report");
        report.AppendLine("Scene: " + SceneManager.GetActiveScene().name);
        report.AppendLine($"Unity {Application.unityVersion} · {SystemInfo.graphicsDeviceType} · {Screen.width}×{Screen.height}");
        report.AppendLine($"Cap {Application.targetFrameRate}, MSAA {QualitySettings.antiAliasing}, shadows {QualitySettings.shadows}");
        report.AppendLine($"Unity allocated: {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MiB");
        if (!string.IsNullOrEmpty(performance)) report.AppendLine(performance);
        if (benchmarkResult != null) report.AppendLine(benchmarkResult);
        AppendStudentMaterials(report);
        report.AppendLine("Scene transitions");
        foreach (string item in loads) report.AppendLine(item);
        report.AppendLine("Recent errors and exceptions");
        foreach (string item in errors) report.AppendLine(item);
        return report.ToString();
    }

    // Snapshot only when the user explicitly copies the support report.
    // Read shared materials without creating new renderer material instances.
    private static void AppendStudentMaterials(StringBuilder report)
    {
        if (SceneManager.GetActiveScene().name != "SchoolScene") return;
        var player = UnityEngine.Object.FindObjectOfType<YandereScript>();
        if (player == null) return;
        report.AppendLine($"Player sanity: {player.Sanity:F1}; time scale: {Time.timeScale:F4}");
        report.AppendLine($"Student LOD setting: {OptionGlobals.LowDetailStudents * 10} m (0 = off); active threshold: {player.StudentManager?.LowDetailThreshold ?? -1} m");
        report.AppendLine("Nearest 8 active student body renderers (shader, tint and texture):");
        var students = new List<StudentScript>(UnityEngine.Object.FindObjectsOfType<StudentScript>());
        Vector3 position = player.transform.position;
        students.Sort((a, b) => (a.transform.position - position).sqrMagnitude.CompareTo(
            (b.transform.position - position).sqrMagnitude));
        var materials = new List<Material>(4);
        int colorId = Shader.PropertyToID("_Color");
        int textureId = Shader.PropertyToID("_MainTex");
        int sampled = 0;
        foreach (StudentScript student in students)
        {
            bool usingProxy = student.LowPoly != null && student.LowPoly.MyMesh != null && student.LowPoly.MyMesh.enabled;
            Renderer renderer = usingProxy ? student.LowPoly.MyMesh : student.MyRenderer;
            if (student.StudentID <= 1 || renderer == null || !renderer.enabled ||
                !renderer.gameObject.activeInHierarchy) continue;
            report.AppendLine($"Student {student.StudentID} ({Vector3.Distance(position, student.transform.position):F1} m), model={(usingProxy ? "low-poly" : "full")}");
            renderer.GetSharedMaterials(materials);
            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    report.AppendLine($"  slot {i}: missing material");
                    continue;
                }
                Shader shader = material.shader;
                string shaderName = shader != null ? shader.name : "missing shader";
                bool supported = shader != null && shader.isSupported && shaderName != "Hidden/InternalErrorShader";
                string tint = material.HasProperty(colorId) ? material.GetColor(colorId).ToString("F3") : "n/a";
                Texture texture = material.HasProperty(textureId) ? material.GetTexture(textureId) : null;
                string textureName = texture != null ? texture.name : "none";
                report.AppendLine($"  slot {i}: {shaderName} (supported={supported}), tint={tint}, texture={textureName}");
            }
            materials.Clear();
            if (++sampled >= 8) break;
        }
    }
}
