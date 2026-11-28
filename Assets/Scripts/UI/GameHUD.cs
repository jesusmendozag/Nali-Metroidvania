using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD unificado: panel arriba a la izquierda con VIDA, TONALLI y nahuales; monedas/puntos arriba a la derecha.
// Reutiliza el slider y los textos originales de Gamesession, solo los reacomoda y les da estilo.
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    Image tonalliFill;
    Image[] icons = new Image[5];
    GameObject nahualRows;

    static readonly string[] Keys = { "ESPx2", "J", "K", "H", "L" };
    static readonly string[] Letters = { "Q", "J", "A", "X", "G" };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        var session = FindAnyObjectByType<Gamesession>();
        var canvas = GetComponent<Canvas>() != null ? transform : UIFactory.Canvas("HUD", null, 10).transform;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null) { scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f; }

        // --- panel principal ---
        var panel = Anchor(UIFactory.Rect("PanelEstado", canvas, Vector2.zero, new Vector2(640, 250)), new Vector2(0, 1), new Vector2(32, -32));
        panel.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.06f, 0.94f);
        var o = panel.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.36f, 0.8f, 0.68f, 0.9f); o.effectDistance = new Vector2(3, -3);

        Label("VIDA", panel, new Vector2(24, -34), new Color(1f, 0.55f, 0.5f));
        if (session != null && session.HealthSlider != null)
        {
            var slider = session.HealthSlider;
            var back = Bar(panel, new Vector2(190, -34), new Vector2(420, 34), new Color(0.06f, 0.03f, 0.03f, 0.9f));
            var srt = (RectTransform)slider.transform;
            srt.SetParent(back, false);
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = new Vector2(3, 3); srt.offsetMax = new Vector2(-3, -3);
            srt.pivot = new Vector2(0.5f, 0.5f);
            var fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            if (fill != null) { fill.color = new Color(0.86f, 0.3f, 0.3f); if (fill.sprite == null) fill.sprite = WhiteSprite(); }
            slider.interactable = false;
            if (session.HealthText != null)
            {
                var ht = session.HealthText;
                var hrt = ht.rectTransform;
                hrt.SetParent(back, false);
                hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.offsetMin = new Vector2(10, 0); hrt.offsetMax = new Vector2(-12, 0);
                Style(ht, 28, Color.white, TextAlignmentOptions.MidlineRight);
                ht.margin = Vector4.zero;
            }
        }

        // tonalli + nahuales (solo si el jugador tiene nahuales)
        nahualRows = new GameObject("Nahuales", typeof(RectTransform));
        var nr = (RectTransform)nahualRows.transform; nr.SetParent(panel, false);
        nr.anchorMin = nr.anchorMax = new Vector2(0, 1); nr.pivot = new Vector2(0, 1); nr.anchoredPosition = Vector2.zero; nr.sizeDelta = panel.sizeDelta;
        Label("TONALLI", nr, new Vector2(24, -84), new Color(0.55f, 1f, 0.9f));
        var tb = Bar(nr, new Vector2(190, -84), new Vector2(420, 22), new Color(0.02f, 0.06f, 0.07f, 0.9f));
        var tf = UIFactory.Rect("Fill", tb, Vector2.zero, Vector2.zero, true);
        tf.offsetMin = new Vector2(3, 3); tf.offsetMax = new Vector2(-3, -3);
        tonalliFill = tf.gameObject.AddComponent<Image>();
        tonalliFill.sprite = WhiteSprite(); tonalliFill.type = Image.Type.Filled; tonalliFill.fillMethod = Image.FillMethod.Horizontal;
        tonalliFill.color = new Color(0.4f, 1f, 0.85f);
        for (int i = 0; i < 5; i++)
        {
            float x = 60 + i * 118;
            var slot = Anchor(UIFactory.Rect("Icono" + i, nr, Vector2.zero, new Vector2(46, 46)), new Vector2(0, 1), new Vector2(x - 23, -128));
            slot.pivot = new Vector2(0.5f, 0.5f); slot.anchoredPosition = new Vector2(x, -152);
            slot.localRotation = Quaternion.Euler(0, 0, 45);
            icons[i] = slot.gameObject.AddComponent<Image>();
            var so = slot.gameObject.AddComponent<Outline>(); so.effectColor = new Color(0, 0, 0, 0.85f); so.effectDistance = new Vector2(3, -3);
            var letter = UIFactory.Text(Letters[i], nr, Vector2.zero, 30, new Color(0.04f, 0.05f, 0.08f), 46);
            Anchor(letter.rectTransform, new Vector2(0, 1), new Vector2(x, -152)).pivot = new Vector2(0.5f, 0.5f);
            letter.rectTransform.anchoredPosition = new Vector2(x, -150);
            var key = UIFactory.Text(Keys[i], nr, Vector2.zero, 22, UIFactory.Cream, 110);
            key.rectTransform.anchorMin = key.rectTransform.anchorMax = new Vector2(0, 1);
            key.rectTransform.anchoredPosition = new Vector2(x, -206);
        }
        nahualRows.SetActive(FindAnyObjectByType<NahualAbilities>() != null);
        if (!nahualRows.activeSelf) panel.sizeDelta = new Vector2(640, 70);

        // --- monedas / puntos arriba a la derecha ---
        if (session != null && session.ScoreText != null)
        {
            var box = Anchor(UIFactory.Rect("Puntos", canvas, Vector2.zero, new Vector2(300, 90)), new Vector2(1, 1), new Vector2(-32, -32));
            box.pivot = new Vector2(1, 1);
            box.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.06f, 0.94f);
            var bo = box.gameObject.AddComponent<Outline>(); bo.effectColor = new Color(0.96f, 0.79f, 0.35f, 0.9f); bo.effectDistance = new Vector2(3, -3);
            var coin = FindAnyObjectByType<PickUp>();
            if (coin != null && coin.GetComponent<SpriteRenderer>() != null)
            {
                var ci = UIFactory.Rect("Moneda", box, Vector2.zero, new Vector2(56, 56));
                ci.anchorMin = ci.anchorMax = new Vector2(0, 0.5f); ci.anchoredPosition = new Vector2(48, 0);
                var img = ci.gameObject.AddComponent<Image>(); img.sprite = coin.GetComponent<SpriteRenderer>().sprite; img.preserveAspect = true;
            }
            var st = session.ScoreText;
            var srt2 = st.rectTransform;
            srt2.SetParent(box, false);
            srt2.anchorMin = Vector2.zero; srt2.anchorMax = Vector2.one; srt2.offsetMin = new Vector2(90, 0); srt2.offsetMax = new Vector2(-18, 0);
            Style(st, 56, new Color(0.96f, 0.79f, 0.35f), TextAlignmentOptions.MidlineRight);
            st.margin = Vector4.zero;
        }
    }

    public void SetTonalli(float fraction) { if (tonalliFill != null) tonalliFill.fillAmount = fraction; }
    public void SetIcon(int i, Color c) { if (icons[i] != null) icons[i].color = c; }

    // ---------- utilidades ----------
    static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; return rt;
    }

    static void Label(string text, Transform parent, Vector2 pos, Color color)
    {
        var t = UIFactory.Text(text, parent, Vector2.zero, 32, color, 160);
        t.alignment = TextAlignmentOptions.Left;
        var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f); rt.anchoredPosition = pos;
    }

    static RectTransform Bar(Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var rt = UIFactory.Rect("Barra", parent, Vector2.zero, size);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f); rt.anchoredPosition = pos;
        rt.gameObject.AddComponent<Image>().color = color;
        var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.9f); o.effectDistance = new Vector2(2, -2);
        return rt;
    }

    static void Style(TMP_Text t, float size, Color color, TextAlignmentOptions align)
    {
        if (UIFactory.Font != null) t.font = UIFactory.Font;
        t.fontSize = size; t.color = color; t.alignment = align;
        t.enableAutoSizing = false;
    }

    static Sprite white;
    static Sprite WhiteSprite() => white != null ? white : (white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f));
}
