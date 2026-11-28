using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Mejoras del nivel 1 (Game_CenoteV2) manteniendo el recorrido original.
// Todo lo nuevo vive bajo "_NivelMejoras" y se puede regenerar.
public static class NaliLevelBuilder
{
    const string SCENE = "Assets/_Scenes/Game_CenoteV2.unity";
    const string ROOT = "_NivelMejoras";
    static int groundMask;
    static Transform root;

    [MenuItem("Nali/5 Mejorar nivel 1")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(SCENE);
        groundMask = LayerMask.GetMask("Ground");
        Physics2D.SyncTransforms();

        var old = GameObject.Find(ROOT);
        if (old != null) Object.DestroyImmediate(old);
        root = new GameObject(ROOT).transform;

        // --- Monedas: guían el recorrido y premian los saltos ---
        var coin = GameObject.Find("Coin");
        var coins = new Group(root, "Monedas");
        // (x, y, escanear suelo)
        float[,] coinSpots =
        {
            { -38, -27.8f, 0 }, { -35, -27.8f, 0 },
            { -22, -26.5f, 0 }, { -20, -25.5f, 0 }, { -18, -26.5f, 0 },   // arco sobre el primer hongo
            { -4, -27.8f, 0 }, { -1, -27.8f, 0 },
            { 14, -18f, 1 }, { 18, -16f, 1 }, { 26, -10f, 1 }, { 30, -10f, 1 },
            { 50, -9.5f, 0 }, { 52, -8.5f, 0 }, { 66, -5.5f, 0 },          // saltos sobre el cenote
            { 86, -10f, 1 }, { 89, -10f, 1 },
        };
        for (int i = 0; i < coinSpots.GetLength(0); i++)
        {
            Vector2 p = new Vector2(coinSpots[i, 0], coinSpots[i, 1]);
            if (coinSpots[i, 2] > 0 && !Ground(p.x, p.y, 8f, out p)) { Debug.LogWarning("[Nali] Sin suelo para moneda en x=" + coinSpots[i, 0]); continue; }
            if (coinSpots[i, 2] > 0) p.y += 1.1f;
            var c = Object.Instantiate(coin, p, Quaternion.identity, coins.t);
            c.name = "Coin";
        }
        foreach (var pu in Object.FindObjectsByType<PickUp>(FindObjectsSortMode.None))
            if (pu.GetComponent<CoinFX>() == null) pu.gameObject.AddComponent<CoinFX>();

        // --- Enemigos extra ---
        var enemies = new Group(root, "Enemigos");
        Spawn(GameObject.Find("EnemiesHongos"), -28f, -25f, enemies.t);
        Spawn(GameObject.Find("EnemiesEsqueletos"), 104f, -11f, enemies.t);

        // --- Puntos de control ---
        var gem = MakeSprite("Assets/Art/Checkpoint_Gem.png", DrawGem, 12, 16);
        var stone = MakeSprite("Assets/Art/Checkpoint_Stone.png", DrawStone, 16, 8);
        var cps = new Group(root, "PuntosDeControl");
        MakeCheckpoint(28f, -11f, gem, stone, cps.t);
        MakeCheckpoint(82f, -10f, gem, stone, cps.t);

        // --- Pistas para el jugador ---
        var hints = new Group(root, "Pistas");
        Hint("A / D  MOVERTE\nESPACIO  SALTAR", new Vector2(-40f, -24.5f), hints.t);
        Hint("J  ATACAR\nO SALTA ENCIMA DEL ENEMIGO", new Vector2(-19f, -23f), hints.t);
        Hint("MANTEN ESPACIO PARA\nSALTAR MAS ALTO", new Vector2(14f, -14.5f), hints.t);
        Hint("CUIDADO CON EL AGUA", new Vector2(43f, -9f), hints.t);
        Hint("SUBE AL PUEBLO", new Vector2(55f, -3f), hints.t);

        // --- Cámara: más campo de visión y anticipación del movimiento ---
        var cam = Object.FindAnyObjectByType<CinemachineCamera>();
        if (cam != null)
        {
            var lens = cam.Lens; lens.OrthographicSize = 8f; cam.Lens = lens;
            var pc = cam.GetComponent<CinemachinePositionComposer>();
            if (pc != null)
            {
                pc.Damping = new Vector3(0.6f, 0.8f, 1f);
                var la = pc.Lookahead; la.Enabled = true; la.Time = 0.3f; la.Smoothing = 6f; la.IgnoreY = true; pc.Lookahead = la;
            }
            EditorUtility.SetDirty(cam);
        }
        var main = Camera.main;
        if (main != null && main.GetComponent<AmbientMotes>() == null) main.gameObject.AddComponent<AmbientMotes>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Nali] Nivel 1 mejorado.");
    }

    // Grupo simple para ordenar la jerarquía
    class Group
    {
        public UnityEngine.Transform t;
        public Group(UnityEngine.Transform parent, string name) { t = new GameObject(name).transform; t.SetParent(parent); }
    }

    // Busca la superficie bajo (x, yFrom). Requiere que el punto inicial esté libre.
    static bool Ground(float x, float yFrom, float maxDown, out Vector2 surface)
    {
        // El collider del tilemap es de contornos: el raycast detecta el borde superior del suelo.
        surface = new Vector2(x, yFrom);
        var hit = Physics2D.Raycast(surface, Vector2.down, maxDown, groundMask);
        if (hit.collider == null || hit.distance < 0.01f) return false;
        surface = hit.point;
        return true;
    }

    static void Spawn(GameObject template, float x, float yFrom, UnityEngine.Transform parent)
    {
        // Altura sobre el suelo copiada del enemigo original
        var tp = template.transform.position;
        float heightAboveGround = 1f;
        var body = template.GetComponent<Collider2D>();
        if (body != null) { body.enabled = false; }
        if (Ground(tp.x, tp.y, 6f, out Vector2 tg)) heightAboveGround = tp.y - tg.y;
        if (body != null) { body.enabled = true; }
        if (!Ground(x, yFrom, 10f, out Vector2 s)) { Debug.LogWarning("[Nali] No se pudo colocar enemigo en x=" + x); return; }
        var e = Object.Instantiate(template, new Vector3(s.x, s.y + heightAboveGround, 0f), Quaternion.identity, parent);
        e.name = template.name;
    }

    static void MakeCheckpoint(float x, float yFrom, Sprite gem, Sprite stone, UnityEngine.Transform parent)
    {
        if (!Ground(x, yFrom, 10f, out Vector2 s)) { Debug.LogWarning("[Nali] Sin suelo para checkpoint en x=" + x); return; }
        var go = new GameObject("Checkpoint");
        go.transform.SetParent(parent);
        go.transform.position = s;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true; box.size = new Vector2(2f, 4f); box.offset = new Vector2(0f, 2f);

        var st = new GameObject("Pedestal").AddComponent<SpriteRenderer>();
        st.transform.SetParent(go.transform, false);
        st.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        st.sprite = stone; st.sortingOrder = 4;

        var g = new GameObject("Gem").AddComponent<SpriteRenderer>();
        g.transform.SetParent(go.transform, false);
        g.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        g.sprite = gem; g.sortingOrder = 5;

        go.AddComponent<Checkpoint>();
        var label = Hint("PUNTO DE CONTROL", s + new Vector2(0f, 4.6f), go.transform);
        var so = new SerializedObject(label.GetComponent<HintText>());
        so.FindProperty("proximity").boolValue = false;
        so.ApplyModifiedProperties();
    }

    static TextMeshPro Hint(string text, Vector2 pos, UnityEngine.Transform parent)
    {
        var go = new GameObject("Hint");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var t = go.AddComponent<TextMeshPro>();
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/Thaleah SDF.asset");
        t.text = text;
        t.fontSize = 7f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.96f, 0.85f, 0.55f);
        t.rectTransform.sizeDelta = new Vector2(18f, 4f);
        t.sortingOrder = 30;
        go.AddComponent<HintText>();
        return t;
    }

    // ---------- sprites generados (pixel art) ----------
    delegate Color PixelFn(int x, int y, int w, int h);

    static Sprite MakeSprite(string path, PixelFn fn, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, fn(x, y, w, h));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 6;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Gema en rombo (blanca/gris para teñirla desde el SpriteRenderer)
    static Color DrawGem(int x, int y, int w, int h)
    {
        float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
        float d = Mathf.Abs(x - cx) / (w / 2f) + Mathf.Abs(y - cy) / (h / 2f);
        if (d > 1f) return Color.clear;
        if (d > 0.82f) return new Color(0.35f, 0.35f, 0.35f, 1f);          // borde
        if (x < cx && y > cy && d < 0.55f) return Color.white;             // brillo
        return new Color(0.75f, 0.75f, 0.75f, 1f);
    }

    static Color DrawStone(int x, int y, int w, int h)
    {
        bool edge = y == h - 1 || x == 0 || x == w - 1;
        bool crack = (x == 5 && y > 2) || (x == 11 && y < 5);
        if (edge) return new Color(0.55f, 0.52f, 0.45f, 1f);
        if (crack) return new Color(0.25f, 0.24f, 0.22f, 1f);
        return new Color(0.4f, 0.38f, 0.33f, 1f);
    }
}
