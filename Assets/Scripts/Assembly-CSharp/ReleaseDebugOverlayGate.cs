using UnityEngine;

/// <summary>
/// Keeps scene-authored diagnostics available in the Editor and development
/// builds while hiding them from normal player builds.
/// </summary>
[DefaultExecutionOrder(32000)]
public sealed class ReleaseDebugOverlayGate : MonoBehaviour
{
	[SerializeField] private GameObject[] debugPanels;

	private void Awake()
	{
		SetDebugPanelsActive(Application.isEditor || Debug.isDebugBuild);
	}

	private void OnEnable()
	{
		if (!Application.isEditor && !Debug.isDebugBuild)
		{
			SetDebugPanelsActive(false);
		}
	}

	private void LateUpdate()
	{
		// Keep release-only diagnostics hidden even if another script turns one
		// of the serialized debug roots back on after Awake.
		if (!Application.isEditor && !Debug.isDebugBuild)
		{
			SetDebugPanelsActive(false);
		}
	}

	private void SetDebugPanelsActive(bool active)
	{
		if (debugPanels == null)
		{
			return;
		}

		for (int i = 0; i < debugPanels.Length; i++)
		{
			if (debugPanels[i] != null && debugPanels[i].activeSelf != active)
			{
				debugPanels[i].SetActive(active);
			}
		}
	}
}
