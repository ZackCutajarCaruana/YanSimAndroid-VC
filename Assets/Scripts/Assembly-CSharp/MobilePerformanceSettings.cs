using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MobilePerformanceSettings : MonoBehaviour
{
    private bool open, showFps, showMemory, saved;
    private static MobilePerformanceSettings instance;
    private SettingsScript settingsPage;
    private static bool PhoneSettingsVisible { get { return instance != null && instance.settingsPage != null && instance.settingsPage.gameObject.activeInHierarchy; } }
    public static bool IsOpen { get { return instance != null && instance.open && PhoneSettingsVisible; } }
    public static bool ShowFps { get { return instance == null || instance.showFps; } }
    public static bool ShowMemory { get { return instance != null && instance.showMemory; } }
    public static long AllocatedMemoryMb { get { return UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576; } }
    public static bool OwnsTouch(Vector2 touch) { if (instance == null || !PhoneSettingsVisible) return false; float s = Mathf.Max(.5f,Screen.height/540f); Vector2 point = new Vector2(touch.x/s,(Screen.height-touch.y)/s); return IsOpen || instance.SettingsRect.Contains(point); }
    private Rect SettingsRect { get { float s=Mathf.Max(.5f,Screen.height/540f); Rect safe=Screen.safeArea; return new Rect((safe.xMin+safe.width*.5f)/s-76,(Screen.height-safe.yMax)/s+8,152,38); } }
    private float scale, distance, volume;
    private int cap, texture, aa, shadows, preset;
    private Vector2 scroll;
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
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (saved) { Apply(); ApplyResolution(); }
        StartCoroutine(ApplyAfterStart());
    }
    private void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; if (instance == this) instance = null; }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { open=false; FindPhoneSettingsPage(); StartCoroutine(ApplyAfterStart()); }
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
    private IEnumerator ApplyAfterStart() { yield return null; if (saved) Apply(); }
    private void Update()
    {
        // This panel belongs to the in-game phone Settings page. Close it when
        // that page is dismissed so no touch or gameplay input remains captured.
        if (!PhoneSettingsVisible) open = false;
    }
    private void Apply()
    {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=cap==4?Mathf.Max(30,Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)):caps[cap];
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
    private void ApplyResolution() { Screen.SetResolution(Mathf.Max(320,Mathf.RoundToInt(originalWidth*scale)),Mathf.Max(180,Mathf.RoundToInt(originalHeight*scale)),true); }
    private void Save()
    {
        saved=true; PlayerPrefs.SetInt("Mobile.SettingsSaved",1);
        Apply();
        ApplyResolution();
        PlayerPrefs.SetFloat("Mobile.Scale",scale); PlayerPrefs.SetFloat("Mobile.Distance",distance); PlayerPrefs.SetFloat("Mobile.Volume",volume);
        PlayerPrefs.SetInt("Mobile.Cap",cap); PlayerPrefs.SetInt("Mobile.Texture",texture); PlayerPrefs.SetInt("Mobile.AA",aa); PlayerPrefs.SetInt("Mobile.Shadows",shadows); PlayerPrefs.SetInt("Mobile.Preset",preset);
        PlayerPrefs.SetInt("Mobile.FPS",showFps?1:0); PlayerPrefs.SetInt("Mobile.Memory",showMemory?1:0); PlayerPrefs.Save();
    }
    private void SetPreset(int p)
    {
        preset=p; if(p==5)return;
        scale=new float[]{.5f,.65f,.8f,1f,1f}[p];
        texture=new int[]{3,2,1,0,0}[p];
        shadows=p<2?0:p==2?1:2; aa=p<3?0:p-2; cap=p<2?0:1;
        distance=new float[]{15,30,50,80,120}[p];
    }
    private void OnGUI()
    {
        float s=Mathf.Max(.5f,Screen.height/540f);
        Matrix4x4 previousMatrix=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(s,s,1));
        if (!PhoneSettingsVisible) { GUI.matrix=previousMatrix; return; }
        if(GUI.Button(SettingsRect,open?"Close mobile settings":"Mobile performance")) { open=!open; }
        if(!open){GUI.matrix=previousMatrix;return;}
        Rect safe=Screen.safeArea;
        float safeX=safe.xMin/s, safeWidth=safe.width/s;
        float panelWidth=Mathf.Min(500,safeWidth-16);
        float panelHeight=Mathf.Min(480,safe.height/s-68);
        GUILayout.BeginArea(new Rect(Mathf.Max(safeX+8,safeX+safeWidth/2-panelWidth/2),(Screen.height-safe.yMax)/s+52,panelWidth,panelHeight),GUI.skin.box);
        scroll=GUILayout.BeginScrollView(scroll);
        GUILayout.Label("Mobile performance");
        int p=GUILayout.SelectionGrid(preset,presets,3,GUILayout.Height(64)); if(p!=preset)SetPreset(p);
        GUILayout.Label("Render resolution: "+Mathf.RoundToInt(scale*100)+"%");
        float newScale=GUILayout.HorizontalSlider(scale,.5f,1f); if(!Mathf.Approximately(newScale,scale))preset=5; scale=newScale;
        GUILayout.Label("FPS limit"); cap=GUILayout.SelectionGrid(cap,limits,5,GUILayout.Height(32));
        GUILayout.Label("Texture quality"); texture=GUILayout.SelectionGrid(texture,new[]{"Full","Half","Quarter","Eighth"},4,GUILayout.Height(32));
        GUILayout.Label("Anti-aliasing"); aa=GUILayout.SelectionGrid(aa,samples,4,GUILayout.Height(32));
        GUILayout.Label("Shadows"); shadows=GUILayout.SelectionGrid(shadows,new[]{"Off","Hard","Soft"},3,GUILayout.Height(32));
        GUILayout.Label("Shadow distance: "+Mathf.RoundToInt(distance)); distance=GUILayout.HorizontalSlider(distance,10,150);
        GUILayout.Label("Master volume: "+Mathf.RoundToInt(volume*100)+"%"); volume=GUILayout.HorizontalSlider(volume,0,1);
        showFps=GUILayout.Toggle(showFps,"Show FPS"); showMemory=GUILayout.Toggle(showMemory,"Show allocated memory");
        if(GUILayout.Button("Apply and save",GUILayout.Height(42))) { Save(); open=false; }
        GUILayout.EndScrollView(); GUILayout.EndArea(); GUI.matrix=previousMatrix;
    }
}
