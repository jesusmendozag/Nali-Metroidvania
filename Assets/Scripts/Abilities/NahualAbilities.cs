using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Nahuales: espíritus animales que dan habilidades a Nali.
//  Quetzal  - doble salto (Espacio en el aire)
//  Jaguar   - ataque fuerte (mantener J y soltar) que rompe muros agrietados
//  Armadillo- parry (K / RB): bloquea y devuelve el golpe
//  Ajolote  - curarse (H / LB), gasta tonalli
//  Aguila   - lanzar pluma (L / clic derecho / Y), gasta tonalli
[RequireComponent(typeof(PlayerMovement))]
public class NahualAbilities : MonoBehaviour
{
    public enum Nahual { Quetzal, Jaguar, Armadillo, Ajolote, Aguila }

    // Progreso de la partida (sobrevive a reinicios de escena; se reinicia desde el menú)
    static bool[] unlocked = new bool[5];
    public static bool HasWeapon = true;
    static bool progressInitialized;

    [Header("Alpha")]
    [SerializeField] bool alphaUnlockAllButQuetzal = true;

    [Header("Tonalli (energía)")]
    [SerializeField] float maxTonalli = 100f;
    [SerializeField] float tonalliPerHit = 12f;
    [SerializeField] float healCost = 50f;
    [SerializeField] int healAmount = 30;
    [SerializeField] float featherCost = 25f;

    [Header("Jaguar")]
    [SerializeField] float chargeTime = 0.4f;
    [SerializeField] int strongDamage = 3;
    [SerializeField] float strongRadius = 1.5f;

    [Header("Armadillo")]
    [SerializeField] float parryWindow = 0.25f;
    [SerializeField] float parryCooldown = 0.6f;

    public static readonly Color[] Colors =
    {
        new Color(0.35f, 1f, 0.55f),   // quetzal
        new Color(1f, 0.78f, 0.3f),    // jaguar
        new Color(0.78f, 0.6f, 0.42f), // armadillo
        new Color(1f, 0.55f, 0.75f),   // ajolote
        new Color(0.95f, 0.95f, 1f),   // águila
    };
    static readonly string[] Names = { "QUETZAL", "JAGUAR", "ARMADILLO", "AJOLOTE", "AGUILA" };
    static readonly string[] Keys = { "ESP x2", "MANTEN J", "K", "H", "L" };

    PlayerMovement player;
    Rigidbody2D rb;
    SpriteRenderer sprite;
    InputAction attackAction;
    float tonalli;
    bool airJumpUsed;
    float attackHeldTime;
    bool charging;
    float parryUntil, parryReadyAt;
    bool busy;

    Image tonalliFill;
    Image[] icons = new Image[5];

    public static bool IsUnlocked(Nahual n) => unlocked[(int)n];
    public static void Unlock(Nahual n) => unlocked[(int)n] = true;

    public static void ResetProgress()
    {
        unlocked = new bool[5];
        HasWeapon = true;
        progressInitialized = false;
    }

    void Awake()
    {
        player = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        var pi = GetComponent<PlayerInput>();
        if (pi != null) attackAction = pi.actions["Attack"];
        if (!progressInitialized)
        {
            progressInitialized = true;
            if (alphaUnlockAllButQuetzal) for (int i = 1; i < 5; i++) unlocked[i] = true;
        }
        tonalli = maxTonalli;
        if (FindAnyObjectByType<GameHUD>() == null) BuildHUD();   // escenas sin HUD unificado
    }

    void Update()
    {
        if (player.IsGrounded) airJumpUsed = false;
        RefreshHUD();
        if (!player.CanAct || PauseMenu.IsPaused || busy) { charging = false; attackHeldTime = 0f; return; }

        ChargeAttack();
        var kb = Keyboard.current; var gp = Gamepad.current; var mouse = Mouse.current;
        if (Pressed(kb?.kKey, gp?.rightShoulder)) Parry();
        if (Pressed(kb?.hKey, gp?.leftShoulder)) StartCoroutine(Heal());
        if (Pressed(kb?.lKey, gp?.buttonNorth) || (mouse != null && mouse.rightButton.wasPressedThisFrame)) ThrowFeather();
    }

    static bool Pressed(UnityEngine.InputSystem.Controls.ButtonControl a, UnityEngine.InputSystem.Controls.ButtonControl b)
        => (a != null && a.wasPressedThisFrame) || (b != null && b.wasPressedThisFrame);

    public void GainTonalli(float amount) { tonalli = Mathf.Min(maxTonalli, tonalli + amount); }
    public void OnEnemyHit() => GainTonalli(tonalliPerHit);

    // ---------- Quetzal: doble salto ----------
    public bool TryAirJump()
    {
        if (!IsUnlocked(Nahual.Quetzal) || airJumpUsed || busy) return false;
        airJumpUsed = true;
        Vector2 feet = transform.position;
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            GameFX.Glow(feet + new Vector2(Mathf.Cos(a) * 0.6f, Mathf.Sin(a) * 0.25f), Colors[0], new Vector2(Mathf.Cos(a) * 2.5f, -1.5f), 0.12f, 0.5f);
        }
        Flash(Colors[0], 0.12f);
        return true;
    }

    // ---------- Jaguar: ataque fuerte cargado ----------
    void ChargeAttack()
    {
        if (!IsUnlocked(Nahual.Jaguar) || !HasWeapon || attackAction == null) return;
        if (attackAction.IsPressed())
        {
            attackHeldTime += Time.deltaTime;
            if (attackHeldTime >= chargeTime)
            {
                if (!charging) { charging = true; Flash(Colors[1], 0.1f); }
                if (Random.value < 0.5f) GameFX.Glow((Vector2)transform.position + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 2.4f)), Colors[1], Vector2.up * 1.5f, 0.1f, 0.4f);
                sprite.color = Color.Lerp(Color.white, Colors[1], 0.35f + 0.25f * Mathf.Sin(Time.time * 25f));
            }
        }
        else
        {
            if (charging) StartCoroutine(StrongAttack());
            charging = false;
            attackHeldTime = 0f;
            sprite.color = Color.white;
        }
    }

    IEnumerator StrongAttack()
    {
        busy = true;
        player.PlayAttack();
        rb.linearVelocity = new Vector2(player.Facing * 9f, rb.linearVelocityY);
        yield return new WaitForSeconds(0.1f);
        Vector2 center = player.AttackPoint != null ? (Vector2)player.AttackPoint.position + new Vector2(player.Facing * 0.4f, 0f) : (Vector2)transform.position;

        // arco de zarpazo
        for (int i = 0; i < 18; i++)
        {
            float a = Mathf.Lerp(-70f, 70f, i / 17f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a) * player.Facing, Mathf.Sin(a));
            GameFX.Glow(center + dir * strongRadius * 0.8f, Colors[1], dir * 4f, 0.16f, 0.35f);
        }
        bool hit = false;
        var seen = new System.Collections.Generic.HashSet<EnemyMovement>();
        foreach (var c in Physics2D.OverlapCircleAll(center, strongRadius, LayerMask.GetMask("Enemy")))
        {
            var e = c.GetComponentInParent<EnemyMovement>();
            if (e == null || e.IsDead || !seen.Add(e)) continue;
            e.TakeHit(strongDamage, transform.position);
            OnEnemyHit();
            hit = true;
        }
        foreach (var bt in FindObjectsByType<BreakableTilemap>(FindObjectsSortMode.None))
            hit |= bt.BreakAt(center, strongRadius);
        GameFX.Shake(hit ? 1.1f : 0.5f);
        if (hit) GameFX.HitStop(0.09f);
        yield return new WaitForSeconds(0.25f);
        busy = false;
    }

    // ---------- Armadillo: parry ----------
    void Parry()
    {
        if (!IsUnlocked(Nahual.Armadillo) || Time.time < parryReadyAt) return;
        parryUntil = Time.time + parryWindow;
        parryReadyAt = Time.time + parryCooldown;
        StartCoroutine(ShellRing());
    }

    IEnumerator ShellRing()
    {
        float end = parryUntil;
        while (Time.time < end)
        {
            float a = Time.time * 30f;
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.3f;
            GameFX.Glow(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.3f, Colors[2], Vector2.zero, 0.14f, 0.2f);
            GameFX.Glow(c + new Vector2(Mathf.Cos(a + Mathf.PI), Mathf.Sin(a + Mathf.PI)) * 1.3f, Colors[2], Vector2.zero, 0.14f, 0.2f);
            sprite.color = Color.Lerp(Color.white, Colors[2], 0.4f);
            yield return null;
        }
        sprite.color = Color.white;
    }

    // Llamado por PlayerMovement antes de recibir daño. true = golpe bloqueado.
    public bool TryParry(Vector2 source)
    {
        if (Time.time > parryUntil) return false;
        parryUntil = 0f;
        Vector2 c = (Vector2)transform.position + Vector2.up * 1.3f;
        GameFX.Sparks(c, Colors[2], 26);
        GameFX.HitStop(0.12f);
        GameFX.Shake(0.6f);
        foreach (var col in Physics2D.OverlapCircleAll(c, 2.2f, LayerMask.GetMask("Enemy")))
        {
            var e = col.GetComponentInParent<EnemyMovement>();
            if (e != null && !e.IsDead) { e.TakeHit(1, transform.position); OnEnemyHit(); break; }
        }
        return true;
    }

    // ---------- Ajolote: curación ----------
    IEnumerator Heal()
    {
        if (!IsUnlocked(Nahual.Ajolote) || tonalli < healCost || !player.IsGrounded) yield break;
        var session = FindAnyObjectByType<Gamesession>();
        if (session == null) yield break;
        busy = true;
        tonalli -= healCost;
        player.SetControl(false);
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            Vector2 p = (Vector2)transform.position + new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0f, 0.6f));
            GameFX.Glow(p, Colors[3], Vector2.up * Random.Range(1.5f, 3f), Random.Range(0.08f, 0.16f), 0.7f);
            sprite.color = Color.Lerp(Color.white, Colors[3], 0.5f + 0.3f * Mathf.Sin(t * 30f));
            yield return null;
        }
        session.AddToHealth(healAmount);
        GameFX.Sparks((Vector2)transform.position + Vector2.up * 1.4f, Colors[3], 20);
        sprite.color = Color.white;
        player.SetControl(true);
        busy = false;
    }

    // ---------- Águila: pluma ----------
    void ThrowFeather()
    {
        if (!IsUnlocked(Nahual.Aguila) || tonalli < featherCost) return;
        tonalli -= featherCost;
        player.PlayAttack();
        Vector2 start = (Vector2)transform.position + new Vector2(player.Facing * 0.8f, 1.5f);
        FeatherProjectile.Spawn(start, player.Facing, this);
    }

    // ---------- efectos ----------
    void Flash(Color c, float time) { StartCoroutine(FlashRoutine(c, time)); }
    IEnumerator FlashRoutine(Color c, float time)
    {
        sprite.color = Color.Lerp(Color.white, c, 0.7f);
        yield return new WaitForSeconds(time);
        sprite.color = Color.white;
    }

    // ---------- HUD: barra de tonalli + íconos de nahuales ----------
    void BuildHUD()
    {
        var canvas = UIFactory.Canvas("HUD_Nahuales", null, 10);
        var root = UIFactory.Rect("Root", canvas.transform, Vector2.zero, new Vector2(700, 160));
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(40f, -140f);

        var label = UIFactory.Text("TONALLI", root, new Vector2(70, -18), 30, new Color(0.55f, 1f, 0.9f), 200);
        label.alignment = TMPro.TextAlignmentOptions.Left;
        var back = UIFactory.Rect("BarBack", root, new Vector2(330, -18), new Vector2(380, 22));
        back.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.85f);
        var fill = UIFactory.Rect("Fill", back, Vector2.zero, Vector2.zero, true);
        tonalliFill = fill.gameObject.AddComponent<Image>();
        tonalliFill.color = new Color(0.4f, 1f, 0.85f);
        tonalliFill.type = Image.Type.Filled;
        tonalliFill.fillMethod = Image.FillMethod.Horizontal;
        tonalliFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

        for (int i = 0; i < 5; i++)
        {
            var slot = UIFactory.Rect(Names[i], root, new Vector2(45 + i * 120, -85), new Vector2(64, 64));
            slot.localRotation = Quaternion.Euler(0, 0, 45);
            icons[i] = slot.gameObject.AddComponent<Image>();
            var outline = slot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(3, -3);
            var letter = UIFactory.Text(Names[i].Substring(0, 1), root, new Vector2(45 + i * 120, -85), 40, new Color(0.05f, 0.06f, 0.1f), 64);
            var key = UIFactory.Text(Keys[i], root, new Vector2(45 + i * 120, -140), 22, UIFactory.Cream, 140);
        }
    }

    void RefreshHUD()
    {
        var hud = GameHUD.Instance;
        if (tonalliFill != null) tonalliFill.fillAmount = tonalli / maxTonalli;
        if (hud != null) hud.SetTonalli(tonalli / maxTonalli);
        for (int i = 0; i < 5; i++)
        {
            if (icons[i] == null && hud == null) continue;
            bool on = unlocked[i];
            if (i == 0 && on && airJumpUsed) on = false;                       // doble salto gastado
            if (i == 2 && Time.time < parryReadyAt) on = false;                // parry en espera
            if (i == 3 && tonalli < healCost) on = false;
            if (i == 4 && tonalli < featherCost) on = false;
            Color c = unlocked[i] ? (on ? Colors[i] : Color.Lerp(Colors[i], Color.black, 0.65f)) : new Color(0.15f, 0.15f, 0.18f, 0.8f);
            if (icons[i] != null) icons[i].color = c;
            if (hud != null) hud.SetIcon(i, c);
        }
    }
}

// Pluma del águila: vuela recta, daña al primer enemigo y se rompe contra paredes.
public class FeatherProjectile : MonoBehaviour
{
    static Sprite featherSprite;
    float dir;
    NahualAbilities owner;
    float life = 1.4f;

    public static void Spawn(Vector2 pos, float dir, NahualAbilities owner)
    {
        var go = new GameObject("Pluma");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = FeatherSprite();
        sr.sortingOrder = 20;
        sr.flipX = dir < 0;
        var f = go.AddComponent<FeatherProjectile>();
        f.dir = dir; f.owner = owner;
    }

    static Sprite FeatherSprite()
    {
        if (featherSprite != null) return featherSprite;
        string[] g =
        {
            "..........WW....",
            "....WWWWWWWWW...",
            "WWWWGGGGGGGGGWW.",
            "..YYYYYYYYYYYYYY",
            "WWWWGGGGGGGGGWW.",
            "....WWWWWWWWW...",
            "..........WW....",
        };
        var tex = new Texture2D(16, 7) { filterMode = FilterMode.Point };
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 16; x++)
            {
                char c = g[6 - y][x];
                tex.SetPixel(x, y, c == 'W' ? Color.white : c == 'G' ? new Color(0.8f, 0.85f, 0.95f) : c == 'Y' ? new Color(1f, 0.85f, 0.4f) : Color.clear);
            }
        tex.Apply();
        featherSprite = Sprite.Create(tex, new Rect(0, 0, 16, 7), new Vector2(0.5f, 0.5f), 16f);
        return featherSprite;
    }

    void Update()
    {
        transform.position += new Vector3(dir * 22f * Time.deltaTime, Mathf.Sin(Time.time * 30f) * 0.01f, 0f);
        GameFX.Glow(transform.position, NahualAbilities.Colors[4], Vector2.zero, 0.08f, 0.25f);
        life -= Time.deltaTime;
        var enemy = Physics2D.OverlapCircle(transform.position, 0.4f, LayerMask.GetMask("Enemy"));
        if (enemy != null)
        {
            var e = enemy.GetComponentInParent<EnemyMovement>();
            if (e != null && !e.IsDead) { e.TakeHit(1, transform.position - Vector3.right * dir); owner?.OnEnemyHit(); Burst(); return; }
        }
        if (Physics2D.OverlapCircle(transform.position, 0.15f, LayerMask.GetMask("Ground")) != null || life <= 0f) Burst();
    }

    void Burst()
    {
        GameFX.Sparks(transform.position, NahualAbilities.Colors[4], 10);
        Destroy(gameObject);
    }
}
