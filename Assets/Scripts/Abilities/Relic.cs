using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Reliquia en la cima de la pirámide: el Bastón de los Nahuales.
// Al tocarla: escena animada donde Nali obtiene el arma y el espíritu del Quetzal (doble salto).
public class Relic : MonoBehaviour
{
    static bool collected;   // durante la partida

    SpriteRenderer staff, aura;
    Light2D glow;
    Vector3 basePos;
    bool playing;

    public static void ResetProgress() { collected = false; }

    void Awake()
    {
        if (collected) { NahualAbilities.HasWeapon = true; Destroy(gameObject); return; }
        NahualAbilities.HasWeapon = false;
        basePos = transform.position;

        var box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true; box.size = new Vector2(2.5f, 3f); box.offset = new Vector2(0f, 1.2f);

        aura = NewSprite("Aura", Circle(24, new Color(0.45f, 1f, 0.85f, 0.35f)), 16f, 9);
        staff = NewSprite("Baston", Grid(StaffArt, StaffColor), 12f, 10);
        staff.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        aura.transform.localPosition = staff.transform.localPosition;

        glow = gameObject.AddComponent<Light2D>();
        glow.lightType = Light2D.LightType.Point;
        glow.pointLightOuterRadius = 5f; glow.intensity = 1.2f; glow.color = new Color(0.45f, 1f, 0.85f);
    }

    void Update()
    {
        if (playing || staff == null) return;
        float t = Time.time;
        staff.transform.localPosition = new Vector3(0f, 1.6f + Mathf.Sin(t * 2f) * 0.15f, 0f);
        aura.transform.localPosition = staff.transform.localPosition;
        aura.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 3f) * 0.1f);
        if (Random.value < 0.3f) GameFX.Glow((Vector2)staff.transform.position + Random.insideUnitCircle * 0.6f, NahualAbilities.Colors[0], Vector2.up * 0.8f, 0.08f, 0.8f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (playing || collected || !other.CompareTag("Player")) return;
        var player = other.GetComponent<PlayerMovement>();
        if (player == null) return;
        StartCoroutine(Sequence(player));
    }

    IEnumerator Sequence(PlayerMovement player)
    {
        playing = true;
        collected = true;
        PauseMenu.Blocked = true;
        player.SetControl(false);
        var cam = FindAnyObjectByType<CinemachineCamera>();
        float startSize = cam != null ? cam.Lens.OrthographicSize : 8f;
        var deco = GameObject.Find("Deco") != null ? GameObject.Find("Deco").GetComponent<Tilemap>() : null;
        Vector3 hand = player.transform.position + Vector3.up * 1.6f + Vector3.right * player.Facing * 0.5f;

        // 1. Zoom y la greca de la pirámide se enciende
        yield return Tween(1.2f, k =>
        {
            if (cam != null) { var l = cam.Lens; l.OrthographicSize = Mathf.Lerp(startSize, 5.5f, Smooth(k)); cam.Lens = l; }
            if (deco != null) deco.color = Color.Lerp(Color.white, new Color(1.6f, 2.2f, 2f), k);
            glow.intensity = Mathf.Lerp(1.2f, 3f, k);
        });

        // 2. El bastón gira y vuela a la mano de Nali
        Vector3 from = staff.transform.position;
        yield return Tween(0.9f, k =>
        {
            float e = Smooth(k);
            staff.transform.position = Vector3.Lerp(from, hand, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.5f;
            staff.transform.rotation = Quaternion.Euler(0f, 0f, e * 720f);
            aura.transform.position = staff.transform.position;
            GameFX.Glow(staff.transform.position, NahualAbilities.Colors[0], Vector2.zero, 0.12f, 0.5f);
        });
        player.PlayAttack();
        staff.enabled = false; aura.enabled = false;
        NahualAbilities.HasWeapon = true;
        ScreenFlash(new Color(0.7f, 1f, 0.9f), 0.5f);
        GameFX.Shake(1f);
        GameFX.Sparks(hand, NahualAbilities.Colors[0], 30);
        yield return new WaitForSeconds(0.5f);

        // 3. Aparece el espíritu del Quetzal, vuela en círculos y se funde con Nali
        var bird = NewSprite("EspirituQuetzal", Grid(QuetzalArt, QuetzalColor), 10f, 25);
        bird.transform.SetParent(null);
        Vector3 center = player.transform.position + Vector3.up * 1.5f;
        yield return Tween(2.4f, k =>
        {
            float ang = k * Mathf.PI * 4f;
            float r = Mathf.Lerp(3.2f, 0.2f, k * k);
            Vector3 p = center + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.6f + Mathf.Sin(k * 20f) * 0.15f, 0f);
            Vector3 vel = p - bird.transform.position;
            bird.transform.position = p;
            if (vel.x != 0f) bird.flipX = vel.x < 0f;
            bird.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.4f, k);
            bird.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(Time.time * 20f));
            for (int i = 0; i < 2; i++)
                GameFX.Glow(p + (Vector3)Random.insideUnitCircle * 0.2f, Random.value > 0.3f ? NahualAbilities.Colors[0] : new Color(1f, 0.35f, 0.3f), -vel * 3f, Random.Range(0.08f, 0.16f), 0.6f);
        });
        Destroy(bird.gameObject);
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * Mathf.PI * 2f;
            GameFX.Glow(center, NahualAbilities.Colors[0], new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6f, 0.18f, 0.6f);
        }
        ScreenFlash(Color.white, 0.7f);
        GameFX.Shake(1.4f);
        GameFX.HitStop(0.12f);
        NahualAbilities.Unlock(NahualAbilities.Nahual.Quetzal);

        // 4. Cartel con el nombre del nahual
        yield return Banner("NAHUAL DEL QUETZAL", "Pulsa  ESPACIO  en el aire para el  DOBLE SALTO\nJ  para atacar con el baston");

        // 5. Vuelta a la normalidad
        yield return Tween(0.8f, k =>
        {
            if (cam != null) { var l = cam.Lens; l.OrthographicSize = Mathf.Lerp(5.5f, startSize, Smooth(k)); cam.Lens = l; }
            if (deco != null) deco.color = Color.Lerp(new Color(1.6f, 2.2f, 2f), new Color(1.2f, 1.5f, 1.4f), k);
            glow.intensity = Mathf.Lerp(3f, 0.8f, k);
        });
        player.SetControl(true);
        PauseMenu.Blocked = false;
        playing = false;
    }

    // ---------- utilidades de animación ----------
    static float Smooth(float k) => k * k * (3f - 2f * k);

    static IEnumerator Tween(float time, System.Action<float> step)
    {
        for (float t = 0f; t < time; t += Time.deltaTime) { step(t / time); yield return null; }
        step(1f);
    }

    static void ScreenFlash(Color color, float time)
    {
        var canvas = UIFactory.Canvas("Flash", null, 200);
        var img = UIFactory.Rect("Img", canvas.transform, Vector2.zero, Vector2.zero, true).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        LeanTween.value(canvas, 1f, 0f, time).setOnUpdate(a => img.color = new Color(color.r, color.g, color.b, a)).setOnComplete(() => Destroy(canvas));
    }

    static IEnumerator Banner(string title, string body)
    {
        var canvas = UIFactory.Canvas("Banner", null, 150);
        var group = canvas.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        var band = UIFactory.Rect("Band", canvas.transform, new Vector2(0, 180), new Vector2(4000, 260));
        band.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.05f, 0.75f);
        var t = UIFactory.Text(title, canvas.transform, new Vector2(0, 230), 96, NahualAbilities.Colors[0], 1600);
        UIFactory.Text(body, canvas.transform, new Vector2(0, 120), 44, UIFactory.Cream, 1600).rectTransform.sizeDelta = new Vector2(1600, 140);
        t.transform.localScale = Vector3.one * 1.4f;
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.5f)
        {
            group.alpha = k;
            t.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, Smooth(k));
            yield return null;
        }
        group.alpha = 1f;
        yield return new WaitForSeconds(2.6f);
        for (float k = 1f; k > 0f; k -= Time.deltaTime / 0.6f) { group.alpha = k; yield return null; }
        Destroy(canvas);
    }

    SpriteRenderer NewSprite(string name, Sprite s, float unused, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = s;
        sr.sortingOrder = order;
        return sr;
    }

    // ---------- pixel art ----------
    static readonly string[] StaffArt =
    {
        "..jj..", ".jJJj.", "jJWWJj", ".jJJj.", "..OO..", ".gOOg.", "..OO..", "..OO..", "..OO..", "..OO..",
        "..OO..", "..OO..", ".rOOr.", "..OO..", "..OO..", "..OO..", "..OO..", "..OO..", "..OO..", "..OO..",
        ".gOOg.", "..OO..", "..OO..", "...O..",
    };
    static Color StaffColor(char c) => c == 'j' ? new Color(0.55f, 1f, 0.9f) : c == 'J' ? new Color(0.2f, 0.7f, 0.6f) : c == 'W' ? Color.white
        : c == 'O' ? new Color(0.55f, 0.36f, 0.2f) : c == 'g' ? new Color(0.35f, 1f, 0.55f) : c == 'r' ? new Color(0.95f, 0.3f, 0.25f) : Color.clear;

    static readonly string[] QuetzalArt =
    {
        "......gg..........",
        "....ggGGg.........",
        "...gGGWGGgy.......",
        "..gGGGGGGGyy......",
        ".gGGGGGGRR........",
        "gGGGGGGRRRR.......",
        "..ggGGGGRRGgggg...",
        ".....gGGGGgGGGggg.",
        "......gg....gGGggg",
        ".............gggg.",
        "...............gg.",
    };
    static Color QuetzalColor(char c) => c == 'g' ? new Color(0.45f, 1f, 0.6f) : c == 'G' ? new Color(0.15f, 0.7f, 0.45f) : c == 'R' ? new Color(1f, 0.3f, 0.3f)
        : c == 'y' ? new Color(1f, 0.85f, 0.3f) : c == 'W' ? Color.white : Color.clear;

    static Sprite Grid(string[] rows, System.Func<char, Color> pal)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, h - 1 - y, pal(rows[y][x]));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 10f);
    }

    static Sprite Circle(int size, Color c)
    {
        var tex = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                tex.SetPixel(x, y, new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 10f);
    }
}
