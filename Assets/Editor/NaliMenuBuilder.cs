using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Construye el menú principal en la escena Menu (objetos editables).
public static class NaliMenuBuilder
{
    const string FONT_PATH = "Assets/Resources/Fonts/Thaleah SDF.asset";
    static readonly Color Gold = new Color(0.96f, 0.79f, 0.35f);
    static readonly Color Jade = new Color(0.36f, 0.8f, 0.68f);
    static readonly Color Cream = new Color(0.93f, 0.9f, 0.8f);
    static readonly Color PanelColor = new Color(0.05f, 0.13f, 0.14f, 0.95f);

    static TMP_FontAsset font;
    static AudioClip pop;

    [MenuItem("Nali/4 Construir menu principal")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Scenes/Menu.unity");
        font = GetFont();
        pop = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/efectodesonidoPOP.mp3");

        var canvasGO = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(c => c.GetComponent<Menu>() != null).gameObject;
        var canvas = canvasGO.transform;
        canvasGO.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;

        foreach (var n in new[] { "StartButton", "ExitButton", "personaje", "Shade", "Fireflies", "Title", "MainPanel", "ControlsPanel", "OptionsPanel", "CreditsPanel", "Character", "Footer" })
        {
            var old = canvas.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // Capas de fondo con vaivén
        var layers = new List<MenuAmbient.Layer>();
        string[] bg = { "fondo", "fondo (1)", "fondo (2)", "fondo (3)" };
        float[] amp = { 6f, 14f, 24f, 24f };
        for (int i = 0; i < bg.Length; i++)
        {
            var t = canvas.Find(bg[i]) as RectTransform;
            if (t == null) continue;
            t.localScale = Vector3.one * 1.06f;
            layers.Add(new MenuAmbient.Layer { rect = t, amplitude = amp[i], speed = 0.15f + i * 0.04f });
        }

        var shade = Stretch("Shade", canvas);
        var shadeImg = shade.gameObject.AddComponent<Image>();
        shadeImg.color = new Color(0.01f, 0.04f, 0.05f, 0.45f);
        shadeImg.raycastTarget = false;

        var flies = Stretch("Fireflies", canvas);

        // Personaje animado
        var charRT = Rect("Character", canvas, new Vector2(500, -110), new Vector2(250, 640));
        var charImg = charRT.gameObject.AddComponent<Image>();
        var breath = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/breath_animated_maya.png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
        charImg.sprite = breath[0];
        charImg.preserveAspect = true;
        charImg.raycastTarget = false;

        // Título
        var title = Rect("Title", canvas, new Vector2(-430, 250), new Vector2(900, 360));
        Text("Shadow", title, new Vector2(10, -10), new Vector2(900, 300), "NALI", 280, new Color(0.08f, 0.05f, 0.02f, 0.85f));
        Text("Logo", title, Vector2.zero, new Vector2(900, 300), "NALI", 280, Gold);
        Text("Subtitle", title, new Vector2(0, -170), new Vector2(900, 70), "EL SECRETO DEL CENOTE", 52, Jade);

        // Panel principal
        var main = Rect("MainPanel", canvas, new Vector2(-430, -245), new Vector2(560, 470));
        var ui = canvasGO.GetComponent<MainMenuUI>();
        if (ui == null) ui = canvasGO.AddComponent<MainMenuUI>();
        var play = MenuButton("JUGAR", main, new Vector2(0, 180), ui.Play);
        MenuButton("CONTROLES", main, new Vector2(0, 90), ui.ShowControls);
        MenuButton("OPCIONES", main, new Vector2(0, 0), ui.ShowOptions);
        MenuButton("CREDITOS", main, new Vector2(0, -90), ui.ShowCredits);
        MenuButton("SALIR", main, new Vector2(0, -180), ui.Quit);

        // Panel de créditos / agradecimientos
        var credits = Panel("CreditsPanel", canvas, new Vector2(1300, 960));
        Text("Header", credits, new Vector2(0, 385), new Vector2(1200, 110), "CREDITOS", 96, Gold);
        var creditsBody = Text("Body", credits, new Vector2(0, 0), new Vector2(1220, 680), CreditsText, 50, Cream);
        creditsBody.textWrappingMode = TextWrappingModes.Normal;
        var creditsBack = MenuButton("VOLVER", credits, new Vector2(0, -400), ui.ShowMain);

        // Panel de controles
        var controls = Panel("ControlsPanel", canvas, new Vector2(1280, 990));
        Text("Header", controls, new Vector2(0, 420), new Vector2(1000, 110), "CONTROLES", 90, Gold);
        var body = Text("Body", controls, new Vector2(0, 0), new Vector2(1180, 720), "", 40, Cream);
        var controlsBack = MenuButton("VOLVER", controls, new Vector2(0, -430), ui.ShowMain);

        // Panel de opciones
        var options = Panel("OptionsPanel", canvas, new Vector2(1000, 640));
        Text("Header", options, new Vector2(0, 220), new Vector2(900, 120), "OPCIONES", 96, Gold);
        var volLabel = Text("VolumeLabel", options, new Vector2(-230, 70), new Vector2(400, 80), "VOLUMEN", 60, Cream);
        var slider = MakeSlider(options, new Vector2(200, 70));
        slider.gameObject.AddComponent<UIButtonFX>().Setup(volLabel);
        SetSounds(slider.GetComponent<UIButtonFX>());
        var fsLabel = Text("FullscreenLabel", options, new Vector2(-130, -60), new Vector2(600, 80), "PANTALLA COMPLETA", 60, Cream);
        var toggle = MakeToggle(options, new Vector2(300, -60));
        toggle.gameObject.AddComponent<UIButtonFX>().Setup(fsLabel);
        SetSounds(toggle.GetComponent<UIButtonFX>());
        MenuButton("VOLVER", options, new Vector2(0, -210), ui.ShowMain);

        var footer = Text("Footer", canvas, new Vector2(0, -505), new Vector2(1800, 50),
            "FLECHAS / WASD  navegar     ENTER  elegir     ESC  volver", 32, new Color(Cream.r, Cream.g, Cream.b, 0.6f));

        // Ambiente
        var amb = canvasGO.GetComponent<MenuAmbient>();
        if (amb == null) amb = canvasGO.AddComponent<MenuAmbient>();
        var aso = new SerializedObject(amb);
        var lp = aso.FindProperty("layers");
        lp.arraySize = layers.Count;
        for (int i = 0; i < layers.Count; i++)
        {
            var e = lp.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("rect").objectReferenceValue = layers[i].rect;
            e.FindPropertyRelative("amplitude").floatValue = layers[i].amplitude;
            e.FindPropertyRelative("speed").floatValue = layers[i].speed;
        }
        aso.FindProperty("title").objectReferenceValue = title;
        aso.FindProperty("fireflyArea").objectReferenceValue = flies;
        aso.FindProperty("character").objectReferenceValue = charImg;
        var fr = aso.FindProperty("characterFrames");
        fr.arraySize = breath.Length;
        for (int i = 0; i < breath.Length; i++) fr.GetArrayElementAtIndex(i).objectReferenceValue = breath[i];
        aso.ApplyModifiedProperties();

        var so = new SerializedObject(ui);
        so.FindProperty("firstLevelPath").stringValue = NaliCenoteBuilder.DST;
        so.FindProperty("mainPanel").objectReferenceValue = main.gameObject;
        so.FindProperty("controlsPanel").objectReferenceValue = controls.gameObject;
        so.FindProperty("optionsPanel").objectReferenceValue = options.gameObject;
        so.FindProperty("mainFirst").objectReferenceValue = play;
        so.FindProperty("controlsFirst").objectReferenceValue = controlsBack;
        so.FindProperty("optionsFirst").objectReferenceValue = slider;
        so.FindProperty("controlsText").objectReferenceValue = body;
        so.FindProperty("volumeSlider").objectReferenceValue = slider;
        so.FindProperty("fullscreenToggle").objectReferenceValue = toggle;
        so.FindProperty("creditsPanel").objectReferenceValue = credits.gameObject;
        so.FindProperty("creditsFirst").objectReferenceValue = creditsBack;
        so.ApplyModifiedProperties();
        credits.gameObject.SetActive(false);
        controls.gameObject.SetActive(false);
        options.gameObject.SetActive(false);

        // Orden: fondo < sombra < luciérnagas < personaje < UI
        shade.SetSiblingIndex(bg.Length);
        flies.SetSiblingIndex(bg.Length + 1);
        footer.transform.SetAsLastSibling();

        // Música del menú (Main Menu de Prime Game Sound) con fundido
        var oldMusic = GameObject.Find("MenuMusic");
        if (oldMusic != null) Object.DestroyImmediate(oldMusic);
        var mm = new GameObject("MenuMusic").AddComponent<MusicManager>();
        var mso = new SerializedObject(mm);
        mso.FindProperty("startMusic").objectReferenceValue = NaliAudio.Clip(NaliAudio.MainMenu);
        mso.FindProperty("musicVolume").floatValue = 0.55f;
        mso.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Nali] Menu principal construido.");
    }

    const string CreditsText =
        "<color=#F5C95A>MUSICA</color>\n" +
        "<size=80%>Mayan Themed Music Pack  -  <color=#9FD8C8>Prime Game Sound</color>\n" +
        "<size=70%>primegamesound.itch.io  /  primegamesound.com  /  soundcloud.com/user-584233127</size>\n\n" +
        "Great Pyramids  -  Face to Face  -  Life in Forest\n" +
        "<color=#9FD8C8>Alexandr Zhelanov</color>\n" +
        "<size=70%>\"Forgotten music of Aztecs\"  -  OpenGameArt.org  -  CC-BY 3.0</size>\n\n" +
        "Ritual Traps\n" +
        "<size=70%>OpenGameArt.org  -  Licencia CC-BY 4.0</size></size>\n\n" +
        "<color=#F5C95A>GRACIAS</color>\n" +
        "<size=75%>A los creadores que comparten su musica gratuitamente.\n" +
        "Nali es un proyecto escolar sin fines de lucro.</size>";

    static TMP_FontAsset GetFont()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
        if (fa != null) return fa;
        var ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Thaleah_PixelFont/Materials/ThaleahFat_TTF.ttf");
        fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = "Thaleah SDF";
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Fonts")) AssetDatabase.CreateFolder("Assets/Resources", "Fonts");
        AssetDatabase.CreateAsset(fa, FONT_PATH);
        fa.atlasTextures[0].name = "Thaleah SDF Atlas";
        fa.material.name = "Thaleah SDF Material";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fallback != null) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // ---------- helpers ----------
    static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rt = Rect(name, parent, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform Panel(string name, Transform parent, Vector2 size)
    {
        var rt = Rect(name, parent, Vector2.zero, size);
        rt.gameObject.AddComponent<Image>().color = PanelColor;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = Jade;
        o.effectDistance = new Vector2(6, -6);
        return rt;
    }

    static TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, float fontSize, Color color)
    {
        var rt = Rect(name, parent, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = value;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static Button MenuButton(string label, Transform parent, Vector2 pos, UnityAction action)
    {
        var rt = Rect(label + "Button", parent, pos, new Vector2(520, 90));
        rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(b.onClick, action);
        var text = Text("Label", rt, Vector2.zero, rt.sizeDelta, label, 76, Cream);
        var arrow = Text("Arrow", rt, new Vector2(-250, 0), new Vector2(80, 90), ">", 76, Gold);
        arrow.gameObject.SetActive(false);
        var fx = rt.gameObject.AddComponent<UIButtonFX>();
        fx.Setup(text, arrow.gameObject);
        SetSounds(fx);
        return b;
    }

    static void SetSounds(UIButtonFX fx)
    {
        var so = new SerializedObject(fx);
        so.FindProperty("hoverSound").objectReferenceValue = pop;
        so.FindProperty("clickSound").objectReferenceValue = pop;
        so.ApplyModifiedProperties();
    }

    static DefaultControls.Resources UIRes() => new DefaultControls.Resources
    {
        standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
        background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
    };

    static Slider MakeSlider(Transform parent, Vector2 pos)
    {
        var go = DefaultControls.CreateSlider(UIRes());
        go.name = "VolumeSlider";
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(420, 40);
        go.transform.Find("Background").GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.07f, 1f);
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Jade;
        var handle = go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>();
        handle.color = Gold;
        ((RectTransform)handle.transform).sizeDelta = new Vector2(40, 0);
        var s = go.GetComponent<Slider>();
        s.transition = Selectable.Transition.None;
        s.minValue = 0f; s.maxValue = 1f; s.value = 0.8f;
        return s;
    }

    static Toggle MakeToggle(Transform parent, Vector2 pos)
    {
        var go = DefaultControls.CreateToggle(UIRes());
        go.name = "FullscreenToggle";
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(70, 70);
        Object.DestroyImmediate(go.transform.Find("Label").gameObject);
        var bgRT = (RectTransform)go.transform.Find("Background");
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one; bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
        bgRT.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.07f, 1f);
        var check = bgRT.Find("Checkmark").GetComponent<Image>();
        check.color = Gold;
        var cRT = (RectTransform)check.transform;
        cRT.anchorMin = Vector2.zero; cRT.anchorMax = Vector2.one; cRT.offsetMin = new Vector2(8, 8); cRT.offsetMax = new Vector2(-8, -8);
        var t = go.GetComponent<Toggle>();
        t.transition = Selectable.Transition.None;
        return t;
    }
}
