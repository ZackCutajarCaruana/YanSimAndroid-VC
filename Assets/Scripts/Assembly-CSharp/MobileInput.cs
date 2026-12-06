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

	private const int Count = 9;
	private const int LT = 8;
	private static readonly string[] Names = new string[Count] { "A", "B", "X", "Y", "RB", "LB", "RS", "Start", "LT" };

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
	private static YandereScript player;
	private static TutorialWindowScript tutorial;

	private Vector2[] centers = new Vector2[Count];
	private float[] radii = new float[Count];
	private float unit;
	private float stickRadius;
	private int lastW;
	private int lastH;
	private Texture2D circle;
	private GUIStyle labelStyle;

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
		get { return sprintEnabled; }
	}

	private static bool PhoneMenuOpen
	{
		get { return player != null && player.PauseScreen != null && player.PauseScreen.Show; }
	}

	private static bool TutorialOpen
	{
		get { return tutorial != null && tutorial.Show; }
	}

	private static bool GameplayControlsVisible
	{
		get { return active && inGame && Time.timeScale > 0.1f && !PhoneMenuOpen && !TutorialOpen; }
	}

	private static bool MenuControlsVisible
	{
		get { return active && inGame && Time.timeScale > 0.1f && PhoneMenuOpen; }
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
		if (!active || !(GameplayControlsVisible || MenuControlsVisible))
		{
			return 0f;
		}
		switch (name)
		{
		case "Horizontal":
		case "VaniaHorizontal":
			return stick.x;
		case "Vertical":
		case "VaniaVertical":
			return stick.y;
		case "Mouse X":
			return look.x;
		case "Mouse Y":
			return look.y;
		case "LT":
			return held[LT] ? 1f : 0f;
		default:
			return 0f;
		}
	}

	private static int IndexOf(string name)
	{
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
		BuildCircle();
		Layout();
	}

	private void OnDestroy()
	{
		active = false;
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			ReleaseAll();
			PlayerPrefs.Save();
		}
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		// Gameplay-only behaviour (camera drag, mouse masking) is on only when the
		// player character exists in the scene.
		player = Object.FindObjectOfType<YandereScript>();
		inGame = player != null;
		tutorial = inGame && player.StudentManager != null ? player.StudentManager.TutorialWindow : null;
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
		float num = safeArea.xMax;
		float num2 = safeArea.height;
		unit = Mathf.Min(num2 * 0.13f, safeArea.width * 0.18f);
		stickRadius = Mathf.Min(num2 * 0.12f, unit * 0.95f);
		float num3 = unit;
		centers[0] = new Vector2(num - 2f * num3, safeArea.yMin + 1f * num3);      // A
		centers[1] = new Vector2(num - 0.9f * num3, safeArea.yMin + 2.1f * num3);  // B
		centers[2] = new Vector2(num - 3.1f * num3, safeArea.yMin + 2.1f * num3);  // X
		centers[3] = new Vector2(num - 2f * num3, safeArea.yMin + 3.2f * num3);    // Y
		centers[4] = new Vector2(num - 0.9f * num3, safeArea.yMin + 3.5f * num3);  // RB
		centers[5] = new Vector2(num - 4.3f * num3, safeArea.yMin + 2.2f * num3);  // Run (LB)
		centers[6] = new Vector2(num - 4.3f * num3, safeArea.yMin + 1f * num3);    // Crouch (RS)
		centers[7] = new Vector2(num - 0.7f * num3, safeArea.yMax - 0.7f * num3); // Start
		centers[8] = new Vector2(num - 3.1f * num3, safeArea.yMin + 3.5f * num3); // Aim (LT)
		for (int i = 0; i < Count; i++)
		{
			radii[i] = ((i == 7) ? 0.35f : 0.5f) * num3;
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

	private int HitButton(Vector2 pos)
	{
		for (int i = 0; i < Count; i++)
		{
			if (TutorialOpen && i != 0 && i != 1)
			{
				continue;
			}
			if (MenuControlsVisible && i != 0 && i != 1 && i != 7)
			{
				continue;
			}
			if (fingers[i] == -1 && Vector2.Distance(pos, centers[i]) <= radii[i] * 1.2f)
			{
				return i;
			}
		}
		return -1;
	}

	private void Update()
	{
		if (MobilePerformanceSettings.IsOpen) { ReleaseAll(); return; }
		if (Screen.width != lastW || Screen.height != lastH)
		{
			Layout();
		}
		look = Vector2.zero;
		float num = ((Screen.dpi > 0f) ? (160f / Screen.dpi) : 0.5f) * 0.25f * LookSensitivity;
		bool flag = GameplayControlsVisible;
		bool menu = MenuControlsVisible;
		bool inputEnabled = flag || menu || TutorialOpen;
		if (!flag)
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
			if (touch.phase == TouchPhase.Began)
			{
				if (!inputEnabled || MobilePerformanceSettings.OwnsTouch(touch.position))
				{
					continue;
				}
				int num3 = HitButton(touch.position);
				if (num3 >= 0)
				{
					if (num3 == 5 && !TutorialOpen)
					{
						sprintEnabled = !sprintEnabled;
						down[num3] = true;
						continue;
					}
					fingers[num3] = fingerId;
					held[num3] = true;
					down[num3] = true;
				}
				else if ((flag || (menu && touch.position.y < (float)Screen.height * 0.45f)) && stickFinger == -1 && touch.position.x < (float)Screen.width * 0.4f)
				{
					stickFinger = fingerId;
					stickCenter = touch.position;
					stick = Vector2.zero;
					stickKnob = Vector2.zero;
				}
				else if (lookFinger == -1 && flag && touch.position.x >= (float)Screen.width * 0.4f)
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
					stick = ((vector.magnitude < 0.15f) ? Vector2.zero : vector);
				}
				if (lookFinger == fingerId && flag)
				{
					look += touch.deltaPosition * num;
				}
			}
		}
	}

	private void LateUpdate()
	{
		for (int i = 0; i < Count; i++)
		{
			down[i] = false;
			up[i] = false;
		}
	}

	private void OnGUI()
	{
		if (circle == null || MobilePerformanceSettings.IsOpen || !(GameplayControlsVisible || MenuControlsVisible || TutorialOpen))
		{
			return;
		}
		if (labelStyle == null)
		{
			labelStyle = new GUIStyle(GUI.skin.label);
			labelStyle.alignment = TextAnchor.MiddleCenter;
			labelStyle.fontStyle = FontStyle.Bold;
			labelStyle.normal.textColor = Color.white;
		}
		float num = (float)Screen.height;
		for (int i = 0; i < Count; i++)
		{
			if (TutorialOpen && i != 0 && i != 1)
			{
				continue;
			}
			if (MenuControlsVisible && i != 0 && i != 1 && i != 7)
			{
				continue;
			}
			if (!TutorialOpen && !MenuControlsVisible && !GameplayControlsVisible)
			{
				continue;
			}
			float num2 = radii[i];
			Rect rect = new Rect(centers[i].x - num2, num - centers[i].y - num2, num2 * 2f, num2 * 2f);
			labelStyle.fontSize = Mathf.Max(10, (int)(unit * ((i == 7) ? 0.22f : 0.3f)));
			GUI.color = ((i == 5 && sprintEnabled) ? new Color(0.35f, 1f, 0.55f, 0.9f) : new Color(1f, 1f, 1f, held[i] ? Mathf.Min(1f, ButtonOpacity + 0.35f) : ButtonOpacity));
			GUI.DrawTexture(rect, circle);
			GUI.color = Color.white;
			GUI.Label(rect, MobileLabel(i), labelStyle);
		}
		if ((GameplayControlsVisible || MenuControlsVisible) && stickFinger != -1)
		{
			GUI.color = new Color(1f, 1f, 1f, ButtonOpacity * 0.6f);
			GUI.DrawTexture(new Rect(stickCenter.x - stickRadius, num - stickCenter.y - stickRadius, stickRadius * 2f, stickRadius * 2f), circle);
			GUI.color = new Color(1f, 1f, 1f, ButtonOpacity + 0.3f);
			Vector2 vector = stickCenter + stickKnob * stickRadius;
			float num3 = stickRadius * 0.45f;
			GUI.DrawTexture(new Rect(vector.x - num3, num - vector.y - num3, num3 * 2f, num3 * 2f), circle);
			GUI.color = Color.white;
		}
		if (GameplayControlsVisible && MobilePerformanceSettings.ShowFps)
		{
			DrawFps();
		}
		if (GameplayControlsVisible && MobilePerformanceSettings.ShowMemory)
		{
			GUIStyle memoryStyle = new GUIStyle(labelStyle);
			memoryStyle.fontSize = Mathf.Clamp(Screen.height / 60, 11, 18);
			memoryStyle.normal.textColor = Color.white;
			memoryStyle.fontStyle = FontStyle.Normal;
			GUI.Label(new Rect(Screen.safeArea.xMin + 8f, Screen.height - Screen.safeArea.yMax + 36f, 160f, 24f), MobilePerformanceSettings.AllocatedMemoryMb + " MB", memoryStyle);
		}
	}

	private static string MobileLabel(int index)
	{
		switch (index)
		{
		case 0: return "USE";
		case 1: return "BACK";
		case 2: return "HIT";
		case 3: return "ACT";
		case 4: return "ITEM";
		case 5: return "RUN";
		case 6: return "SNEAK";
		case 7: return "MENU";
		default: return "AIM";
		}
	}

	private static void DrawFps()
	{
		int fps = Time.unscaledDeltaTime > 0f ? Mathf.RoundToInt(1f / Time.unscaledDeltaTime) : 0;
		GUIStyle style = new GUIStyle(GUI.skin.label);
		style.fontSize = Mathf.Clamp(Screen.height / 42, 14, 24);
		style.fontStyle = FontStyle.Bold;
		style.stretchWidth = false;
		Rect safeArea = Screen.safeArea;
		Rect rect = new Rect(safeArea.xMin + 8f, Screen.height - safeArea.yMax + 8f, 120f, 32f);
		style.normal.textColor = new Color(0f, 0f, 0f, 0.75f);
		GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), "FPS: " + fps, style);
		style.normal.textColor = Color.white;
		GUI.Label(rect, "FPS: " + fps, style);
	}
}
