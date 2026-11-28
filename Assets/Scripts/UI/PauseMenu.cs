using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú de pausa construido por código: se crea solo en cualquier escena con jugador.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    public static bool Blocked;   // p. ej. durante la pantalla de nivel completado

    GameObject root, mainPanel, controlsPanel;
    Button resumeButton, backButton;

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
        Blocked = false;
        Build();
        root.SetActive(false);
    }

    void Update()
    {
        if (Blocked) { return; }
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

    void ShowMain() { mainPanel.SetActive(true); controlsPanel.SetActive(false); UIFactory.Select(resumeButton); }
    void ShowControls() { mainPanel.SetActive(false); controlsPanel.SetActive(true); UIFactory.Select(backButton); }

    void Restart() { Resume(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    void GoToMenu() { Resume(); Checkpoint.Clear(); SceneManager.LoadScene(0); }

    void OnDestroy() { if (IsPaused) { Time.timeScale = 1f; AudioListener.pause = false; IsPaused = false; } }

    void Build()
    {
        root = UIFactory.Canvas("PauseCanvas", transform, 100);
        UIFactory.Dim(root.transform);

        mainPanel = UIFactory.Panel("Main", root.transform, new Vector2(700, 640)).gameObject;
        UIFactory.Text("PAUSA", mainPanel.transform, new Vector2(0, 220), 110, UIFactory.Gold);
        resumeButton = UIFactory.Button("CONTINUAR", mainPanel.transform, new Vector2(0, 70), Resume);
        UIFactory.Button("CONTROLES", mainPanel.transform, new Vector2(0, -40), ShowControls);
        UIFactory.Button("REINICIAR", mainPanel.transform, new Vector2(0, -150), Restart);
        UIFactory.Button("MENU PRINCIPAL", mainPanel.transform, new Vector2(0, -260), GoToMenu);

        controlsPanel = UIFactory.Panel("Controls", root.transform, new Vector2(1000, 900)).gameObject;
        UIFactory.Text("CONTROLES", controlsPanel.transform, new Vector2(0, 350), 90, UIFactory.Gold);
        var body = UIFactory.Text(GameSettings.ControlsText, controlsPanel.transform, new Vector2(0, 10), 50, UIFactory.Cream);
        body.rectTransform.sizeDelta = new Vector2(900, 560);
        backButton = UIFactory.Button("VOLVER", controlsPanel.transform, new Vector2(0, -360), ShowMain);
    }
}
