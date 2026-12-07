using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// MobilePerformance.cs  -  drop into Assets/Scripts/Assembly-CSharp/
//
// Runs by itself on Android/iOS. No scene setup needed.
//  1. Renders at a lower resolution (the biggest single speed-up on phones).
//  2. Switches off expensive Unity quality features.
//  3. Applies a mobile performance preset once per profile version.
//     After that your choices in the game's options menu are left alone.
// ---------------------------------------------------------------------------
public static class MobilePerformance
{
	// Height (in pixels) of the shorter screen side to render at.
	// 720 is a good balance. Use 540 for weak phones, 1080 for strong ones.
	public static int TargetShortSide = 720;
	private const float AndroidTargetDpi = 640f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Apply()
	{
		if (!Application.isMobilePlatform)
		{
			return;
		}
		int num = Mathf.Min(Screen.currentResolution.width, Screen.currentResolution.height);
		if (num <= 0) num = Mathf.Min(Screen.width, Screen.height);
		float renderScale = num > TargetShortSide ? (float)TargetShortSide / num : 1f;
		float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
		// Fixed-DPI scaling keeps the app's display viewport native-sized. Calling
		// Screen.SetResolution with a smaller fullscreen size letterboxes Android.
		QualitySettings.resolutionScalingFixedDPIFactor = Mathf.Clamp01(renderScale * dpi / AndroidTargetDpi);
		QualitySettings.vSyncCount = 0;
		QualitySettings.antiAliasing = 0;
		QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
		QualitySettings.pixelLightCount = 1;
		QualitySettings.shadowDistance = 25f;
		QualitySettings.lodBias = 0.7f;
		QualitySettings.softParticles = false;
		QualitySettings.realtimeReflectionProbes = false;
		QualitySettings.globalTextureMipmapLimit = 1;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	// Runs after the scene's Awake and before any Start, so the game's own
	// QualityManagerScript picks these values up when it starts.
	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (Object.FindObjectOfType<QualityManagerScript>() == null)
		{
			return;
		}
		try
		{
			string key = "MobilePerfApplied_v2_" + GameGlobals.Profile;
			if (PlayerPrefs.GetInt(key, 0) == 1)
			{
				return;
			}
			OptionGlobals.DisableShadows = true;
			OptionGlobals.DisableBloom = true;
			OptionGlobals.DisablePostAliasing = true;
			OptionGlobals.DisableOutlines = true;
			OptionGlobals.LowDetailStudents = 0; // Keep original student meshes; exported proxies are visually unverified.
			OptionGlobals.DrawDistance = 50;
			OptionGlobals.DisableFarAnimations = 1;
			OptionGlobals.RimLight = false;
			OptionGlobals.DepthOfField = false;
			OptionGlobals.ParticleCount = 1;
			OptionGlobals.FPSIndex = 2;
			PlayerPrefs.SetInt(key, 1);
			PlayerPrefs.Save();
		}
		catch (System.Exception ex)
		{
			Debug.Log("MobilePerformance: skipped first-run options: " + ex.Message);
		}
	}
}
