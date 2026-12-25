using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using CustomNight.Util;
using CustomNight.Util.UI;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CustomNight;

using static CustomNightManager;
using static UiUtil;

#if MELON
[RegisterTypeInIl2Cpp]
#endif

public class CustomNightPanel(IntPtr handle) : MonoBehaviour(handle)
{
    public static CustomNightPanel Instance { get; private set; }

    private Transform RootTransform => RootCanvas.transform;
    private Canvas RootCanvas { get; set; }
    
    private CanvasScaler _canvasScalar;
    private Text TabTitle { get; set; }

    [HideFromIl2Cpp] private SettingType CurrentShownType { get; set; } = SettingType.AI;

    private bool Shown { get; set; }
    private RectTransform Content { get; set; }

    private static AudioClip _blip;
    private VerticalLayoutGroup _contentlayout;

    private Dictionary<SettingType, ISpecialTab> _customTabs;
    
    private TextAnchor _defaultAlignment;


    public static void Init()
    {
        if (Instance) return;
        GameObject go = new("CustomNightPanel");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<CustomNightPanel>();
        
        foreach (AnimatronicID id in AiManager.AnimatronicIDs)
        {
            AnimatronicProfile profile = id.GetProfile();
            ResourceUtil.LoadEmbeddedSprite($"CustomNight.assets.{profile.IconName ?? id.ToString()}.png");
        }
        
    }

    public void BuildUI()
    {
        RootCanvas = gameObject.AddComponent<Canvas>();
        _canvasScalar = gameObject.AddComponent<CanvasScaler>();
        gameObject.AddComponent<GraphicRaycaster>();
        
        
        RootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RootCanvas.sortingOrder = 666;

        _canvasScalar.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _canvasScalar.referenceResolution = new(1920, 1080);
        _canvasScalar.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        _canvasScalar.matchWidthOrHeight = 0.5f;
        
        
        Image background = RootTransform.CreateImage("BackGround");
        background.rectTransform.SetAnchors(new(0.2f, 0.2f), new(0.8f, 0.8f));
        background.color = new(0.2f,0.2f,0.2f);
        
        Content = RootTransform.CreateUIObject("TabContent");
        Content.SetAnchors(new(0.2f, 0.2f), new(0.8f, 0.8f),new(10,10),new(-10,-110));
        Content.gameObject.AddComponent<Image>().color = new(0f,0f,0f,0.6f);
        
        
        _contentlayout = Content.gameObject.AddComponent<VerticalLayoutGroup>();
        _contentlayout.padding = new()
        {
            left = 10,
            right = 10,
            top = 10,
            bottom = 10
        };
        _contentlayout.spacing = 5;
        _contentlayout.childAlignment = TextAnchor.UpperLeft;
        _contentlayout.childControlWidth = true;
        _contentlayout.childControlHeight = true;
        
        Image titleBackGround = background.transform.CreateImage("Tab Title Background", new Color(0f, 0f, 0f, 0.6f));
        titleBackGround.rectTransform.pivot = new(0.5f, 1);
        titleBackGround.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(10, -100), new(-10, -10));

        TabTitle = titleBackGround.transform.CreateText("Tab Title", CurrentShownType.ToString(),48);
        TabTitle.rectTransform.SetAnchors(Vector2.zero, Vector2.one); 
        TabTitle.alignment = TextAnchor.MiddleCenter;
        
        Button leftButton = titleBackGround.transform.CreateButton("Prev Button","<");
                                                                  leftButton.GetComponent<RectTransform>().SetAnchors(new(0, 0), new(0, 1), new(10, 10), new(90, -10));
        leftButton.GetComponent<Image>().color = new(1, 1, 1, 0.2f);

        Button rightButton = titleBackGround.transform.CreateButton("Next Button",">");
        rightButton.GetComponent<RectTransform>().SetAnchors(new(1, 0), new(1, 1), new(-90, 10), new(-10, -10));
        rightButton.GetComponent<Image>().color = new(1, 1, 1, 0.2f);
        
        leftButton.AddHoldRepeat(_ => SwitchTab(false));
        rightButton.AddHoldRepeat(_ => SwitchTab(true));
    }
    
    public void SwitchTab(bool next)
    {
        int count = Enum.GetValues(typeof(SettingType)).Length;
        int index = (int)CurrentShownType + (next ? 1 : -1);

        CurrentShownType = (SettingType)((index + count) % count);

        TabTitle.text = CurrentShownType.ToString();

        PlayBlip();
        RefreshContent(); 
    }
    

    public void RefreshContent()
    {
        Content.transform.ClearChildren();
        _contentlayout.childForceExpandHeight = false;
        _contentlayout.childAlignment = _defaultAlignment;

        if (_customTabs.TryGetValue(CurrentShownType, out ISpecialTab tab))
            tab.Build(Content, _contentlayout);
        else
            GenericTypeTab.Build(Content,CurrentShownType);
    }

    private void Update()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        bool inLobby = sceneName == "Lobby";
        bool canView = IsHost || SettingsSync.HasHostSettings;

        if (!inLobby || !canView) Shown = false;

        if (inLobby && canView && Input.GetKeyDown(KeyCode.F2))
        {
            Shown = !Shown;
            if (Shown) RefreshContent();
        }

        if (IsHost && Shown && Input.GetKeyDown(KeyCode.Delete))
        {
            ResetNightSettings();
            RefreshContent();
        }

        RootCanvas.enabled = Shown;
    }
    
    public static void PlayBlip()
    {
        if (_blip == null)
            _blip = ResourceUtil.GetEmbeddedAudioClip("CustomNight.assets.blip.wav", "BLIP");
        _blip.PlayAudioClip();
    }

    private void Awake()
    {
        BuildUI();

        _defaultAlignment = _contentlayout.childAlignment;

        _customTabs = typeof(ISpecialTab).Assembly.GetTypes()
            .Where(t => typeof(ISpecialTab).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface)
            .Select(t => (ISpecialTab)Activator.CreateInstance(t))
            .ToDictionary(tab => tab!.Type);
    }


}

public static class GenericTypeTab
{

    public static void Build(RectTransform content, SettingType type)
    {
        foreach ((FieldInfo field, SettingAttribute attr) in CustomNightSettings.Settings)
        {
            if (attr.Type != type) continue;

            BuildField(content, attr.Name,
                () => attr.Read(field, NightSettings),
                v => attr.Write(field, NightSettings, v),
                attr.Min, attr.Max, attr.Step, attr.IsToggle(field));
        }
    }

    private static void BuildField(Transform parent, string name, Func<float> get, Action<float> set,
        float min, float max, float increment, bool isBool = false, float rowHeight = 40)
    {
        RectTransform row = parent.CreateUIObject(name + " Row");
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = rowHeight;

        Text label = row.CreateText("Label", name, 24);
        label.alignment = TextAnchor.MiddleLeft;
        label.rectTransform.SetAnchors(new(0, 0), new(1, 1));
        label.raycastTarget = false;

        Text value = row.CreateText("Value", "", 24);
        value.alignment = TextAnchor.MiddleCenter;
        value.rectTransform.SetAnchors(new(1, 0), new(1, 1), new(-140, 0), new(-60, 0));

        UpdateValue();

        if (!IsHost) return;

        Button minus = row.CreateButton("Minus", "–", 28);
        minus.image.color = Color.red;
        minus.GetComponent<RectTransform>()
            .SetAnchors(new(1, 0), new(1, 1), new(-190, 0), new(-150, 0));

        Button plus = row.CreateButton("Plus", "+", 28);
        plus.image.color = Color.green;
        plus.GetComponent<RectTransform>()
            .SetAnchors(new(1, 0), new(1, 1), new(-50, 0), new(-10, 0));

        minus.AddHoldRepeat(held => Step(held, -1));
        plus.AddHoldRepeat(held => Step(held, +1));
        return;

        void UpdateValue()
        {
            float v = get();
            value.text = isBool ? (v > 0 ? "True" : "False")
                : v < 0 ? "Default"
                : v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        void Step(float heldTime, int dir)
        {
            if ((Mathf.Approximately(get(), max) && dir > 0) || (Mathf.Approximately(get(), min) && dir < 0)) return;
            int holdMultiplier = 1 << Math.Min((int)(heldTime / 0.5f), 6);
            float baseStep = Input.GetKey(KeyCode.LeftShift) ? increment * 5 : increment;

            set(Mathf.Clamp(get() + dir * baseStep * holdMultiplier, min, max));
            UpdateValue();
            CustomNightPanel.PlayBlip();
        }
    }
}

public interface ISpecialTab
{
    SettingType Type { get; }
    void Build(RectTransform content, HorizontalOrVerticalLayoutGroup layout);
}

public class AiSpecialTab : ISpecialTab
{
    public SettingType Type => SettingType.AI;

    public void Build(RectTransform content, HorizontalOrVerticalLayoutGroup layout)
    {
        layout.childAlignment = TextAnchor.UpperCenter;

        AnimatronicID[] ids = AiManager.AnimatronicIDs;
        int perRow = Mathf.CeilToInt(ids.Length / 2f) + 1;

        for (int i = 0; i < ids.Length; i += perRow)
        {
            RectTransform row = content.CreateUIObject($"Row {i / perRow}");
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 250;

            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 5;
            hlg.childAlignment = TextAnchor.UpperCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            for (int j = i; j < Math.Min(i + perRow, ids.Length); j++)
                BuildAnimatronicField(row, ids[j]);
        }
    }

    private static void BuildAnimatronicField(Transform parent, AnimatronicID id)
    {
        AnimatronicProfile profile = id.GetProfile();

        RectTransform root = parent.CreateImage(id.ToString(), new Color(0.2f, 0.2f, 0.2f)).rectTransform;
        LayoutElement le = root.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 190;
        le.preferredHeight = 250;

        Text title = root.CreateText("Title", profile.DisplayName ?? id.ToString(), 25);
        title.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(0, -50), new(0, 0));
        title.alignment = TextAnchor.MiddleCenter;

        Image icon = root.CreateImage("Icon");
        icon.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(0, -200), new(0, -50));
        icon.sprite = ResourceUtil.LoadEmbeddedSprite($"CustomNight.assets.{profile.IconName ?? id.ToString()}.png");

        Text value = root.CreateText("Value", "", 24);
        value.alignment = TextAnchor.MiddleCenter;
        value.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(50, -250), new(-50, -200));

        UpdateValue();

        if (!IsHost) return;

        Button minus = root.CreateButton("Minus", "–", 28);
        minus.image.color = Color.red;
        minus.GetComponent<RectTransform>()
            .SetAnchors(new(0, 1), new(0, 1), new(0, -250), new(50, -200));

        Button plus = root.CreateButton("Plus", "+", 28);
        plus.image.color = Color.green;
        RectTransform plusRect = plus.GetComponent<RectTransform>();
        plusRect.pivot = new(1, 1);
        plusRect.SetAnchors(new(1, 1), new(1, 1), new(-50, -250), new(0, -200));

        minus.AddHoldRepeat(held => Step(held, -1));
        plus.AddHoldRepeat(held => Step(held, +1));
        return;

        void UpdateValue()
        {
            int v = NightSettings.GetAi(id);
            value.text = v == -1 ? "Default" : v.ToString();
        }

        void Step(float heldTime, int dir)
        {
            int current = NightSettings.GetAi(id);
            if ((current == profile.MaxAi && dir > 0) || (current == -1 && dir < 0)) return;

            int step = (Input.GetKey(KeyCode.LeftShift) ? 5 : 1) << Math.Min((int)(heldTime / 0.5f), 6);
            NightSettings.SetAi(id, Mathf.Clamp(current + dir * step, -1, profile.MaxAi));

            UpdateValue();
            CustomNightPanel.PlayBlip();
            Check1987();
        }
    }

    private static void Check1987()
    {
        if (IsHost && 
            NightSettings.GetAi(AnimatronicID.Freddy) == 1 &&
            NightSettings.GetAi(AnimatronicID.Bonnie) == 9 &&
            NightSettings.GetAi(AnimatronicID.Chica) == 8 &&
            NightSettings.GetAi(AnimatronicID.Foxy) == 7)
            NetworkManager.Singleton.SceneManager.LoadScene("CrashScreen", LoadSceneMode.Single);
    }
}

