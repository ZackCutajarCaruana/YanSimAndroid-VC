using UnityEngine;

/// <summary>
/// Keeps scene-authored diagnostics available in the Editor and desktop
/// development builds while hiding them on mobile and in release builds.
/// </summary>
[DefaultExecutionOrder(32000)]
public sealed class ReleaseDebugOverlayGate : MonoBehaviour
{
	[SerializeField] private GameObject[] debugPanels;

	private void Awake()
	{
		SetDebugPanelsActive(ShouldShowDebugPanels());
	}

	private void OnEnable()
	{
		if (!ShouldShowDebugPanels())
		{
			SetDebugPanelsActive(false);
		}
	}

	private void LateUpdate()
	{
		// Keep release-only diagnostics hidden even if another script turns one
		// of the serialized debug roots back on after Awake.
		if (!ShouldShowDebugPanels())
		{
			SetDebugPanelsActive(false);
		}
	}

	private static bool ShouldShowDebugPanels()
	{
		return Application.isEditor || (Debug.isDebugBuild && !Application.isMobilePlatform);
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
