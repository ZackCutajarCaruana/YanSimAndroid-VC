using UnityEngine;

public class SettingsScript : MonoBehaviour
{
	public QualityManagerScript QualityManager;

	public InputManagerScript InputManager;

	public PauseScreenScript PauseScreen;

	public PromptBarScript PromptBar;

	public UILabel DrawDistanceLabel;

	public UILabel PostAliasingLabel;

	public UILabel LowDetailLabel;

	public UILabel AliasingLabel;

	public UILabel OutlinesLabel;

	public UILabel ParticleLabel;

	public UILabel BloomLabel;

	public UILabel FogLabel;

	public UILabel ShadowsLabel;

	public UILabel FarAnimsLabel;

	public UILabel FPSCapLabel;

	public UILabel SensitivityLabel;

	public UILabel InvertAxisLabel;

	public UILabel DisableTutorialsLabel;

	public int SelectionLimit = 2;

	public int Selected = 1;

	public Transform CloudSystem;

	public Transform Highlight;

	public GameObject Background;

	private void Update()
	{
		if (MobilePerformanceSettings.IsOpen) return;
		if (Input.GetKeyDown(KeyCode.Space))
		{
			OptionGlobals.DepthOfField = !OptionGlobals.DepthOfField;
			QualityManager.ToggleExperiment();
		}
		if (Input.GetKeyDown(KeyCode.R))
		{
			OptionGlobals.RimLight = !OptionGlobals.RimLight;
			QualityManager.RimLight();
		}
		if (Input.GetKeyDown(KeyCode.B))
		{
			ToggleBackground();
		}
		if (InputManager.TappedUp)
		{
			Selected--;
			UpdateHighlight();
		}
		else if (InputManager.TappedDown)
		{
			Selected++;
			UpdateHighlight();
		}
		if (Selected == 1)
		{
			if (InputManager.TappedRight)
			{
				OptionGlobals.ParticleCount++;
				QualityManager.UpdateParticles();
				UpdateText();
			}
			else if (InputManager.TappedLeft)
			{
				OptionGlobals.ParticleCount--;
				QualityManager.UpdateParticles();
				UpdateText();
			}
		}
		else if (Selected == 2)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				OptionGlobals.DisableOutlines = !OptionGlobals.DisableOutlines;
				UpdateText();
				QualityManager.UpdateOutlines();
			}
		}
		else if (Selected == 3)
		{
			if (InputManager.TappedRight)
			{
				if (QualitySettings.antiAliasing > 0)
				{
					QualitySettings.antiAliasing *= 2;
				}
				else
				{
					QualitySettings.antiAliasing = 2;
				}
				UpdateText();
			}
			else if (InputManager.TappedLeft)
			{
				if (QualitySettings.antiAliasing > 0)
				{
					QualitySettings.antiAliasing /= 2;
				}
				else
				{
					QualitySettings.antiAliasing = 0;
				}
				UpdateText();
			}
		}
		else if (Selected == 4)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				OptionGlobals.DisablePostAliasing = !OptionGlobals.DisablePostAliasing;
				UpdateText();
				QualityManager.UpdatePostAliasing();
			}
		}
		else if (Selected == 5)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				OptionGlobals.DisableBloom = !OptionGlobals.DisableBloom;
				UpdateText();
				QualityManager.UpdateBloom();
			}
		}
		else if (Selected == 6)
		{
			if (InputManager.TappedRight)
			{
				OptionGlobals.LowDetailStudents--;
				QualityManager.UpdateLowDetailStudents();
				UpdateText();
			}
			else if (InputManager.TappedLeft)
			{
				OptionGlobals.LowDetailStudents++;
				QualityManager.UpdateLowDetailStudents();
				UpdateText();
			}
		}
		else if (Selected == 7)
		{
			if (InputManager.TappedRight)
			{
				OptionGlobals.DrawDistance += 10;
				QualityManager.UpdateDrawDistance();
				UpdateText();
			}
			else if (InputManager.TappedLeft)
			{
				OptionGlobals.DrawDistance -= 10;
				QualityManager.UpdateDrawDistance();
				UpdateText();
			}
		}
		else if (Selected == 8)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				OptionGlobals.Fog = !OptionGlobals.Fog;
				UpdateText();
				QualityManager.UpdateFog();
			}
		}
		else if (Selected == 9)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				OptionGlobals.DisableShadows = !OptionGlobals.DisableShadows;
				UpdateText();
				QualityManager.UpdateShadows();
			}
		}
		else if (Selected == 10)
		{
			if (InputManager.TappedRight)
			{
				OptionGlobals.DisableFarAnimations++;
				QualityManager.UpdateAnims();
				UpdateText();
			}
			else if (InputManager.TappedLeft)
			{
				OptionGlobals.DisableFarAnimations--;
				QualityManager.UpdateAnims();
				UpdateText();
			}
		}
		else if (Selected == 11)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				FrameRateSettings.Step(InputManager.TappedRight ? 1 : -1);
				UpdateText();
			}
		}
		else if (Selected == 12)
		{
			if (InputManager.TappedRight)
			{
				if (OptionGlobals.Sensitivity < 100)
				{
					OptionGlobals.Sensitivity++;
				}
			}
			else if (InputManager.TappedLeft && OptionGlobals.Sensitivity > 1)
			{
				OptionGlobals.Sensitivity--;
			}
			UpdateText();
		}
		else if (Selected == 13)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				OptionGlobals.InvertAxis = !OptionGlobals.InvertAxis;
				UpdateText();
			}
			UpdateText();
		}
		else if (Selected == 14)
		{
			if (InputManager.TappedRight || InputManager.TappedLeft)
			{
				TutorialGlobals.TutorialsOff = !TutorialGlobals.TutorialsOff;
				PauseScreen.Yandere.StudentManager.TutorialWindow.enabled = !TutorialGlobals.TutorialsOff;
				UpdateText();
			}
			UpdateText();
		}
		if (Input.GetKeyDown("l"))
		{
			OptionGlobals.ParticleCount = 1;
			OptionGlobals.DisableOutlines = true;
			QualitySettings.antiAliasing = 0;
			OptionGlobals.DisablePostAliasing = true;
			OptionGlobals.DisableBloom = true;
			OptionGlobals.LowDetailStudents = Application.isMobilePlatform ? 0 : 1;
			OptionGlobals.DrawDistance = 50;
			OptionGlobals.DisableShadows = true;
			OptionGlobals.DisableFarAnimations = 1;
			OptionGlobals.RimLight = false;
			OptionGlobals.DepthOfField = false;
			QualityManager.UpdateFog();
			QualityManager.UpdateAnims();
			QualityManager.UpdateBloom();
			QualityManager.UpdateFPSIndex();
			QualityManager.UpdateShadows();
			QualityManager.UpdateParticles();
			QualityManager.UpdatePostAliasing();
			QualityManager.UpdateDrawDistance();
			QualityManager.UpdateLowDetailStudents();
			QualityManager.UpdateOutlines();
			UpdateText();
		}
		if (Input.GetButtonDown("B"))
		{
			PromptBar.ClearButtons();
			PromptBar.Label[0].text = "Accept";
			PromptBar.Label[1].text = "Exit";
			PromptBar.Label[4].text = "Choose";
			PromptBar.UpdateButtons();
			PauseScreen.ScreenBlur.enabled = true;
			PauseScreen.MainMenu.SetActive(true);
			PauseScreen.Sideways = false;
			PauseScreen.PressedB = true;
			base.gameObject.SetActive(false);
		}
	}

	private void OnGUI()
	{
		if (MobilePerformanceSettings.IsOpen || !Application.isMobilePlatform || !base.gameObject.activeInHierarchy || SensitivityLabel == null)
		{
			return;
		}
		Camera uiCamera = UICamera.mainCamera;
		if (uiCamera == null)
		{
			uiCamera = Camera.main;
		}
		if (uiCamera == null)
		{
			return;
		}
		Vector3 screenPosition = uiCamera.WorldToScreenPoint(SensitivityLabel.transform.position);
		if (screenPosition.z < 0f)
		{
			return;
		}
		Rect safeArea = Screen.safeArea;
		float width = Mathf.Min(Mathf.Clamp(Screen.width * 0.2f, 160f, 280f), Mathf.Max(120f, safeArea.width - 24f));
		float x = Mathf.Clamp(screenPosition.x - width * 0.5f, safeArea.xMin + 12f, safeArea.xMax - width - 12f);
		float y = Mathf.Clamp(Screen.height - screenPosition.y - 14f, Screen.height - safeArea.yMax + 38f, Screen.height - safeArea.yMin - 42f);
		Rect sliderRect = new Rect(x, y, width, 28f);
		int previousDepth = GUI.depth;
		GUI.depth = -100;
		GUIStyle sensitivityLabel = new GUIStyle(GUI.skin.label);
		sensitivityLabel.normal.textColor = Color.white;
		sensitivityLabel.fontStyle = FontStyle.Bold;
		GUIStyle sensitivityShadow = new GUIStyle(sensitivityLabel);
		sensitivityShadow.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
		GUI.Label(new Rect(sliderRect.x + 1f, sliderRect.y - 23f, sliderRect.width, 22f), "CAMERA SENSITIVITY", sensitivityShadow);
		GUI.Label(new Rect(sliderRect.x, sliderRect.y - 24f, sliderRect.width, 22f), "CAMERA SENSITIVITY", sensitivityLabel);
		float previousValue = OptionGlobals.Sensitivity;
		float selectedValue = GUI.HorizontalSlider(new Rect(sliderRect.x + 8f, sliderRect.y + 5f, sliderRect.width - 42f, 18f), previousValue, 1f, 100f);
		int roundedValue = Mathf.Clamp(Mathf.RoundToInt(selectedValue), 1, 100);
		GUI.Label(new Rect(sliderRect.xMax - 38f, sliderRect.y, 36f, sliderRect.height), roundedValue.ToString(), sensitivityLabel);
		GUI.depth = previousDepth;
		if (roundedValue != OptionGlobals.Sensitivity)
		{
			OptionGlobals.Sensitivity = roundedValue;
			SensitivityLabel.text = roundedValue.ToString();
		}
	}

	private void OnDisable()
	{
		if (Application.isMobilePlatform)
		{
			PlayerPrefs.Save();
		}
	}

	public void UpdateText()
	{
		if (OptionGlobals.ParticleCount == 3)
		{
			ParticleLabel.text = "High";
		}
		else if (OptionGlobals.ParticleCount == 2)
		{
			ParticleLabel.text = "Low";
		}
		else if (OptionGlobals.ParticleCount == 1)
		{
			ParticleLabel.text = "None";
		}
		FPSCapLabel.text = Application.isMobilePlatform
			? FrameRateSettings.MobileLabels[FrameRateSettings.MobileIndex] + (FrameRateSettings.BatterySaver ? " (Saver: 30)" : "")
			: QualityManagerScript.FPSStrings[OptionGlobals.FPSIndex];
		OutlinesLabel.text = ((!OptionGlobals.DisableOutlines) ? "On" : "Off");
		AliasingLabel.text = QualitySettings.antiAliasing + "x";
		PostAliasingLabel.text = ((!OptionGlobals.DisablePostAliasing) ? "On" : "Off");
		BloomLabel.text = ((!OptionGlobals.DisableBloom) ? "On" : "Off");
		LowDetailLabel.text = ((OptionGlobals.LowDetailStudents != 0) ? (OptionGlobals.LowDetailStudents * 10 + "m") : "Off");
		FarAnimsLabel.text = ((OptionGlobals.DisableFarAnimations != 0) ? (OptionGlobals.DisableFarAnimations * 5 + "m") : "Off");
		DrawDistanceLabel.text = OptionGlobals.DrawDistance + "m";
		FogLabel.text = ((!OptionGlobals.Fog) ? "Off" : "On");
		ShadowsLabel.text = ((!OptionGlobals.DisableShadows) ? "On" : "Off");
		SensitivityLabel.text = string.Empty + OptionGlobals.Sensitivity;
		InvertAxisLabel.text = ((!OptionGlobals.InvertAxis) ? "No" : "Yes");
		DisableTutorialsLabel.text = ((!TutorialGlobals.TutorialsOff) ? "No" : "Yes");
	}

	private void UpdateHighlight()
	{
		if (Selected == 0)
		{
			Selected = SelectionLimit;
		}
		else if (Selected > SelectionLimit)
		{
			Selected = 1;
		}
		Highlight.localPosition = new Vector3(Highlight.localPosition.x, 430f - 50f * (float)Selected, Highlight.localPosition.z);
	}

	public void ToggleBackground()
	{
		OptionGlobals.DrawDistanceLimit = 350;
		if (!Application.isMobilePlatform || OptionGlobals.DrawDistance <= 0)
		{
			OptionGlobals.DrawDistance = 350;
		}
		QualityManager.UpdateDrawDistance();
		Background.SetActive(false);
	}
}
