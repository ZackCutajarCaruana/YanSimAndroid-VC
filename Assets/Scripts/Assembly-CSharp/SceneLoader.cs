using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
	[SerializeField]
	private UILabel loadingText;

	[SerializeField]
	private UILabel crashText;

	private float timer;

	public GameObject LightAnimation;

	public GameObject DarkAnimation;

	private void Start()
	{
		// Android loads shader variants on demand. Warming the entire project
		// synchronously here blocks both the loading animation and the main thread.
		if (!Application.isMobilePlatform) Shader.WarmupAllShaders();
		Time.timeScale = 1f;
		if (!SchoolGlobals.SchoolAtmosphereSet)
		{
			SchoolGlobals.SchoolAtmosphereSet = true;
			SchoolGlobals.SchoolAtmosphere = 1f;
		}
		if (SchoolGlobals.SchoolAtmosphere < 0.5f || GameGlobals.LoveSick)
		{
			Camera.main.backgroundColor = new Color(0f, 0f, 0f, 1f);
			loadingText.color = new Color(1f, 0f, 0f, 1f);
			crashText.color = new Color(1f, 0f, 0f, 1f);
			LightAnimation.SetActive(false);
			DarkAnimation.SetActive(true);
		}
		StartCoroutine(LoadNewScene());
	}

	private IEnumerator LoadNewScene()
	{
		MobileSupportCapture.BeginSchoolLoad();
		yield return JsonDataLoader.WaitForPreload();
		if (!JsonDataLoader.CanLoadSchool)
		{
			SaveLoadScript.PendingLoad = null;
			Debug.LogError("SceneLoader: required JSON unavailable. " + JsonDataLoader.FailureDetails);
			if (loadingText != null) loadingText.text = "School data could not be loaded.";
			if (crashText != null) crashText.text = "Press Back to return to the title screen.";
			while (!Input.GetButtonDown("B") && !Input.GetKeyDown(KeyCode.Escape)) yield return null;
			SceneManager.LoadScene("TitleScene");
			yield break;
		}

		AsyncOperation async = SceneManager.LoadSceneAsync("SchoolScene");
		while (!async.isDone)
		{
			yield return null;
		}
	}
}
