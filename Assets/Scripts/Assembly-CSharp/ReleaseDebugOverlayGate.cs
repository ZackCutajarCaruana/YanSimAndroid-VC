using UnityEngine;

/// <summary>
/// Keeps scene-authored diagnostics available in the Editor and development
/// builds while hiding them from normal player builds.
/// </summary>
public sealed class ReleaseDebugOverlayGate : MonoBehaviour
{
	[SerializeField] private GameObject[] debugPanels;

	private void Awake()
	{
		if (Application.isEditor || Debug.isDebugBuild)
		{
			return;
		}

		if (debugPanels == null)
		{
			return;
		}

		for (int i = 0; i < debugPanels.Length; i++)
		{
			if (debugPanels[i] != null)
			{
				debugPanels[i].SetActive(false);
			}
		}
	}
}
