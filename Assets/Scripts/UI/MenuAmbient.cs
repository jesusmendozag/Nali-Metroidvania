using UnityEngine;
using UnityEngine.UI;

// Vida para el menú: capas del fondo con vaivén, luciérnagas, título flotante y sprite animado.
public class MenuAmbient : MonoBehaviour
{
    [System.Serializable]
    public class Layer { public RectTransform rect; public float amplitude = 20f; public float speed = 0.2f; [HideInInspector] public Vector2 basePos; }

    [SerializeField] Layer[] layers;
    [SerializeField] RectTransform title;
    [SerializeField] RectTransform fireflyArea;
    [SerializeField] int fireflyCount = 28;
    [SerializeField] Color fireflyColor = new Color(0.75f, 1f, 0.6f, 1f);
    [SerializeField] Image character;
    [SerializeField] Sprite[] characterFrames;
    [SerializeField] float characterFps = 8f;

    RectTransform[] flies;
    Vector2[] flySeeds;
    Vector2 titleBase;

    void Start()
    {
        foreach (var l in layers) { if (l.rect != null) l.basePos = l.rect.anchoredPosition; }
        if (title != null) { titleBase = title.anchoredPosition; }
        SpawnFireflies();
    }

    void SpawnFireflies()
    {
        if (fireflyArea == null) { return; }
        flies = new RectTransform[fireflyCount];
        flySeeds = new Vector2[fireflyCount];
        for (int i = 0; i < fireflyCount; i++)
        {
            var go = new GameObject("Firefly", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(fireflyArea, false);
            var img = go.GetComponent<Image>();
            img.color = fireflyColor;
            img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            float size = Random.Range(5f, 11f);
            rt.sizeDelta = new Vector2(size, size);
            flies[i] = rt;
            flySeeds[i] = new Vector2(Random.value * 100f, Random.Range(0.3f, 1f));
        }
    }

    void Update()
    {
        float t = Time.unscaledTime;
        foreach (var l in layers)
        {
            if (l.rect == null) continue;
            l.rect.anchoredPosition = l.basePos + new Vector2(Mathf.Sin(t * l.speed) * l.amplitude, Mathf.Sin(t * l.speed * 0.7f) * l.amplitude * 0.25f);
        }

        if (title != null)
        {
            title.anchoredPosition = titleBase + new Vector2(0f, Mathf.Sin(t * 1.6f) * 10f);
            title.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 1.2f);
        }

        if (flies != null)
        {
            Rect area = fireflyArea.rect;
            for (int i = 0; i < flies.Length; i++)
            {
                Vector2 s = flySeeds[i];
                float x = Mathf.PerlinNoise(s.x, t * 0.05f * s.y);
                float y = Mathf.PerlinNoise(s.x + 50f, t * 0.04f * s.y);
                flies[i].anchoredPosition = new Vector2(Mathf.Lerp(area.xMin, area.xMax, x), Mathf.Lerp(area.yMin, area.yMax, y));
                var img = flies[i].GetComponent<Image>();
                var c = fireflyColor; c.a = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(t * (1.5f + s.y * 2f) + s.x));
                img.color = c;
            }
        }

        if (character != null && characterFrames != null && characterFrames.Length > 0)
        {
            character.sprite = characterFrames[(int)(t * characterFps) % characterFrames.Length];
        }
    }
}
