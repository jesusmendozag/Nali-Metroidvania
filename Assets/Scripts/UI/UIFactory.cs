using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

// Utilidades para construir UI por código con el estilo del juego.
public static class UIFactory
{
    public static readonly Color Gold = new Color(0.96f, 0.79f, 0.35f);
    public static readonly Color Jade = new Color(0.36f, 0.8f, 0.68f);
    public static readonly Color Cream = new Color(0.93f, 0.9f, 0.8f);
    public static readonly Color PanelColor = new Color(0.05f, 0.13f, 0.14f, 0.95f);

    static TMP_FontAsset font;
    public static TMP_FontAsset Font => font != null ? font : (font = Resources.Load<TMP_FontAsset>("Fonts/Thaleah SDF"));

    public static GameObject Canvas(string name, Transform parent, int order)
    {
        if (EventSystem.current == null && Object.FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(parent);
        }
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        return go;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size, bool stretch = false)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        else { rt.anchoredPosition = pos; rt.sizeDelta = size; }
        return rt;
    }

    public static Image Dim(Transform parent, float alpha = 0.75f)
    {
        var img = Rect("Dim", parent, Vector2.zero, Vector2.zero, true).gameObject.AddComponent<Image>();
        img.color = new Color(0.02f, 0.05f, 0.06f, alpha);
        return img;
    }

    public static RectTransform Panel(string name, Transform parent, Vector2 size)
    {
        var rt = Rect(name, parent, Vector2.zero, size);
        rt.gameObject.AddComponent<Image>().color = PanelColor;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = Jade;
        o.effectDistance = new Vector2(6, -6);
        return rt;
    }

    public static TMP_Text Text(string value, Transform parent, Vector2 pos, float size, Color color, float width = 900)
    {
        var rt = Rect("Text", parent, pos, new Vector2(width, size * 1.4f));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) { t.font = Font; }
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(string label, Transform parent, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var rt = Rect(label, parent, pos, new Vector2(520, 90));
        rt.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(action);
        var text = Text(label, rt, Vector2.zero, 64, Color.white);
        text.rectTransform.sizeDelta = rt.sizeDelta;
        rt.gameObject.AddComponent<UIButtonFX>().Setup(text);
        return b;
    }

    public static void Select(Selectable s)
    {
        if (EventSystem.current == null || s == null) { return; }
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(s.gameObject);
    }
}
