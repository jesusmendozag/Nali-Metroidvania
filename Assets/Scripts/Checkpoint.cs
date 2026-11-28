using UnityEngine;
using UnityEngine.SceneManagement;

// Gema de control: al tocarla, morir te devuelve aquí en lugar del inicio del nivel.
[RequireComponent(typeof(BoxCollider2D))]
public class Checkpoint : MonoBehaviour
{
    static string savedScene;
    static Vector3 savedPosition;

    [SerializeField] Color inactiveColor = new Color(0.45f, 0.5f, 0.5f);
    [SerializeField] Color activeColor = new Color(0.36f, 0.95f, 0.75f);
    [SerializeField] AudioClip activateSound;

    SpriteRenderer gem;
    HintText label;
    bool active;
    Vector3 gemBase;

    public static bool TryGet(out Vector3 position)
    {
        position = savedPosition;
        return savedScene == SceneManager.GetActiveScene().path;
    }

    public static void Clear() { savedScene = null; }

    void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        gem = GetComponentInChildren<SpriteRenderer>();
        label = GetComponentInChildren<HintText>(true);
        if (gem != null) { gemBase = gem.transform.localPosition; }
        active = TryGet(out Vector3 p) && Vector3.Distance(p, transform.position) < 0.5f;
        Refresh();
    }

    void Update()
    {
        if (gem == null) { return; }
        float t = Time.time;
        gem.transform.localPosition = gemBase + Vector3.up * Mathf.Sin(t * 2.5f) * 0.15f;
        if (active)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 5f);
            gem.color = activeColor * pulse + new Color(0, 0, 0, 1f - pulse);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (active || !other.CompareTag("Player")) { return; }
        active = true;
        savedScene = SceneManager.GetActiveScene().path;
        savedPosition = transform.position;
        Refresh();
        GameFX.Sparks(gem != null ? gem.transform.position : transform.position, activeColor, 24);
        if (activateSound != null) { AudioSource.PlayClipAtPoint(activateSound, Camera.main.transform.position); }
        if (label != null) { label.ShowFor(2.5f); }
    }

    void Refresh()
    {
        if (gem != null) { gem.color = active ? activeColor : inactiveColor; }
    }
}
