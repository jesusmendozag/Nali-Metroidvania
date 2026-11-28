using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Menú de pausa construido por código: se crea solo en cualquier escena de juego (no en el menú principal).
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    GameObject root, mainPanel, controlsPanel;
    Button resumeButton, backButton;
    TMP_FontAsset font;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded += (s, m) => TryCreate();
        TryCreate();
    }

    static void TryCreate()
    {
        if (FindAnyObjectByType<PlayerMovement>() == null || FindAnyObjectByType<PauseMenu>() != null) { return; }
        new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }

    void Awake()
    {
        IsPaused = false;
        font = Resources.Load<TMP_FontAsset>("Fonts/Thaleah SDF");
        Build();
        root.SetActive(false);
    }

    void Update()
    {
        bool toggle = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                      || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!toggle) { return; }
        if (!IsPaused) { Pause(); }
        else if (controlsPanel.activeSelf) { ShowMain(); }
        else { Resume(); }
    }

    void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        root.SetActive(true);
        ShowMain();
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        root.SetActive(false);
    }

    void ShowMain() { mainPanel.SetActive(true); controlsPanel.SetActive(false); Select(resumeButton); }
    void ShowControls() { mainPanel.SetActive(false); controlsPanel.SetActive(true); Select(backButton); }

    void Restart() { Resume(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    void GoToMenu() { Resume(); SceneManager.LoadScene(0); }

    void OnDestroy() { if (IsPaused) { Time.timeScale = 1f; AudioListener.pause = false; IsPaused = false; } }

    static void Select(Selectable s)
    {
        if (EventSystem.current == null) { return; }
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(s.gameObject);
    }

    // ---------- construcción de la UI ----------
    void Build()
    {
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform);
        }

        root = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var dim = Rect("Dim", root.transform, Vector2.zero, Vector2.zero, true);
        dim.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.06f, 0.75f);

        mainPanel = Panel("Main", new Vector2(700, 640)).gameObject;
        Text("PAUSA", mainPanel.transform, new Vector2(0, 220), 110, new Color(0.96f, 0.79f, 0.35f));
        resumeButton = MakeButton("CONTINUAR", mainPanel.transform, new Vector2(0, 70), Resume);
        MakeButton("CONTROLES", mainPanel.transform, new Vector2(0, -40), ShowControls);
        MakeButton("REINICIAR", mainPanel.transform, new Vector2(0, -150), Restart);
        MakeButton("MENU PRINCIPAL", mainPanel.transform, new Vector2(0, -260), GoToMenu);

        controlsPanel = Panel("Controls", new Vector2(1000, 900)).gameObject;
        Text("CONTROLES", controlsPanel.transform, new Vector2(0, 350), 90, new Color(0.96f, 0.79f, 0.35f));
        var body = Text(GameSettings.ControlsText, controlsPanel.transform, new Vector2(0, 10), 50,new Color(0.93f, 0.9f, 0.8f));
        body.rectTransform.sizeDelta = new Vector2(900, 560);
        backButton = MakeButton("VOLVER", controlsPanel.transform, new Vector2(0, -360), ShowMain);
    }

    RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size, bool stretch = false)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        else { rt.anchoredPosition = pos; rt.sizeDelta = size; }
        return rt;
    }

    RectTransform Panel(string name, Vector2 size)
    {
        var rt = Rect(name, root.transform, Vector2.zero, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.05f, 0.13f, 0.14f, 0.95f);
        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.36f, 0.8f, 0.68f, 1f);
        outline.effectDistance = new Vector2(6, -6);
        return rt;
    }

    TMP_Text Text(string value, Transform parent, Vector2 pos, float size, Color color)
    {
        var rt = Rect("Text", parent, pos, new Vector2(900, size * 1.4f));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) { t.font = font; }
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(string label, Transform parent, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var rt = Rect(label, parent, pos, new Vector2(520, 90));
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.001f);
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(action);
        var text = Text(label, rt, Vector2.zero, 64, Color.white);
        text.rectTransform.sizeDelta = rt.sizeDelta;
        rt.gameObject.AddComponent<UIButtonFX>().Setup(text);
        return b;
    }
}
