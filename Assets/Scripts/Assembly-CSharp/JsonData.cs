using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using JsonFx.Json;
using UnityEngine;
using UnityEngine.Networking;

public abstract class JsonData
{
	private static readonly Dictionary<string, string> TextCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	protected static string FolderPath
	{
		get { return Path.Combine(Application.streamingAssetsPath, "JSON"); }
	}

	protected static Dictionary<string, object>[] Deserialize(string filename)
	{
		string value = ReadText(filename);
		return JsonReader.Deserialize<Dictionary<string, object>[]>(value);
	}

	public static bool RequiresWebRequest(string path)
	{
		return !string.IsNullOrEmpty(path) && path.IndexOf("://", StringComparison.Ordinal) >= 0;
	}

	public static bool HasCachedText(string path)
	{
		return !string.IsNullOrEmpty(path) && TextCache.ContainsKey(NormalizeKey(path));
	}

	public static string ReadText(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			throw new ArgumentException("A JSON file path is required.", "path");
		}

		string key = NormalizeKey(path);
		string cached;
		if (TextCache.TryGetValue(key, out cached)) return cached;

		if (RequiresWebRequest(path))
		{
			throw new InvalidOperationException("StreamingAssets JSON has not finished loading: " + path);
		}

		string text = File.ReadAllText(path);
		text = RemoveBom(text);
		TextCache[key] = text;
		return text;
	}

	public static IEnumerator LoadTextAsync(string path, Action<string> onError)
	{
		if (string.IsNullOrEmpty(path))
		{
			if (onError != null) onError("A JSON file path is required.");
			yield break;
		}

		string key = NormalizeKey(path);
		if (TextCache.ContainsKey(key)) yield break;

		if (!RequiresWebRequest(path))
		{
			try
			{
				TextCache[key] = RemoveBom(File.ReadAllText(path));
			}
			catch (Exception e)
			{
				if (onError != null) onError(e.GetType().Name + ": " + e.Message);
			}
			yield break;
		}

		using (UnityWebRequest request = UnityWebRequest.Get(path))
		{
			request.timeout = 20;
			yield return request.SendWebRequest();
			if (request.result != UnityWebRequest.Result.Success)
			{
				string details = request.error;
				if (request.responseCode != 0) details += " (HTTP " + request.responseCode + ")";
				if (onError != null) onError(details);
				yield break;
			}

			string body = RemoveBom(request.downloadHandler.text);
			if (string.IsNullOrEmpty(body) || body.Trim().Length == 0)
			{
				if (onError != null) onError("Empty JSON response");
				yield break;
			}
			TextCache[key] = body;
		}
	}

	private static string NormalizeKey(string path)
	{
		return path.Replace('\\', '/');
	}

	private static string RemoveBom(string text)
	{
		return !string.IsNullOrEmpty(text) && text[0] == '\uFEFF' ? text.Substring(1) : text;
	}
}
