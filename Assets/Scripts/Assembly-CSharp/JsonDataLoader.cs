using System.Collections;
using UnityEngine;

// Preloads StreamingAssets JSON before the game enters SchoolScene.
// Android stores StreamingAssets inside the APK, so they must be read with UnityWebRequest.
public sealed class JsonDataLoader : MonoBehaviour
{
	private static JsonDataLoader instance;
	private static bool started;

	public static bool IsDone { get; private set; }
	public static bool CanLoadSchool { get; private set; }
	public static string FailureDetails { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		instance = null;
		started = false;
		IsDone = false;
		CanLoadSchool = false;
		FailureDetails = string.Empty;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Bootstrap()
	{
		StartPreload();
	}

	public static void StartPreload()
	{
		if (started) return;
		started = true;
		GameObject loaderObject = new GameObject("JsonDataLoader");
		Object.DontDestroyOnLoad(loaderObject);
		instance = loaderObject.AddComponent<JsonDataLoader>();
	}

	public static IEnumerator WaitForPreload()
	{
		if (!started || instance == null)
		{
			started = false;
			StartPreload();
		}
		while (!IsDone) yield return null;
	}

	private void Start()
	{
		StartCoroutine(PreloadAll());
	}

	private IEnumerator PreloadAll()
	{
		bool studentsLoaded = false;
		bool topicsLoaded = false;
		bool creditsLoaded = false;

		yield return JsonData.LoadTextAsync(StudentJson.FilePath, delegate(string error)
		{
			AppendFailure(StudentJson.FilePath, error);
		});
		studentsLoaded = JsonData.HasCachedText(StudentJson.FilePath);

		yield return JsonData.LoadTextAsync(TopicJson.FilePath, delegate(string error)
		{
			AppendFailure(TopicJson.FilePath, error);
		});
		topicsLoaded = JsonData.HasCachedText(TopicJson.FilePath);

		yield return JsonData.LoadTextAsync(CreditJson.FilePath, delegate(string error)
		{
			AppendFailure(CreditJson.FilePath, error);
		});
		creditsLoaded = JsonData.HasCachedText(CreditJson.FilePath);

		// StudentJson has an embedded fallback. Topics are mandatory for SchoolScene.
		CanLoadSchool = topicsLoaded && (studentsLoaded || !string.IsNullOrEmpty(FailureDetails));
		if (!studentsLoaded)
		{
			Debug.LogWarning("JsonDataLoader: Students.json was unavailable; StudentJson will try its embedded fallback.");
		}
		if (!topicsLoaded)
		{
			Debug.LogError("JsonDataLoader: Topics.json is unavailable. SchoolScene will not be loaded.");
		}
		if (!creditsLoaded)
		{
			Debug.LogWarning("JsonDataLoader: Credits.json could not be preloaded. This does not block SchoolScene.");
		}

		IsDone = true;
	}

	private static void AppendFailure(string path, string error)
	{
		string message = path + ": " + error;
		FailureDetails = string.IsNullOrEmpty(FailureDetails) ? message : FailureDetails + "\n" + message;
		Debug.LogError("JSON preload failed: " + message);
	}
}
