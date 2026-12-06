using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using JsonFx.Json;

public abstract class JsonData
{
    private static readonly Dictionary<string, string> TextCache = new Dictionary<string, string>();
    protected static string FolderPath { get { return Path.Combine(Application.streamingAssetsPath, "JSON"); } }

    internal static void ClearCache() { TextCache.Clear(); }

    protected static Dictionary<string, object>[] Deserialize(string filename)
    {
        string value;
        if (!TextCache.TryGetValue(filename, out value))
        {
            if (filename.IndexOf("://", StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("JSON file was not preloaded before deserialization: " + filename);
            value = File.ReadAllText(filename);
        }
        return JsonReader.Deserialize<Dictionary<string, object>[]>(value);
    }

    internal static bool ValidateCachedJsonArray(string path, out string error)
    {
        string cached;
        if (!TextCache.TryGetValue(path, out cached))
        {
            error = "No cached text is available.";
            return false;
        }
        try
        {
            Dictionary<string, object>[] parsed = JsonReader.Deserialize<Dictionary<string, object>[]>(cached);
            if (parsed == null) throw new InvalidDataException("The JSON root must be an array.");
            error = null;
            return true;
        }
        catch (Exception e)
        {
            error = e.GetType().Name + ": " + e.Message;
            return false;
        }
    }

    internal static IEnumerator LoadTextAsync(string path, Action<string> onLoaded, Action<string> onError)
    {
        string cached;
        if (TextCache.TryGetValue(path, out cached))
        {
            if (onLoaded != null) onLoaded(cached);
            yield break;
        }
        if (path.IndexOf("://", StringComparison.Ordinal) < 0 && File.Exists(path))
        {
            try
            {
                cached = File.ReadAllText(path);
                if (cached.Length > 0 && cached[0] == '\uFEFF') cached = cached.Substring(1);
                TextCache[path] = cached;
                if (onLoaded != null) onLoaded(cached);
            }
            catch (Exception e) { if (onError != null) onError(e.GetType().Name + ": " + e.Message); }
            yield break;
        }
        using (UnityWebRequest request = UnityWebRequest.Get(path))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                if (onError != null) onError(request.error + " (HTTP " + request.responseCode + ")");
                yield break;
            }
            cached = request.downloadHandler.text;
            if (cached.Length > 0 && cached[0] == '\uFEFF') cached = cached.Substring(1);
            TextCache[path] = cached;
            if (onLoaded != null) onLoaded(cached);
        }
    }
}