using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// MobileInput.cs  -  drop into Assets/Scripts/Assembly-CSharp/
//
// How it works:
//  * The game reads input through Input.GetAxis("Vertical"), Input.GetButton("A"),
//    Input.GetAxis("Mouse X") and so on, in hundreds of places.
//  * This file defines a class called "Input" in the global namespace. C# prefers
//    it over UnityEngine.Input, so every script in the project goes through it
//    with no other edits.
//  * It passes everything to the real UnityEngine.Input, and adds touch input on
//    top: floating joystick (left), drag-to-look (right), gamepad-style buttons.
//  * Real gamepads and keyboards keep working.
// ---------------------------------------------------------------------------
public static class Input
{
	public static bool anyKey
	{
		get { return UnityEngine.Input.anyKey || MobileControls.AnyHeld; }
	}

	public static bool anyKeyDown
	{
		get { return UnityEngine.Input.anyKeyDown || MobileControls.AnyDown; }
	}

	public static string inputString
	{
		get { return UnityEngine.Input.inputString; }
	}

	public static string compositionString
	{
		get { return UnityEngine.Input.compositionString; }
	}

	public static Vector2 compositionCursorPos
	{
		get { return UnityEngine.Input.compositionCursorPos; }
		set { UnityEngine.Input.compositionCursorPos = value; }
	}

	public static IMECompositionMode imeCompositionMode
	{
		get { return UnityEngine.Input.imeCompositionMode; }
		set { UnityEngine.Input.imeCompositionMode = value; }
	}

	public static Vector3 mousePosition
	{
		get { return UnityEngine.Input.mousePosition; }
	}

	// MobileControls reads physical touches directly through UnityEngine.Input.
	// Hide them from legacy gameplay scripts so a second finger cannot trigger
	// the original game's touch/camera gesture, while our joystick + look remain
	// fully multi-touch.
	public static int touchCount
	{
		get { return MobileControls.MaskMouse ? 0 : UnityEngine.Input.touchCount; }
	}

	public static Touch GetTouch(int index)
	{
		if (MobileControls.MaskMouse)
		{
			return default(Touch);
		}
		return UnityEngine.Input.GetTouch(index);
	}

	public static bool GetKey(KeyCode key)
	{
		return UnityEngine.Input.GetKey(key) || (key == KeyCode.LeftShift && MobileControls.SprintEnabled);
	}

	public static bool GetKey(string name)
	{
		return UnityEngine.Input.GetKey(name);
	}

	public static bool GetKeyDown(KeyCode key)
	{
		return UnityEngine.Input.GetKeyDown(key);
	}

	public static bool GetKeyDown(string name)
	{
		return UnityEngine.Input.GetKeyDown(name);
	}

	public static bool GetKeyUp(KeyCode key)
	{
		return UnityEngine.Input.GetKeyUp(key);
	}

	public static bool GetKeyUp(string name)
	{
		return UnityEngine.Input.GetKeyUp(name);
	}

	public static bool GetButton(string name)
	{
		return UnityEngine.Input.GetButton(name) || MobileControls.Held(name);
	}

	public static bool GetButtonDown(string name)
	{
		return UnityEngine.Input.GetButtonDown(name) || MobileControls.Down(name);
	}

	public static bool GetButtonUp(string name)
	{
		return UnityEngine.Input.GetButtonUp(name) || MobileControls.Up(name);
	}

	public static float GetAxis(string name)
	{
		float num2 = MobileControls.Axis(name);

		// Keep touchscreen look isolated from Unity's simulated mouse movement,
		// but pass through the dedicated physical gamepad look axes as well.
		if (Application.isMobilePlatform && name == "Mouse X")
		{
			return num2 + UnityEngine.Input.GetAxis("GamepadLookX");
		}
		if (Application.isMobilePlatform && name == "Mouse Y")
		{
			return num2 + UnityEngine.Input.GetAxis("GamepadLookY");
		}

		float num = UnityEngine.Input.GetAxis(name);
		return (Mathf.Abs(num2) > Mathf.Abs(num)) ? num2 : num;
	}

	public static float GetAxisRaw(string name)
	{
		float num2 = MobileControls.Axis(name);

		// Raw gamepad axes are separate from touchscreen-generated mouse movement.
		if (Application.isMobilePlatform && name == "Mouse X")
		{
			return num2 + UnityEngine.Input.GetAxisRaw("GamepadLookX");
		}
		if (Application.isMobilePlatform && name == "Mouse Y")
		{
			return num2 + UnityEngine.Input.GetAxisRaw("GamepadLookY");
		}

		float num = UnityEngine.Input.GetAxisRaw(name);
		return (Mathf.Abs(num2) > Mathf.Abs(num)) ? num2 : num;
	}

	// Aim button doubles as the right mouse button (the game uses either).
	public static bool GetMouseButton(int button)
	{
		if (button == 1 && MobileControls.Held("LT"))
		{
			return true;
		}
		if (button == 0 && MobileControls.MaskMouse)
		{
			return false;
		}
		if (IsTouchSimulatedMouseButton(button))
		{
			return false;
		}
		return UnityEngine.Input.GetMouseButton(button);
	}

	public static bool GetMouseButtonDown(int button)
	{
		if (button == 1 && MobileControls.Down("LT"))
		{
			return true;
		}
		if (button == 0 && MobileControls.MaskMouse)
		{
			return false;
		}
		if (IsTouchSimulatedMouseButton(button))
		{
			return false;
		}
		return UnityEngine.Input.GetMouseButtonDown(button);
	}

	public static bool GetMouseButtonUp(int button)
	{
		if (button == 1 && MobileControls.Up("LT"))
		{
			return true;
		}
		if (button == 0 && MobileControls.MaskMouse)
		{
			return false;
		}
		if (IsTouchSimulatedMouseButton(button))
		{
			return false;
		}
		return UnityEngine.Input.GetMouseButtonUp(button);
	}

	// Unity maps concurrent touches to mouse buttons 0, 1, and 2. Gameplay
	// masks the simulated left click above; mask the corresponding secondary
	// clicks too so a second finger cannot become the camera's right-click input.
	private static bool IsTouchSimulatedMouseButton(int button)
	{
		return button > 0 && button < 3 && MobileControls.MaskTouchMouse &&
			UnityEngine.Input.simulateMouseWithTouches && UnityEngine.Input.touchCount > button;
	}
}

// Runs before every other script so its flags are fresh when the game reads them.
[DefaultExecutionOrder(-10000)]
public class MobileControls : MonoBehaviour
{
	// Tweak these:
	public static float LookSensitivity = 1f;   // bigger = faster camera turn
	public static float ButtonOpacity = 0.35f;  // 0..1

	private const int Count = 17;
	private const int MapButton = 15;
	private const int Guide = 16;
	private const int LT = 8;
	private const int Store = 9;
	private const int Gear = 10;
	private const int DpadUp = 11;
	private const int DpadDown = 12;
	private const int DpadLeft = 13;
	private const int DpadRight = 14;
	private static readonly string[] Names = new string[Count] { "A", "B", "X", "Y", "RB", "LB", "RS", "Start", "LT", "DpadY", "Gear", "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "Back", "LS" };

	private static bool[] held = new bool[Count];
	private static bool[] down = new bool[Count];
	private static bool[] up = new bool[Count];
	private static int[] fingers = new int[Count];

	private static Vector2 stick;
	private static Vector2 stickKnob;
	private static Vector2 stickCenter;
	private static Vector2 look;
	private static int stickFinger = -1;
	private static int lookFinger = -1;
	private static bool inGame;
	private static bool active;
	private static bool sprintEnabled;
	private int previousContext;
	private static YandereScript player;
	private static TutorialWindowScript tutorial;
	private static LowRepGameOverScript lowRepGameOver;
	private static PauseScreenScript phone;
	private static bool standaloneMenu;
	private static bool homeScene, yanvania, miyuki, rhythm, loadingScene;
	private static Camera safeAreaUiCamera;

	private Vector2[] centers = new Vector2[Count];
	private float[] radii = new float[Count];
	private float unit;
	private float stickRadius;
	private int lastW;
	private int lastH;
	private Rect lastSafeArea;
	private float lastSize, lastInset, lastStickSize, lastButtonInset;
	private bool lastLeftHanded;
	private Texture2D circle;
	private GUIStyle labelStyle;
	private GUIStyle diagnosticsStyle;

	public static bool AnyHeld
	{
		get
		{
			for (int i = 0; i < Count; i++)
			{
				if (held[i])
				{
					return true;
				}
			}
			return false;
		}
	}

	public static bool AnyDown
	{
		get
		{
			for (int i = 0; i < Count; i++)
			{
				if (down[i])
				{
					return true;
				}
			}
			return false;
		}
	}

	// While playing, on-screen touches must not also count as mouse clicks,
	// otherwise dragging to look would take photos / fire.
	public static bool MaskMouse
	{
		get { return active && inGame && Time.timeScale > 0.1f && !PhoneMenuOpen; }
	}

	public static bool MaskTouchMouse
	{
		get { return active && inGame; }
	}

	public static bool SprintEnabled
	{
		get { return sprintEnabled || (yanvania && held[5]) || (MobilePerformanceSettings.HoldToSprint && GameplayControlsVisible && held[5]); }
	}

	private static bool PhoneMenuOpen
	{
		get { return !rhythm && phone != null && phone.Show; }
	}

	private static bool TutorialOpen
	{
		get { return tutorial != null && tutorial.Show; }
	}

	private const float SuspendedSimulationScale = 0.1f;

	public static bool IsGameplayActive => GameplayControlsVisible;

	private static bool GameplayControlsVisible
	{
		get { return active && inGame && !PhoneMenuOpen && !SequenceControlsVisible && !LowRepCutsceneActive; }
	}

	private static bool LowRepCutsceneActive
	{
		get
		{
			return lowRepGameOver != null && lowRepGameOver.isActiveAndEnabled && lowRepGameOver.gameObject.activeInHierarchy;
		}
	}

	private static bool CutsceneSkipVisible
	{
		get { return active && inGame && LowRepCutsceneActive && lowRepGameOver.Phase < 9 && !PhoneMenuOpen; }
	}

	private static bool SequenceControlsVisible
	{
		// Scripted dialogue, investigations and result screens often lock movement
		// while still relying on A/B or the d-pad to advance. Keep those actions
		// available independently of world timescale and hide movement buttons.
		get
		{
			if (!active || PhoneMenuOpen) return false;
			// Several interfaces (tapes, note writing, locker menus, photos)
			// suspend simulation without using the phone or the dialogue state.
			if (standaloneMenu || rhythm || TutorialOpen || CutsceneSkipVisible ||
				(loadingScene && JsonDataLoader.IsDone && !JsonDataLoader.CanLoadSchool) ||
				(inGame && Time.timeScale <= SuspendedSimulationScale)) return true;
			if (player == null) return false;
			var police = player.Police;
			return (phone != null && phone.MissionMode != null && phone.MissionMode.Phase == 4) ||
				!player.isActiveAndEnabled || player.Talking || player.Noticed || player.InClass || player.Lost ||
				(police != null && (police.ShowResults || police.FadeOut ||
					(police.EndOfDay != null && police.EndOfDay.isActiveAndEnabled) ||
					(police.Heartbroken != null && police.Heartbroken.isActiveAndEnabled))) ||
				(player.ShoulderCamera != null && player.ShoulderCamera.Counselor != null &&
				 (player.ShoulderCamera.Counselor.Interrogating || player.ShoulderCamera.Counselor.Lecturing));
		}
	}

	private static bool MenuControlsVisible
	{
		// The phone intentionally pauses world simulation. Its controls must stay
		// live while timeScale approaches zero or the player cannot navigate out.
		get { return active && PhoneMenuOpen; }
	}

	private static bool WeaponMenuOpen
	{
		get { return player != null && player.WeaponMenu != null && player.WeaponMenu.Show; }
	}

	public static bool Held(string name)
	{
		int num = IndexOf(name);
		return num >= 0 && (held[num] || (num == 5 && sprintEnabled));
	}

	public static bool Down(string name)
	{
		int num = IndexOf(name);
		return num >= 0 && down[num];
	}

	public static bool Up(string name)
	{
		int num = IndexOf(name);
		return num >= 0 && up[num];
	}

	public static float Axis(string name)
	{
		if (!active || !(GameplayControlsVisible || MenuControlsVisible || SequenceControlsVisible))
		{
			return 0f;
		}
		switch (name)
		{
		case "DpadX":
			return (held[DpadRight] ? 1f : 0f) - (held[DpadLeft] ? 1f : 0f);
		case "DpadY":
			return (held[DpadUp] ? 1f : 0f) - (held[DpadDown] ? 1f : 0f);
		case "Horizontal":
		case "VaniaHorizontal":
			return stick.x;
		case "Vertical":
		case "VaniaVertical":
			return stick.y;
		case "Mouse X":
			return GameplayControlsVisible && !SequenceControlsVisible ? look.x : 0f;
		case "Mouse Y":
			return GameplayControlsVisible && !SequenceControlsVisible ? look.y : 0f;
		case "LT":
			return held[LT] ? 1f : 0f;
		default:
			return 0f;
		}
	}

	private static int IndexOf(string name)
	{
		if (yanvania)
		{
			if (name == "VaniaJump") return 0;
			if (name == "VaniaAttack") return 2;
		}
		for (int i = 0; i < Count; i++)
		{
			if (Names[i] == name)
			{
				return i;
			}
		}
		return -1;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Create()
	{
		if (Application.isMobilePlatform)
		{
			GameObject gameObject = new GameObject("MobileControls");
			gameObject.AddComponent<MobileControls>();
			Object.DontDestroyOnLoad(gameObject);
		}
	}

	private void Awake()
	{
		active = true;
		for (int i = 0; i < Count; i++)
		{
			fingers[i] = -1;
		}
		SceneManager.sceneLoaded += OnSceneLoaded;
		SceneManager.sceneUnloaded += OnSceneUnloaded;
		BuildCircle();
		Layout();
	}

	private void OnDestroy()
	{
		active = false;
		if (circle != null) Destroy(circle);
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneUnloaded -= OnSceneUnloaded;
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused) ReleaseAll();
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			ReleaseAll();
			PlayerPrefs.Save();
		}
	}

	private void OnSceneUnloaded(Scene scene)
	{
		if (scene.name != "RhythmMinigameScene") return;
		rhythm = false;
		safeAreaUiCamera = null;
		ReleaseAll();
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		// Gameplay-only behaviour (camera drag, mouse masking) is on only when the
		// player character exists in the scene.
		if (mode == LoadSceneMode.Additive)
		{
			if (scene.name == "RhythmMinigameScene")
			{
				rhythm = true;
				safeAreaUiCamera = null;
				ReleaseAll();
			}
			return;
		}
		rhythm = scene.name == "RhythmMinigameScene";
		homeScene = scene.name == "HomeScene" || scene.name == "LivingRoomScene";
		yanvania = scene.name == "YanvaniaScene";
		miyuki = scene.name == "MiyukiGameplayScene";
		player = Object.FindObjectOfType<YandereScript>();
		inGame = player != null;
		tutorial = inGame && player.StudentManager != null ? player.StudentManager.TutorialWindow : null;
		lowRepGameOver = inGame && player.Police != null ? player.Police.LowRepGameOver : null;
		phone = inGame ? player.PauseScreen : Object.FindObjectOfType<PauseScreenScript>();
		loadingScene = scene.name == "LoadingScene";
		standaloneMenu = !inGame && !loadingScene;
		safeAreaUiCamera = null;
		sprintEnabled = false;
		ReleaseAll();
	}

	private void BuildCircle()
	{
		int num = 64;
		circle = new Texture2D(num, num, TextureFormat.RGBA32, false);
		float num2 = (float)num * 0.5f;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num3 = Vector2.Distance(new Vector2((float)j + 0.5f, (float)i + 0.5f), new Vector2(num2, num2));
				float a = Mathf.Clamp01(num2 - num3);
				circle.SetPixel(j, i, new Color(1f, 1f, 1f, a));
			}
		}
		circle.Apply();
	}

	// Positions are in touch space: origin bottom-left, y up.
	private void Layout()
	{
		lastW = Screen.width;
		lastH = Screen.height;
		Rect safeArea = Screen.safeArea;
		lastSafeArea = safeArea;
		float padding = Mathf.Clamp(Mathf.Min(safeArea.width, safeArea.height) * 0.025f, 10f, 28f);
		float num = safeArea.xMax - padding;
		float num2 = safeArea.height;
		lastSize = MobilePerformanceSettings.ControlsSize;
		lastInset = MobilePerformanceSettings.ControlsInset;
		lastButtonInset = MobilePerformanceSettings.ButtonInset;
		lastLeftHanded = MobilePerformanceSettings.LeftHanded;
		unit = Mathf.Min(num2 * 0.13f, safeArea.width * 0.14f) * lastSize;
		lastStickSize = MobilePerformanceSettings.StickSize;
		stickRadius = Mathf.Min(num2 * 0.12f, unit * 0.95f) * lastStickSize;
		float num3 = unit;
		centers[0] = new Vector2(num - 2f * num3, safeArea.yMin + 1f * num3);      // A
		centers[1] = new Vector2(num - 0.9f * num3, safeArea.yMin + 2.1f * num3);  // B
		centers[2] = new Vector2(num - 3.1f * num3, safeArea.yMin + 2.1f * num3);  // X
		centers[3] = new Vector2(num - 2f * num3, safeArea.yMin + 3.2f * num3);    // Y
		centers[4] = new Vector2(num - 0.9f * num3, safeArea.yMin + 3.5f * num3);  // RB
		centers[5] = new Vector2(num - 4.3f * num3, safeArea.yMin + 2.2f * num3);  // Run (LB)
		centers[6] = new Vector2(num - 4.3f * num3, safeArea.yMin + 1f * num3);    // Crouch (RS)
		centers[7] = new Vector2(num - 0.7f * num3, safeArea.yMax - 1.8f * num3); // Start
		centers[8] = new Vector2(num - 3.1f * num3, safeArea.yMin + 3.5f * num3); // Aim (LT)
		centers[Store] = new Vector2(safeArea.xMin + padding + 4.15f * num3, safeArea.yMax - .7f * num3); // Store/drop, away from movement
		centers[Gear] = new Vector2(safeArea.xMin + padding + 2.9f * num3, safeArea.yMax - .7f * num3); // Weapon menu beside Map/Guide
		centers[MapButton] = new Vector2(safeArea.xMin + padding + .65f * num3, safeArea.yMax - .7f * num3);
		centers[Guide] = new Vector2(safeArea.xMin + padding + 1.65f * num3, safeArea.yMax - .7f * num3);
		Vector2 navigationCenter = new Vector2(safeArea.xMin + padding + 2.5f * num3, safeArea.yMin + padding + 2.1f * num3);
		centers[11] = navigationCenter + new Vector2(0f, num3 * 1.1f);
		centers[12] = navigationCenter + new Vector2(0f, -num3 * 1.1f);
		centers[13] = navigationCenter + new Vector2(-num3 * 1.1f, 0f);
		centers[14] = navigationCenter + new Vector2(num3 * 1.1f, 0f);
		for (int i = 0; i < Count; i++)
		{
			radii[i] = ((i == 7 || i >= DpadUp) ? 0.35f : ((i == Gear || i == Store) ? 0.52f : 0.5f)) * num3;
			if (i != 7 && i != MapButton && i != Guide && i != Gear && i != Store) centers[i].y += lastInset * safeArea.height * .12f;
			if (i <= LT) centers[i].x -= unit * .55f * lastButtonInset;
			if (lastLeftHanded) centers[i].x = safeArea.xMin + safeArea.xMax - centers[i].x;
			centers[i].x = Mathf.Clamp(centers[i].x, safeArea.xMin + padding + radii[i], safeArea.xMax - padding - radii[i]);
			centers[i].y = Mathf.Clamp(centers[i].y, safeArea.yMin + padding + radii[i], safeArea.yMax - padding - radii[i]);
		}
	}

	private void ReleaseAll()
	{
		sprintEnabled = false;
		for (int i = 0; i < Count; i++)
		{
			held[i] = false;
			down[i] = false;
			up[i] = false;
			fingers[i] = -1;
		}
		stick = Vector2.zero;
		stickKnob = Vector2.zero;
		look = Vector2.zero;
		stickFinger = -1;
		lookFinger = -1;
	}

	private static bool ButtonVisible(int i)
	{
		if (loadingScene) return i == 1 && SequenceControlsVisible;
		if (rhythm) return i <= 1 || (i >= DpadUp && i <= DpadRight);
		if (MenuControlsVisible)
		{
			if (phone.Map != null && phone.Map.Show) return i == MapButton || i == 2 || i == 3;
			if ((i >= DpadUp && i <= DpadRight) || i == 0 || i == 1 || i == 7) return true;
			return !phone.MainMenu.activeInHierarchy && i >= 2 && i <= 5;
		}
		if (CutsceneSkipVisible) return i == 0;
		if (TutorialOpen) return i <= 1;
		if (SequenceControlsVisible)
		{
			if ((homeScene || miyuki || yanvania) && (i == 5 || i == 7)) return true;
			return i <= 3 || (i >= DpadUp && i <= DpadRight);
		}
		if (!GameplayControlsVisible) return false;
		if (WeaponMenuOpen) return i <= 1 || i == Gear || (i >= DpadUp && i <= DpadRight);
		if (i == Store) return StoreActionAvailable;
		if (i == Gear) return GearActionAvailable;
		return i < Store || i == MapButton || i == Guide;
	}

	private int HitButton(Vector2 pos)
	{
		for (int i = 0; i < Count; i++)
		{
			if (!ButtonVisible(i)) continue;
			if (fingers[i] == -1 && Vector2.Distance(pos, centers[i]) <= radii[i] * 1.2f)
			{
				return i;
			}
		}
		return -1;
	}

	private void Update()
	{
		ClearEdges();
		if (MobilePerformanceSettings.IsOpen) { ReleaseAll(); return; }
		if (Screen.width != lastW || Screen.height != lastH || Screen.safeArea != lastSafeArea || lastSize != MobilePerformanceSettings.ControlsSize || lastInset != MobilePerformanceSettings.ControlsInset || lastStickSize != MobilePerformanceSettings.StickSize ||
			lastLeftHanded != MobilePerformanceSettings.LeftHanded || lastButtonInset != MobilePerformanceSettings.ButtonInset)
		{
			Layout();
		}
		ApplySafeAreaToUiCamera();
		look = Vector2.zero;
		float num = ((Screen.dpi > 0f) ? (160f / Screen.dpi) : 0.5f) * 0.25f * LookSensitivity;
		bool flag = GameplayControlsVisible;
		bool menu = MenuControlsVisible;
		bool sequence = SequenceControlsVisible;
		int context = menu ? 1 : sequence ? 2 : flag ? 3 : 0;
		if (context != previousContext)
		{
			ReleaseAll();
			previousContext = context;
		}
		bool inputEnabled = flag || menu || sequence;
		if (!flag || sequence)
		{
			sprintEnabled = false;
		}
		if (!inputEnabled)
		{
			ReleaseAll();
		}
		int num2 = UnityEngine.Input.touchCount;
		for (int i = 0; i < num2; i++)
		{
			Touch touch = UnityEngine.Input.GetTouch(i);
			int fingerId = touch.fingerId;
			float localX = touch.position.x - lastSafeArea.xMin;
			bool movementSide = lastLeftHanded ? localX >= lastSafeArea.width * .6f : localX < lastSafeArea.width * .4f;
			if (touch.phase == TouchPhase.Began)
			{
				if (!inputEnabled || MobilePerformanceSettings.OwnsTouch(touch.position))
				{
					continue;
				}
				int num3 = HitButton(touch.position);
				if (num3 >= 0)
				{
					if (num3 == Store)
					{
						if (player != null && player.WeaponMenu != null)
						{
							player.WeaponMenu.StoreEquippedWeapon();
						}
						fingers[num3] = fingerId;
						held[num3] = true;
						down[num3] = true;
						continue;
					}
					if (num3 == Gear)
					{
						ToggleWeaponMenu();
						fingers[num3] = fingerId;
						held[num3] = true;
						down[num3] = true;
						continue;
					}
					if (num3 == 5 && flag && !MobilePerformanceSettings.HoldToSprint)
					{
						sprintEnabled = !sprintEnabled;
						down[num3] = true;
						continue;
					}
					if (menu && num3 == 7 && (!phone.MainMenu.activeInHierarchy || phone.Quitting)) num3 = 1;
					if (fingers[num3] != -1) continue;
					fingers[num3] = fingerId;
					held[num3] = true;
					down[num3] = true;
				}
				else if ((flag || sequence || (menu && touch.position.y < (float)Screen.height * 0.45f)) && stickFinger == -1 && movementSide && Screen.safeArea.Contains(touch.position))
				{
					stickFinger = fingerId;
					stickCenter = touch.position;
					stick = Vector2.zero;
					stickKnob = Vector2.zero;
				}
				else if (lookFinger == -1 && flag && !sequence && Screen.safeArea.Contains(touch.position) && !movementSide)
				{
					lookFinger = fingerId;
				}
			}
			else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
			{
				for (int j = 0; j < Count; j++)
				{
					if (fingers[j] == fingerId)
					{
						fingers[j] = -1;
						held[j] = false;
						up[j] = true;
					}
				}
				if (stickFinger == fingerId)
				{
					stickFinger = -1;
					stick = Vector2.zero;
					stickKnob = Vector2.zero;
				}
				if (lookFinger == fingerId)
				{
					lookFinger = -1;
				}
			}
			else
			{
				if (stickFinger == fingerId)
				{
					Vector2 vector = Vector2.ClampMagnitude((touch.position - stickCenter) / stickRadius, 1f);
					stickKnob = vector;
					float deadzone = MobilePerformanceSettings.StickDeadzone;
					stick = ((vector.sqrMagnitude < deadzone * deadzone) ? Vector2.zero : vector);
				}
				if (lookFinger == fingerId && flag)
				{
					Vector2 delta = touch.deltaPosition;
					look += new Vector2(delta.x * MobilePerformanceSettings.HorizontalLook,
						delta.y * MobilePerformanceSettings.VerticalLook) * num;
				}
			}
		}
	}

	private void ApplySafeAreaToUiCamera()
	{
		if (!Application.isMobilePlatform || Screen.width <= 0 || Screen.height <= 0)
		{
			return;
		}
		if (safeAreaUiCamera == null)
		{
			safeAreaUiCamera = UICamera.mainCamera;
		}
		if (safeAreaUiCamera == null || !safeAreaUiCamera.orthographic || safeAreaUiCamera.targetTexture != null)
		{
			return;
		}
		Rect safeArea = Screen.safeArea;
		if (safeArea.width <= 0f || safeArea.height <= 0f)
		{
			return;
		}
		// NGUI anchors are camera-relative. Restrict its viewport to the Android
		// safe region so anchored HUD labels, prompts, and game-over screens all
		// stay clear of rounded corners and cutouts without scaling the 3D camera.
		Rect desired = new Rect(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height,
			safeArea.width / Screen.width, safeArea.height / Screen.height);
		if (safeAreaUiCamera.rect != desired) safeAreaUiCamera.rect = desired;
	}

	private void ClearEdges()
	{
		for (int i = 0; i < Count; i++)
		{
			down[i] = false;
			up[i] = false;
		}
	}

	private void OnGUI()
	{
		if (Event.current.type != EventType.Repaint || circle == null || MobilePerformanceSettings.IsOpen || !(GameplayControlsVisible || MenuControlsVisible || SequenceControlsVisible))
		{
			return;
		}
		if (labelStyle == null)
		{
			labelStyle = new GUIStyle(GUI.skin.label);
			labelStyle.alignment = TextAnchor.MiddleCenter;
			labelStyle.fontStyle = FontStyle.Bold;
			labelStyle.wordWrap = false;
			labelStyle.normal.textColor = Color.white;
		}
		float num = (float)Screen.height;
		for (int i = 0; i < Count; i++)
		{
			if (!ButtonVisible(i)) continue;
			float num2 = radii[i];
			Rect rect = new Rect(centers[i].x - num2, num - centers[i].y - num2, num2 * 2f, num2 * 2f);
			string mobileLabel = MobileLabel(i);
			float labelScale = (i == 7) ? 0.22f : (mobileLabel.Length > 4 ? 0.17f : (mobileLabel.Length > 3 ? 0.22f : 0.28f));
			labelStyle.fontSize = Mathf.Max(10, (int)(unit * labelScale));
			bool activeButton = (i == 5 && SprintEnabled) || (i == Gear && WeaponMenuOpen);
			GUI.color = (activeButton ? new Color(0.35f, 1f, 0.55f, 0.9f) : new Color(1f, 1f, 1f, held[i] ? Mathf.Min(1f, ButtonOpacity + 0.35f) : ButtonOpacity));
			GUI.DrawTexture(rect, circle);
			GUI.color = Color.white;
			GUI.Label(rect, mobileLabel, labelStyle);
		}
		if ((GameplayControlsVisible || MenuControlsVisible || SequenceControlsVisible) && stickFinger != -1)
		{
			GUI.color = new Color(1f, 1f, 1f, ButtonOpacity * 0.6f);
			GUI.DrawTexture(new Rect(stickCenter.x - stickRadius, num - stickCenter.y - stickRadius, stickRadius * 2f, stickRadius * 2f), circle);
			GUI.color = new Color(1f, 1f, 1f, ButtonOpacity + 0.3f);
			Vector2 vector = stickCenter + stickKnob * stickRadius;
			float num3 = stickRadius * 0.45f;
			GUI.DrawTexture(new Rect(vector.x - num3, num - vector.y - num3, num3 * 2f, num3 * 2f), circle);
			GUI.color = Color.white;
		}
		if (inGame && !MenuControlsVisible && MobilePerformanceSettings.ShowFps)
		{
			DrawFps();
		}
		if (GameplayControlsVisible && MobilePerformanceSettings.ShowMemory)
		{
			GUIStyle memoryStyle = new GUIStyle(labelStyle);
			memoryStyle.fontSize = Mathf.Clamp(Screen.height / 60, 11, 18);
			memoryStyle.normal.textColor = Color.white;
			memoryStyle.fontStyle = FontStyle.Normal;
			Rect safeArea = Screen.safeArea;
			float padding = Mathf.Clamp(Mathf.Min(safeArea.width, safeArea.height) * 0.025f, 10f, 28f);
			GUI.Label(new Rect(safeArea.xMin + padding, Screen.height - safeArea.yMax + padding + MobilePerformanceSettings.FpsHeight, 160f, 24f), MobilePerformanceSettings.AllocatedMemoryMb + " MB", memoryStyle);
		}
		string diagnosticSummary = MobilePerformanceSettings.DiagnosticsSummary;
		if (GameplayControlsVisible && MobilePerformanceSettings.ShowFrameTimes && diagnosticSummary != null)
		{
			Rect safeArea = Screen.safeArea;
			float padding = Mathf.Clamp(Mathf.Min(safeArea.width, safeArea.height) * 0.025f, 10f, 28f);
			float y = Screen.height - safeArea.yMax + padding;
			if (MobilePerformanceSettings.ShowFps) y += MobilePerformanceSettings.FpsHeight;
			if (MobilePerformanceSettings.ShowMemory) y += 24f;
			if (diagnosticsStyle == null)
			{
				diagnosticsStyle = new GUIStyle(GUI.skin.box);
				diagnosticsStyle.alignment = TextAnchor.UpperLeft;
				diagnosticsStyle.normal.textColor = Color.white;
			}
			diagnosticsStyle.fontSize = Mathf.Clamp(Screen.height / 64, 10, 20);
			GUI.Box(new Rect(safeArea.xMin + padding, y, Mathf.Min(safeArea.width - 2f * padding,
				diagnosticsStyle.fontSize * 42f), diagnosticsStyle.fontSize * 6f), diagnosticSummary, diagnosticsStyle);
		}
	}

	private static bool StoreActionAvailable
	{
		get { return GameplayControlsVisible && player != null && player.WeaponMenu != null && (player.Equipped > 0 || player.PickUp != null) && (player.CanMove || (player.Chased && !player.Sprayed)); }
	}

	private static bool GearActionAvailable
	{
		get { return GameplayControlsVisible && player != null && player.WeaponMenu != null && ((player.CanMove && !player.Aiming) || (player.Chased && !player.Sprayed)); }
	}

	private static void ToggleWeaponMenu()
	{
		if (!GearActionAvailable) return;
		WeaponMenuScript menu = player.WeaponMenu;
		if (menu.Show)
		{
			menu.Show = false;
			return;
		}
		if (player.Aiming) return;
		player.EmptyHands();
		menu.KeyboardShow = false;
		menu.Panel.enabled = true;
		menu.Selected = 1;
		menu.Button.localPosition = new Vector3(-340f, 0f, 0f);
		menu.Show = true;
		menu.UpdateSprites();
	}

	private static string MobileLabel(int index)
	{
		switch (index)
		{
		case 0:
			if (yanvania) return "JUMP";
			if (miyuki) return "FIRE";
			if (homeScene && !MenuControlsVisible) return "USE";
			if (CutsceneSkipVisible) return "SKIP";
			if (MenuControlsVisible) return "SELECT";
			if (SequenceControlsVisible) return "OK";
			return "USE";
		case 1: return "BACK";
		case 2: if (yanvania) return "ATTACK"; if (MenuControlsVisible || SequenceControlsVisible) return "X"; return "HIT";
		case 3: if (MenuControlsVisible || SequenceControlsVisible) return "Y"; return "ACT";
		case 4:
			if (MenuControlsVisible) return "RB";
			return player != null && player.Aiming ? "PHOTO" : "LAUGH";
		case 5: if (miyuki) return "SLOW"; if (MenuControlsVisible) return "LB"; return "RUN";
		case 6: return "SNEAK";
		case 7:
			if (MenuControlsVisible) return phone.MainMenu.activeInHierarchy && !phone.Quitting ? "CLOSE" : "BACK";
			if (miyuki) return "PAUSE";
			return "MENU";
		case 8: return "AIM";
		case 9: return player != null && player.EquippedWeapon != null && player.EquippedWeapon.Concealable ? "STORE" : "DROP";
		case 10: return "GEAR";
		case 11: return "UP";
		case 12: return "DOWN";
		case 13: return "LEFT";
		case 14: return "RIGHT";
		case MapButton: return MenuControlsVisible ? "EXIT" : "MAP";
		case Guide: return "GUIDE";
		default: return "";
		}
	}

	private static GUIStyle fpsStyle, fpsShadow;
	private static string fpsText;
	private static int lastFps = -1;

	private static void DrawFps()
	{
		int fps = Time.unscaledDeltaTime > 0f ? Mathf.RoundToInt(1f / Time.unscaledDeltaTime) : 0;
		if (fpsStyle == null)
		{
			fpsStyle = new GUIStyle(GUI.skin.label);
			fpsShadow = new GUIStyle(fpsStyle);
			fpsShadow.normal.textColor = new Color(0f, 0f, 0f, .6f);
			fpsShadow.fontStyle = FontStyle.Bold;
		}
		if (fps != lastFps)
		{
			lastFps = fps;
			fpsText = "FPS: " + fps;
		}
		GUIStyle style = fpsStyle;
		style.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 50f * MobilePerformanceSettings.FpsSize), 14, 32);
		style.fontStyle = FontStyle.Bold;
		style.stretchWidth = false;
		Rect safeArea = Screen.safeArea;
		float padding = Mathf.Clamp(Mathf.Min(safeArea.width, safeArea.height) * 0.025f, 10f, 28f);
		float width = Mathf.Max(120f, style.fontSize * 6f);
		float height = Mathf.Max(32f, style.fontSize * 1.8f);
		int position = MobilePerformanceSettings.FpsPosition;
		float x = (position == 1 || position == 3) ? safeArea.xMax - padding - width : safeArea.xMin + padding;
		float y = (position == 2 || position == 3) ? Screen.height - safeArea.yMin - padding - height : Screen.height - safeArea.yMax + padding;
		Rect rect = new Rect(x, y, width, height);
		fpsShadow.fontSize = style.fontSize;
		GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), fpsText, fpsShadow);
		style.normal.textColor = Color.white;
		GUI.Label(rect, fpsText, style);
	}
}
