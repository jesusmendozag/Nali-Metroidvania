using UnityEngine;
using UnityEngine.SceneManagement;

// Estela maya de control: al tocarla se enciende el brasero y la greca brilla en jade.
// Morir te devuelve aquí en lugar del inicio del nivel.
[RequireComponent(typeof(BoxCollider2D))]
public class Checkpoint : MonoBehaviour
{
    static string savedScene;
    static Vector3 savedPosition;

    [SerializeField] SpriteRenderer glyph;
    [SerializeField] SpriteRenderer flame;
    [SerializeField] Sprite[] flameFrames;
    [SerializeField] float flameFps = 10f;
    [SerializeField] Color glyphColor = new Color(0.36f, 0.95f, 0.75f);
    [SerializeField] AudioClip activateSound;

    HintText label;
    bool active;
    float nextEmber;

    public static bool TryGet(out Vector3 position)
    {
        position = savedPosition;
        return savedScene == SceneManager.GetActiveScene().path;
    }

    public static void Clear() { savedScene = null; }

    void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        label = GetComponentInChildren<HintText>(true);
        active = TryGet(out Vector3 p) && Vector3.Distance(p, transform.position) < 0.5f;
        Refresh();
    }

    void Update()
    {
        if (!active) { return; }
        float t = Time.time;
        if (flame != null && flameFrames != null && flameFrames.Length > 0)
        {
            flame.sprite = flameFrames[(int)(t * flameFps) % flameFrames.Length];
            float s = 1f + Mathf.Sin(t * 13f) * 0.05f;
            flame.transform.localScale = new Vector3(1f, s, 1f);
            if (t >= nextEmber)
            {
                nextEmber = t + Random.Range(0.15f, 0.4f);
                GameFX.Ember(flame.transform.position + Vector3.up * 0.4f);
            }
        }
        if (glyph != null)
        {
            var c = glyphColor; c.a = 0.65f + 0.35f * Mathf.Sin(t * 3f);
            glyph.color = c;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (active || !other.CompareTag("Player")) { return; }
        active = true;
        savedScene = SceneManager.GetActiveScene().path;
        savedPosition = transform.position;
        Refresh();
        Vector3 fx = flame != null ? flame.transform.position : transform.position + Vector3.up * 2f;
        GameFX.Sparks(fx, new Color(1f, 0.7f, 0.25f), 20);
        GameFX.Sparks(glyph != null ? glyph.bounds.center : transform.position, glyphColor, 14);
        if (activateSound != null) { AudioSource.PlayClipAtPoint(activateSound, Camera.main.transform.position); }
        if (label != null) { label.ShowFor(2.5f); }
    }

    void Refresh()
    {
        if (flame != null) { flame.enabled = active; }
        if (glyph != null) { glyph.color = active ? glyphColor : Color.clear; }
    }
}
