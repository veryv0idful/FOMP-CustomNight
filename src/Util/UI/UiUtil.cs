using System.Linq;
using Il2CppTMPro;
using UnityEngine.UI;

namespace CustomNight.Util.UI;

public static class UiUtil
{
    public static RectTransform CreateUIObject(this Transform parent, string name)
    {
        GameObject go = new(name);
        go.transform.SetParent(parent, false);
        return  go.AddComponent<RectTransform>();
    }

    public static Image CreateImage(this Transform parent, string name, Color? color = null)
    {
        GameObject go = CreateUIObject(parent, name).gameObject;
        Image img = go.AddComponent<Image>();
        if (color.HasValue) img.color = color.Value;
        return img;
    }
    
    public static Button CreateButton(this Transform parent, string name,string content = "",int contentFontsSize = 40)
    {
        GameObject go = CreateImage(parent, name).gameObject;
        TextMeshProUGUI text = go.transform.CreateText("content",content,fontSize: contentFontsSize);
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.SetAnchors(Vector2.zero, Vector2.one);
        
        return go.AddComponent<Button>();
    }
    

    public static TextMeshProUGUI CreateText(this Transform parent, string name, string value, int fontSize = 14)
    {
        GameObject go = parent.CreateUIObject(name).gameObject;
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();

        text.font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>()
            .FirstOrDefault(f => f.name.StartsWith("VCR_OSD_MONO_1"));;

        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        return text;
    }

    public static RectTransform SetAnchors(this RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    public static void ClearChildren(this Transform target)
    {
        for (int i = 0; i < target.childCount; i++)
        {
            Transform child = target.GetChild(i);
            UnityEngine.Object.Destroy(child.gameObject);
        }
    }

    public static RectTransform CreateRow(this Transform parent, string name, float height, float spacing = 5)
    {
        RectTransform row = parent.CreateUIObject(name).SetSize(height: height);

        var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = TextAnchor.UpperCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        return row;
    }

    public static T SetSize<T>(this T target, float width = -1, float height = -1) where T : Component
    {
        LayoutElement le = target.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = height;
        return target;
    }
}