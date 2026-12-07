using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingScript : MonoBehaviour
{
	private IEnumerator Start()
	{
		MobileSupportCapture.BeginSchoolLoad();
		yield return JsonDataLoader.WaitForPreload();

		if (!JsonDataLoader.CanLoadSchool)
		{
			Debug.LogError("LoadingScript: cannot enter SchoolScene because required JSON data is unavailable. " + JsonDataLoader.FailureDetails);
			yield break;
		}

		SceneManager.LoadScene("SchoolScene");
	}
}
