using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using CustomNight.Util;
using CustomNight.Util.UI;
using Il2CppInterop.Runtime.Attributes;
using Il2CppTMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CustomNight;

using static CustomNightManager;
using static UiUtil;

public enum Panel
{
    AI,
    General,
    Animatronic,
    Presets
}

#if MELON
[RegisterTypeInIl2Cpp]
#endif


public class CustomNightPanel(IntPtr handle) : MonoBehaviour(handle)
{
    public static CustomNightPanel Instance { get; private set; }

    private Transform RootTransform => RootCanvas.transform;
    private Canvas RootCanvas { get; set; }
    
    private CanvasScaler _canvasScalar;
    private TextMeshProUGUI TabTitle { get; set; }

    [HideFromIl2Cpp] private Panel CurrentShownType { get; set; } = Panel.AI;

    private bool Shown { get; set; }
    private RectTransform Content { get; set; }

    private static AudioClip _blip;
    private VerticalLayoutGroup _contentlayout;

    private Dictionary<Panel, ISpecialTab> _customTabs;
    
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

        TabTitle = titleBackGround.transform.CreateText("Tab Title", CurrentShownType.ToString(),fontSize: 48);
        TabTitle.rectTransform.SetAnchors(Vector2.zero, Vector2.one); 
        TabTitle.alignment = TextAlignmentOptions.Center;
        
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
        int count = Enum.GetValues(typeof(Panel)).Length;
        int index = (int)CurrentShownType + (next ? 1 : -1);

        CurrentShownType = (Panel)((index + count) % count);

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

    public static void Build(RectTransform content, Panel type)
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

        TextMeshProUGUI label = row.CreateText("Label", name, fontSize: 24);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.rectTransform.SetAnchors(new(0, 0), new(1, 1));
        label.raycastTarget = false;

        TextMeshProUGUI value = row.CreateText("Value", "", fontSize: 24);
        value.alignment = TextAlignmentOptions.Center;
        value.rectTransform.SetAnchors(new(1, 0), new(1, 1), new(-140, 0), new(-60, 0));

        UpdateValue();

        if (!CanEditSettings) return;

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
    Panel Type { get; }
    void Build(RectTransform content, HorizontalOrVerticalLayoutGroup layout);
}

public class AiSpecialTab : ISpecialTab
{
    public Panel Type => Panel.AI;

    public void Build(RectTransform content, HorizontalOrVerticalLayoutGroup layout)
    {
        layout.childAlignment = TextAnchor.UpperCenter;

        AnimatronicID[] ids = AiManager.AnimatronicIDs;
        int perRow = Mathf.CeilToInt(ids.Length / 2f);

        for (int i = 0; i < ids.Length; i += perRow)
        {
            RectTransform row = content.CreateRow($"Row {i / perRow}", 250);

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

        TextMeshProUGUI title = root.CreateText("Title", profile.DisplayName ?? id.ToString(), fontSize: 25);
        title.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(0, -50), new(0, 0));
        title.alignment = TextAlignmentOptions.Center;

        Image icon = root.CreateImage("Icon");
        icon.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(0, -200), new(0, -50));
        icon.sprite = ResourceUtil.LoadEmbeddedSprite($"CustomNight.assets.{profile.IconName ?? id.ToString()}.png");

        TextMeshProUGUI value = root.CreateText("Value", "", fontSize: 20);
        value.alignment = TextAlignmentOptions.Center;
        value.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(50, -250), new(-50, -200));

        UpdateValue();

        if (!CanEditSettings) return;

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

public class PresetsTab : ISpecialTab
{
    public Panel Type => Panel.Presets;

    public void Build(RectTransform content, HorizontalOrVerticalLayoutGroup layout)
    {
        TextMeshProUGUI title = content.CreateText("Title", "Share your night settings", fontSize: 28).SetSize(height: 50);
        title.alignment = TextAlignmentOptions.Center;

        RectTransform row = content.CreateRow("Preset buttons", 60, 10);

        TextMeshProUGUI status = content.CreateText("Status", "", fontSize: 22).SetSize(height: 50);
        status.alignment = TextAlignmentOptions.Center;

        Button copy = row.CreateButton("Copy", "Copy code", 26).SetSize(250, 60);
        copy.image.color = new(1, 1, 1, 0.2f);
        copy.onClick.AddListener(new Action(() =>
        {
            CustomNightPanel.PlayBlip();
            Export();
            status.text = "Copied to clipboard";
        }));

        if (CanEditSettings)
        {

            Button paste = row.CreateButton("Paste", "Paste code", 26).SetSize(250, 60);
            paste.image.color = new(1, 1, 1, 0.2f);
            paste.onClick.AddListener(new Action(() =>
            {
                CustomNightPanel.PlayBlip();
                status.text = Import() ? "Settings were loaded from clipboard" : "Clipboard has no valid code";
            }));

            Button reset = row.CreateButton("Reset", "Reset settings", 26).SetSize(250, 60);
            reset.image.color = new(1, 1, 1, 0.2f);
            reset.onClick.AddListener(new Action(() =>
            {
                CustomNightPanel.PlayBlip();
                ResetNightSettings();
                status.text = "Settings were reset";
            }));
        }

        BuildPresetSelector(content);
    }

    private static void Export()
    {
        string json = JsonSerializer.Serialize(NightSettings, CustomNightSettings.SaveOptions);
        GUIUtility.systemCopyBuffer = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    }

    private static bool Import()
    {
        try
        {
            byte[] bytes = Convert.FromBase64String(GUIUtility.systemCopyBuffer.Trim());
            NightSettingsFromJson(Encoding.UTF8.GetString(bytes));
            NightSettings.Preset = PresetId.Custom;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Invalid preset code: {e.Message}");
            return false;
        }
    }
    
    private static void BuildPresetSelector(RectTransform content)
    {
        TextMeshProUGUI heading = content.CreateText("Preset title", "Choose challenge preset", fontSize: 28).SetSize(height: 50);
        heading.alignment = TextAlignmentOptions.Center;
        
        RectTransform row = content.CreateUIObject("Preset selector").SetSize(height: 60);

        TextMeshProUGUI label = row.CreateText("Preset name", CurrentPreset.ToString(), fontSize: 30);
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.SetAnchors(Vector2.zero, Vector2.one, new(90, 0), new(-90, 0));
        
        if (Presets.WasBeaten(CurrentPreset))
            label.color = new(0, 1, 0, 0.2f);
        else 
            label.color = new(1, 1, 0, 0.2f);
        
        if (!IsHost) return;
        
        AddArrow(row, "<", -1)
            .SetAnchors(new(0.5f, 0), new(0.5f, 1), new(-230, 0), new(-150, 0));

        AddArrow(row, ">", 1)
            .SetAnchors(new(0.5f, 0), new(0.5f, 1), new(150, 0), new(230, 0));
    }

    private static RectTransform AddArrow(RectTransform row, string content, int direction)
    {
        Button button = row.CreateButton(content, content);
        button.image.color = new(1, 1, 1, 0.2f);
        button.onClick.AddListener(new Action(() =>
        {
            int count = Enum.GetValues(typeof(PresetId)).Length;
            int next = ((int)CurrentPreset + direction + count) % count;

            SelectPreset((PresetId)next);
            CustomNightPanel.PlayBlip();
            CustomNightPanel.Instance.RefreshContent();
        }));

        return button.GetComponent<RectTransform>();
    }
}
