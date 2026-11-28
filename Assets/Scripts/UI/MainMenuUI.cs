using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Menú principal: paneles Principal / Controles / Opciones, navegación con teclado o mando.
public class MainMenuUI : MonoBehaviour
{
    [SerializeField] string firstLevelPath = "Assets/_Scenes/Nivel1_Cueva.unity";
    [SerializeField] GameObject mainPanel;
    [SerializeField] GameObject controlsPanel;
    [SerializeField] GameObject optionsPanel;
    [SerializeField] GameObject creditsPanel;
    [SerializeField] Selectable mainFirst;
    [SerializeField] Selectable controlsFirst;
    [SerializeField] Selectable optionsFirst;
    [SerializeField] Selectable creditsFirst;
    [SerializeField] TMP_Text controlsText;
    [SerializeField] Slider volumeSlider;
    [SerializeField] Toggle fullscreenToggle;

    bool starting;

    void Start()
    {
        Time.timeScale = 1f;
        if (controlsText != null) { controlsText.text = GameSettings.ControlsText; }
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
            volumeSlider.onValueChanged.AddListener(v => GameSettings.Volume = v);
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            fullscreenToggle.onValueChanged.AddListener(v => GameSettings.Fullscreen = v);
        }
        ShowMain();
    }

    void Update()
    {
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back && !mainPanel.activeSelf) { ShowMain(); }

        // Si el ratón deseleccionó todo, el teclado recupera el foco.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
        {
            bool nav = (Keyboard.current != null && (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame
                        || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame))
                       || (Gamepad.current != null && Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.25f);
            if (nav) { Focus(CurrentFirst()); }
        }
    }

    Selectable CurrentFirst() => controlsPanel.activeSelf ? controlsFirst : optionsPanel.activeSelf ? optionsFirst
                                 : creditsPanel != null && creditsPanel.activeSelf ? creditsFirst : mainFirst;

    public void Play()
    {
        if (starting) { return; }
        starting = true;
        Checkpoint.Clear();
        NahualAbilities.ResetProgress();
        Relic.ResetProgress();
        MusicManager.FadeOutAll(1f);
        int index = SceneUtility.GetBuildIndexByScenePath(firstLevelPath);
        if (index < 0) { index = 2; }
        if (TransicionEscenasUI.instancia != null) { TransicionEscenasUI.instancia.DisolverSalida(index); }
        else { SceneManager.LoadScene(index); }
    }

    public void ShowMain() { Show(mainPanel, mainFirst); }
    public void ShowControls() { Show(controlsPanel, controlsFirst); }
    public void ShowOptions() { Show(optionsPanel, optionsFirst); }
    public void ShowCredits() { Show(creditsPanel, creditsFirst); }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void Show(GameObject panel, Selectable first)
    {
        mainPanel.SetActive(panel == mainPanel);
        controlsPanel.SetActive(panel == controlsPanel);
        optionsPanel.SetActive(panel == optionsPanel);
        if (creditsPanel != null) { creditsPanel.SetActive(panel == creditsPanel); }
        var rt = (RectTransform)panel.transform;
        rt.localScale = Vector3.one * 0.92f;
        LeanTween.cancel(panel);
        LeanTween.scale(panel, Vector3.one, 0.25f).setEaseOutBack().setIgnoreTimeScale(true);
        Focus(first);
    }

    static void Focus(Selectable s)
    {
        if (s == null || EventSystem.current == null) { return; }
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(s.gameObject);
    }
}
