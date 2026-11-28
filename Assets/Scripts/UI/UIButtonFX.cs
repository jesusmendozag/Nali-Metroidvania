using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Feedback de botón: escala, color, flecha indicadora y sonido. Ratón y teclado/mando se comportan igual.
public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
{
    [SerializeField] TMP_Text label;
    [SerializeField] GameObject indicator;
    [SerializeField] Color normalColor = new Color(0.93f, 0.9f, 0.8f);
    [SerializeField] Color selectedColor = new Color(0.96f, 0.79f, 0.35f);
    [SerializeField] float selectedScale = 1.08f;
    [SerializeField] AudioClip hoverSound;
    [SerializeField] AudioClip clickSound;

    static AudioSource sharedSource;
    bool selected;

    public void Setup(TMP_Text text, GameObject arrow = null)
    {
        label = text;
        indicator = arrow;
        SetSelected(selected, true);
    }

    void OnEnable() { SetSelected(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject, true); }

    void Update()
    {
        float target = selected ? selectedScale : 1f;
        float s = Mathf.Lerp(transform.localScale.x, target, 18f * Time.unscaledDeltaTime);
        transform.localScale = new Vector3(s, s, 1f);
        if (indicator != null && selected)
        {
            indicator.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.08f);
        }
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (GetComponent<Selectable>().interactable) { EventSystem.current.SetSelectedGameObject(gameObject); }
    }

    public void OnSelect(BaseEventData e) { SetSelected(true, false); }
    public void OnDeselect(BaseEventData e) { SetSelected(false, true); }
    public void OnSubmit(BaseEventData e) { Play(clickSound, 1f); }
    public void OnPointerClick(PointerEventData e) { Play(clickSound, 1f); }

    void SetSelected(bool value, bool silent)
    {
        if (value && !selected && !silent) { Play(hoverSound, 1.4f); }
        selected = value;
        if (label != null) { label.color = value ? selectedColor : normalColor; }
        if (indicator != null) { indicator.SetActive(value); }
    }

    static void Play(AudioClip clip, float pitch)
    {
        if (clip == null) { return; }
        if (sharedSource == null)
        {
            var go = new GameObject("UIAudio");
            DontDestroyOnLoad(go);
            sharedSource = go.AddComponent<AudioSource>();
            sharedSource.ignoreListenerPause = true;
        }
        sharedSource.pitch = pitch;
        sharedSource.PlayOneShot(clip, 0.6f);
    }
}
