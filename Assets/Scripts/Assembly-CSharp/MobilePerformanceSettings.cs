using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MobilePerformanceSettings : MonoBehaviour
{
    private bool open, showFps, showMemory, showFrameTimes, saved;
    private int fpsPosition;
    private float controlsSize, controlsOpacity, controlsInset;
    private bool leftHanded, batterySaver;
    private float buttonInset, horizontalLook, verticalLook, lookSmoothing;
    public static bool LeftHanded => instance != null && instance.leftHanded;
    public static float ButtonInset => instance != null ? instance.buttonInset : 0f;
    public static float HorizontalLook => instance != null ? instance.horizontalLook : 1f;
    public static float VerticalLook => instance != null ? instance.verticalLook : 1f;
    public static float LookSmoothing(float original) => instance != null && instance.lookSmoothing >= 0f
        ? instance.lookSmoothing : original;
    private float stickSize, stickDeadzone;
    private bool holdToSprint;
    public static float StickSize => instance != null ? instance.stickSize : 1f;
    public static float StickDeadzone => instance != null ? instance.stickDeadzone : .15f;
    public static bool HoldToSprint => instance != null && instance.holdToSprint;
    public static float ControlsSize => instance != null ? instance.controlsSize : 1f;
    public static float ControlsInset => instance != null ? instance.controlsInset : 0f;
    private float fpsSize = 1f;
    private static MobilePerformanceSettings instance;
    private MobilePerformanceDiagnostics diagnostics;
    private bool reportCopied;
    private SettingsScript settingsPage;
    private static bool PhoneSettingsVisible { get { return instance != null && instance.settingsPage != null && instance.settingsPage.gameObject.activeInHierarchy; } }
    public static bool IsOpen { get { return instance != null && instance.open && PhoneSettingsVisible; } }
    public static bool ShowFps { get { return instance == null || instance.showFps; } }
    public static bool ShowMemory { get { return instance != null && instance.showMemory; } }
    public static bool ShowFrameTimes { get { return instance != null && instance.showFrameTimes; } }
    public static string DiagnosticsSummary => instance?.diagnostics?.Summary;
    public static int FpsPosition { get { return instance == null ? 0 : instance.fpsPosition; } }
    public static float FpsSize { get { return instance == null ? 1f : instance.fpsSize; } }
    public static float FpsHeight { get { return Mathf.Clamp(Screen.height / 50f * FpsSize, 14f, 32f) * 1.8f; } }
    public static long AllocatedMemoryMb { get { return UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576; } }
    public static bool OwnsTouch(Vector2 touch) { if (instance == null || !PhoneSettingsVisible) return false; float s = Mathf.Max(.5f,Screen.height/540f); Vector2 point = new Vector2(touch.x/s,(Screen.height-touch.y)/s); return IsOpen || instance.SettingsRect.Contains(point); }
    private Rect SettingsRect { get { float s=Mathf.Max(.5f,Screen.height/540f); Rect safe=Screen.safeArea; return new Rect((safe.xMin+safe.width*.5f)/s-76,(Screen.height-safe.yMax)/s+8,152,38); } }
    private float scale, distance, volume;
    private int cap, texture, aa, shadows, preset;
    private int drawDistance;
    private bool disableBloom, disablePostAliasing;
    private Vector2 scroll;
    private int tab;
    private static readonly string[] tabs = { "Graphics", "Controls", "Support" };
    private readonly int[] caps = {30,60,90,120,-1};
    private readonly string[] presets = {"Potato","Low","Balanced","High","Ultra","Custom"};
    private readonly string[] limits = {"30","60","90","120","Display"};
    private readonly string[] samples = {"Off","2x","4x","8x"};
    private int originalWidth, originalHeight;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        var go = new GameObject("MobilePerformanceSettings");
        DontDestroyOnLoad(go);
        go.AddComponent<MobilePerformanceSettings>();
    }
    private void Awake()
    {
        instance = this;
        FindPhoneSettingsPage();
        int nativeShort = Mathf.Min(Screen.currentResolution.width, Screen.currentResolution.height);
        int nativeLong = Mathf.Max(Screen.currentResolution.width, Screen.currentResolution.height);
        originalWidth = Screen.width >= Screen.height ? nativeLong : nativeShort;
        originalHeight = Screen.width >= Screen.height ? nativeShort : nativeLong;
        if (originalWidth <= 0 || originalHeight <= 0) { originalWidth = Screen.width; originalHeight = Screen.height; }
        saved = PlayerPrefs.GetInt("Mobile.SettingsSaved",0)!=0;
        scale = PlayerPrefs.GetFloat("Mobile.Scale",Mathf.Min(1f,720f/Mathf.Min(originalWidth,originalHeight)));
        distance = PlayerPrefs.GetFloat("Mobile.Distance",25);
        volume = PlayerPrefs.GetFloat("Mobile.Volume",1);
        cap = Mathf.Clamp(PlayerPrefs.GetInt("Mobile.Cap",1),0,4);
        texture = Mathf.Clamp(PlayerPrefs.GetInt("Mobile.Texture",1),0,3);
        aa = Mathf.Clamp(PlayerPrefs.GetInt("Mobile.AA",0),0,3);
        shadows = Mathf.Clamp(PlayerPrefs.GetInt("Mobile.Shadows",0),0,2);
        preset = Mathf.Clamp(PlayerPrefs.GetInt("Mobile.Preset",5),0,5);
        showFps = PlayerPrefs.GetInt("Mobile.FPS",1)!=0;
        showMemory = PlayerPrefs.GetInt("Mobile.Memory",0)!=0;
        showFrameTimes = PlayerPrefs.GetInt("Mobile.FrameTimes",0)!=0;
        fpsPosition = Mathf.Clamp(PlayerPrefs.GetInt("Mobile.FPSPosition",0),0,3);
        fpsSize = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.FPSSize",1f),.75f,1.6f);
        controlsSize = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.ControlsSize", 1f), .75f, 1.15f);
        controlsInset = Mathf.Clamp01(PlayerPrefs.GetFloat("Mobile.ControlsInset", 0f));
        controlsOpacity = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.ControlsOpacity", .35f), .15f, .9f);
        stickSize = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.StickSize", 1f), .7f, 1.4f);
        stickDeadzone = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.StickDeadzone", .15f), .05f, .35f);
        holdToSprint = PlayerPrefs.GetInt("Mobile.HoldToSprint", 0) != 0;
        leftHanded = PlayerPrefs.GetInt("Mobile.LeftHanded", 0) != 0;
        batterySaver = PlayerPrefs.GetInt("Mobile.BatterySaver", 0) != 0;
        buttonInset = Mathf.Clamp01(PlayerPrefs.GetFloat("Mobile.ButtonInset", 0f));
        horizontalLook = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.HorizontalLook", 1f), .5f, 2f);
        verticalLook = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.VerticalLook", 1f), .5f, 2f);
        lookSmoothing = Mathf.Clamp(PlayerPrefs.GetFloat("Mobile.LookSmoothing", -1f), -1f, .24f);
        MobileControls.ButtonOpacity = controlsOpacity;
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (saved) { Apply(); ApplyResolution(); }
        StartCoroutine(ApplyAfterStart());
    }
    private void OnDestroy()
    {
        diagnostics?.Dispose();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            diagnostics?.Reset();
            MobileSupportCapture.AddGameplayFrame(0f, false);
        }
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { open=false; diagnostics?.Reset(); FindPhoneSettingsPage(); StartCoroutine(ApplyAfterStart()); }
    private void FindPhoneSettingsPage()
    {
        settingsPage = null;
        SettingsScript[] pages = Resources.FindObjectsOfTypeAll<SettingsScript>();
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null && pages[i].gameObject.scene.IsValid())
            {
                settingsPage = pages[i];
                return;
            }
        }
    }
    private IEnumerator ApplyAfterStart() { yield return null; if (saved) { Apply(); } }
    private void Update()
    {
        // This panel belongs to the in-game phone Settings page. Close it when
        // that page is dismissed so no touch or gameplay input remains captured.
        if (!PhoneSettingsVisible) open = false;
        bool gameplay = MobileControls.IsGameplayActive;
        MobileSupportCapture.AddGameplayFrame(Time.unscaledDeltaTime, gameplay);
        if (!showFrameTimes && !MobileSupportCapture.Enabled)
        {
            diagnostics?.Dispose();
            diagnostics = null;
        }
        else if (gameplay)
        {
            if (diagnostics == null) diagnostics = new MobilePerformanceDiagnostics();
            diagnostics.AddFrame(Time.unscaledDeltaTime, Time.unscaledTime);
        }
    }
    private void Apply()
    {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=batterySaver?30:cap==4?Mathf.Max(30,Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)):caps[cap];
        QualitySettings.globalTextureMipmapLimit=texture;
        QualitySettings.antiAliasing=aa==0?0:1<<aa;
        QualitySettings.shadows=(ShadowQuality)shadows;
        QualitySettings.shadowDistance=distance;
        ApplyGameShadowSetting();
        AudioListener.volume=volume;
    }
    private void ApplyGameShadowSetting()
    {
        // The game's quality manager also gates the directional light through
        // OptionGlobals. Keep that switch aligned with the Android preset.
        if (settingsPage == null || settingsPage.QualityManager == null) return;
        OptionGlobals.DisableShadows = shadows == 0;
        settingsPage.QualityManager.UpdateShadows();
    }
    private void ApplyGamePerformancePreset()
    {
        if (settingsPage == null || settingsPage.QualityManager == null) return;
        QualityManagerScript quality = settingsPage.QualityManager;
        // These are the game's existing distance/animation/particle controls.
        // They lower work at distance while keeping every student active.
        OptionGlobals.DrawDistance = drawDistance;
        OptionGlobals.DisableBloom = disableBloom;
        OptionGlobals.DisablePostAliasing = disablePostAliasing;
        if (preset < 5)
        {
            OptionGlobals.LowDetailStudents = new int[] { 1, 1, 1, 0, 0 }[preset];
            OptionGlobals.DisableFarAnimations = new int[] { 1, 2, 4, 8, 0 }[preset];
            OptionGlobals.ParticleCount = preset < 2 ? 1 : (preset == 2 ? 2 : 3);
        }
        quality.UpdateDrawDistance();
        quality.UpdateFog();
        quality.UpdateAnims();
        quality.UpdateLowDetailStudents();
        quality.UpdateParticles();
        quality.UpdateBloom();
        quality.UpdatePostAliasing();
    }
    private void ApplyResolution()
    {
        // Player Settings uses a 640 DPI FixedDPI base; compensate for the
        // device density to apply the selected fraction of native resolution.
        float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
        QualitySettings.resolutionScalingFixedDPIFactor = Mathf.Clamp01(scale * dpi / 640f);
    }
    private void Save()
    {
        saved=true; PlayerPrefs.SetInt("Mobile.SettingsSaved",1);
        Apply();
        ApplyGamePerformancePreset();
        ApplyResolution();
        if (settingsPage != null) settingsPage.UpdateText();
        MobileControls.ButtonOpacity = controlsOpacity;
        PlayerPrefs.SetFloat("Mobile.ControlsSize", controlsSize);
        PlayerPrefs.SetFloat("Mobile.ControlsOpacity", controlsOpacity);
        PlayerPrefs.SetFloat("Mobile.ControlsInset", controlsInset);
        PlayerPrefs.SetFloat("Mobile.ButtonInset", buttonInset);
        PlayerPrefs.SetInt("Mobile.LeftHanded", leftHanded ? 1 : 0);
        PlayerPrefs.SetInt("Mobile.BatterySaver", batterySaver ? 1 : 0);
        PlayerPrefs.SetFloat("Mobile.HorizontalLook", horizontalLook);
        PlayerPrefs.SetFloat("Mobile.VerticalLook", verticalLook);
        PlayerPrefs.SetFloat("Mobile.LookSmoothing", lookSmoothing);
        PlayerPrefs.SetFloat("Mobile.StickSize", stickSize);
        PlayerPrefs.SetFloat("Mobile.StickDeadzone", stickDeadzone);
        PlayerPrefs.SetInt("Mobile.HoldToSprint", holdToSprint ? 1 : 0);
        PlayerPrefs.SetFloat("Mobile.Scale",scale); PlayerPrefs.SetFloat("Mobile.Distance",distance); PlayerPrefs.SetFloat("Mobile.Volume",volume);
        PlayerPrefs.SetInt("Mobile.Cap",cap); PlayerPrefs.SetInt("Mobile.Texture",texture); PlayerPrefs.SetInt("Mobile.AA",aa); PlayerPrefs.SetInt("Mobile.Shadows",shadows); PlayerPrefs.SetInt("Mobile.Preset",preset);
        PlayerPrefs.SetInt("Mobile.FPS",showFps?1:0); PlayerPrefs.SetInt("Mobile.Memory",showMemory?1:0);
        PlayerPrefs.SetInt("Mobile.FrameTimes",showFrameTimes?1:0);
        PlayerPrefs.SetInt("Mobile.FPSPosition",fpsPosition); PlayerPrefs.SetFloat("Mobile.FPSSize",fpsSize); PlayerPrefs.Save();
    }
    private void SetPreset(int p)
    {
        preset=p; if(p==5)return;
        scale=new float[]{.5f,.65f,.8f,1f,1f}[p];
        texture=new int[]{3,2,1,0,0}[p];
        shadows=p<2?0:p==2?1:2; aa=p<3?0:p-2; cap=p<2?0:1;
        distance=new float[]{15,30,50,80,120}[p];
        drawDistance = new[] { 40, 60, 90, 130, 180 }[p];
        disableBloom = disablePostAliasing = p < 3;
    }
    private void OnGUI()
    {
        float s=Mathf.Max(.5f,Screen.height/540f);
        Matrix4x4 previousMatrix=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(s,s,1));
        if (!PhoneSettingsVisible) { GUI.matrix=previousMatrix; return; }
        if(GUI.Button(SettingsRect,open?"Close mobile settings":"Mobile performance")) {
            open = !open;
            if (open)
            {
                drawDistance = Mathf.Clamp(OptionGlobals.DrawDistance, 10, 350);
                disableBloom = OptionGlobals.DisableBloom;
                disablePostAliasing = OptionGlobals.DisablePostAliasing;
            }
        }
        if(!open){GUI.matrix=previousMatrix;return;}
        Rect safe=Screen.safeArea;
        float safeX=safe.xMin/s, safeWidth=safe.width/s;
        float panelWidth=Mathf.Max(120,Mathf.Min(500,safeWidth-16));
        float panelHeight=Mathf.Max(120,Mathf.Min(480,safe.height/s-68));
        Rect panelRect = new Rect(Mathf.Max(safeX+8,safeX+safeWidth/2-panelWidth/2),(Screen.height-safe.yMax)/s+52,panelWidth,panelHeight);
        GUILayout.BeginArea(panelRect,GUI.skin.box);
        Rect closeRect = new Rect(panelWidth-112,4,104,34);
        if (GUI.Button(closeRect,"Apply & close")) { Save(); open=false; }
        GUILayout.Space(40);
        int selectedTab = GUILayout.SelectionGrid(tab, tabs, tabs.Length, GUILayout.Height(35));
        if (selectedTab != tab)
        {
            tab = selectedTab;
            scroll = Vector2.zero;
        }
        scroll=GUILayout.BeginScrollView(scroll);
        if (tab == 0) DrawGraphics();
        else if (tab == 1) DrawControls();
        else DrawSupport();
        if (GUILayout.Button("Reset mobile settings", GUILayout.Height(42)))
        {
            SetPreset(5);
            scale=Mathf.Clamp(720f/Mathf.Max(1,Mathf.Min(originalWidth,originalHeight)),.5f,1f);
            drawDistance=50; disableBloom=disablePostAliasing=true;
            distance=25f; volume=1f; cap=1; texture=1; aa=0; shadows=0;
            controlsSize=1f; controlsInset=0f; controlsOpacity=.35f;
            stickSize=1f; stickDeadzone=.15f; holdToSprint=false;
            leftHanded=false; batterySaver=false; buttonInset=0f;
            horizontalLook=verticalLook=1f; lookSmoothing=-1f;
            showFps=true; showMemory=false; showFrameTimes=false; fpsPosition=0; fpsSize=1f;
        }
        if(GUILayout.Button("Apply and save",GUILayout.Height(42))) { Save(); open=false; }
        GUILayout.EndScrollView(); GUILayout.EndArea(); GUI.matrix=previousMatrix;
    }
    private void DrawGraphics()
    {
        int p=GUILayout.SelectionGrid(preset,presets,3,GUILayout.Height(64)); if(p!=preset)SetPreset(p);
        GUILayout.Label("Render resolution: "+Mathf.RoundToInt(scale*100)+"%");
        float newScale=GUILayout.HorizontalSlider(scale,.5f,1f); if(!Mathf.Approximately(newScale,scale))preset=5; scale=newScale;
        batterySaver = GUILayout.Toggle(batterySaver, "Battery saver (30 FPS cap)");
        GUILayout.Label("FPS limit"); cap=GUILayout.SelectionGrid(cap,limits,5,GUILayout.Height(32));
        GUILayout.Label("Texture quality"); texture=GUILayout.SelectionGrid(texture,new[]{"Full","Half","Quarter","Eighth"},4,GUILayout.Height(32));
        GUILayout.Label("Anti-aliasing"); aa=GUILayout.SelectionGrid(aa,samples,4,GUILayout.Height(32));
        GUILayout.Label("Shadows"); shadows=GUILayout.SelectionGrid(shadows,new[]{"Off","Hard","Soft"},3,GUILayout.Height(32));
        GUILayout.Label("Shadow distance: "+Mathf.RoundToInt(distance)); distance=GUILayout.HorizontalSlider(distance,10,150);
        GUILayout.Label("Render distance: " + drawDistance + " m");
        drawDistance = Mathf.RoundToInt(GUILayout.HorizontalSlider(drawDistance, 10, 350));
        disableBloom = !GUILayout.Toggle(!disableBloom, "Bloom");
        disablePostAliasing = !GUILayout.Toggle(!disablePostAliasing, "Post-process anti-aliasing");
        GUILayout.Label("Master volume: "+Mathf.RoundToInt(volume*100)+"%"); volume=GUILayout.HorizontalSlider(volume,0,1);
    }

    private void DrawControls()
    {
        leftHanded = GUILayout.Toggle(leftHanded, "Left-handed layout");
        GUILayout.Label("Action buttons inward");
        buttonInset = GUILayout.HorizontalSlider(buttonInset, 0f, 1f);
        GUILayout.Label("Horizontal touch sensitivity: " + Mathf.RoundToInt(horizontalLook * 100) + "%");
        horizontalLook = GUILayout.HorizontalSlider(horizontalLook, .5f, 2f);
        GUILayout.Label("Vertical touch sensitivity: " + Mathf.RoundToInt(verticalLook * 100) + "%");
        verticalLook = GUILayout.HorizontalSlider(verticalLook, .5f, 2f);
        bool customSmoothing = lookSmoothing >= 0f;
        if (GUILayout.Toggle(customSmoothing, "Adjust camera smoothing"))
        {
            GUILayout.Label("Camera smoothing: " + Mathf.RoundToInt(Mathf.Max(0f, lookSmoothing) * 1000f) + " ms");
            lookSmoothing = GUILayout.HorizontalSlider(customSmoothing ? lookSmoothing : .08f, 0f, .24f);
        }
        else lookSmoothing = -1f;
        GUILayout.Label("Control size: "+Mathf.RoundToInt(controlsSize*100)+"%");
        controlsSize=GUILayout.HorizontalSlider(controlsSize,.75f,1.15f);
        GUILayout.Label("Control opacity: "+Mathf.RoundToInt(controlsOpacity*100)+"%");
        controlsOpacity=GUILayout.HorizontalSlider(controlsOpacity,.15f,.9f);
        GUILayout.Label("Controls above bottom edge");
        controlsInset=GUILayout.HorizontalSlider(controlsInset,0f,1f);
        GUILayout.Label("Joystick size: " + Mathf.RoundToInt(stickSize * 100) + "%");
        stickSize = GUILayout.HorizontalSlider(stickSize, .7f, 1.4f);
        GUILayout.Label("Joystick deadzone: " + Mathf.RoundToInt(stickDeadzone * 100) + "%");
        stickDeadzone = GUILayout.HorizontalSlider(stickDeadzone, .05f, .35f);
        holdToSprint = GUILayout.Toggle(holdToSprint, "Hold Run to sprint");
        showFps=GUILayout.Toggle(showFps,"Show FPS"); showMemory=GUILayout.Toggle(showMemory,"Show allocated memory");
        GUILayout.Label("FPS position");
        fpsPosition=GUILayout.SelectionGrid(fpsPosition,new[]{"Top left","Top right","Bottom left","Bottom right"},2,GUILayout.Height(52));
        GUILayout.Label("FPS size: "+Mathf.RoundToInt(fpsSize*100)+"%"); fpsSize=GUILayout.HorizontalSlider(fpsSize,.75f,1.6f);
    }

    private void DrawSupport()
    {
        showFrameTimes = GUILayout.Toggle(showFrameTimes, "Show gameplay diagnostics");
        bool support = GUILayout.Toggle(MobileSupportCapture.Enabled, "Record recent errors and scene loads");
        if (support != MobileSupportCapture.Enabled) MobileSupportCapture.SetEnabled(support);
        if (support)
        {
            GUILayout.Label(MobileSupportCapture.BenchmarkStatus);
            if (MobileSupportCapture.LatestError != null) GUILayout.Label(MobileSupportCapture.LatestError);
            if (GUILayout.Button("Start 60-second gameplay benchmark", GUILayout.Height(36)))
            {
                MobileSupportCapture.StartBenchmark();
            }
            if (GUILayout.Button("Cancel benchmark", GUILayout.Height(36)))
            {
                MobileSupportCapture.CancelBenchmark("Benchmark idle");
            }
        }
        if (support || (showFrameTimes && diagnostics?.Summary != null))
        {
            if (GUILayout.Button(reportCopied ? "Copy report again" : "Copy diagnostic report", GUILayout.Height(36)))
            {
                string performance = diagnostics?.Summary != null ? diagnostics.CreateReport() : null;
                GUIUtility.systemCopyBuffer = MobileSupportCapture.CreateReport(performance);
                reportCopied = true;
            }
        }
    }
}
