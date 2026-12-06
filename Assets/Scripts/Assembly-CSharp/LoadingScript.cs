using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingScript : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return JsonDataLoader.WaitForPreload();
        if (!JsonDataLoader.IsSuccessful)
        {
            Debug.LogError("LoadingScript: required JSON data could not be loaded. Remaining in LoadingScene.\n" + JsonDataLoader.ErrorMessage);
            yield break;
        }
        SceneManager.LoadScene("SchoolScene");
    }
}