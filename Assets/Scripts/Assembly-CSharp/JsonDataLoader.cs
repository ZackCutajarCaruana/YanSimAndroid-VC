using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class JsonDataLoader : MonoBehaviour
{
    private static bool started;
    private static readonly List<string> errors = new List<string>();
    public static bool IsDone { get; private set; }
    public static bool IsSuccessful { get; private set; }
    public static string ErrorMessage { get { return string.Join("\n", errors.ToArray()); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        started = false; IsDone = false; IsSuccessful = false; errors.Clear();
        JsonData.ClearCache();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() { StartPreload(); }

    public static void StartPreload()
    {
        if (started) return;
        started = true;
        GameObject host = new GameObject("JsonDataLoader");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<JsonDataLoader>();
    }

    public static IEnumerator WaitForPreload()
    {
        if (!started) StartPreload();
        while (!IsDone) yield return null;
    }

    private void Start() { StartCoroutine(PreloadAll()); }

    private IEnumerator PreloadAll()
    {
        errors.Clear();
        bool requiredFilesLoaded = true;
        string[] paths = { StudentJson.FilePath, TopicJson.FilePath, CreditJson.FilePath };
        for (int i = 0; i < paths.Length; i++)
        {
            bool loaded = false;
            string failure = null;
            yield return JsonData.LoadTextAsync(paths[i], delegate(string value) { loaded = true; },
                delegate(string error) { failure = error; });
            string validationError = null;
            if (loaded && !JsonData.ValidateCachedJsonArray(paths[i], out validationError))
            {
                loaded = false;
                failure = "JSON validation failed: " + validationError;
            }
            if (!loaded)
            {
                string message = "Could not preload '" + paths[i] + "': " + failure;
                Debug.LogError(message); errors.Add(message);
                if (i != 0) requiredFilesLoaded = false;
            }
        }
        IsSuccessful = requiredFilesLoaded;
        IsDone = true;
    }
}