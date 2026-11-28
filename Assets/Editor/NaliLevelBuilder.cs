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
        var art = CheckpointArt.Build();
        var cps = new Group(root, "PuntosDeControl");
        MakeCheckpoint(28f, -11f, art, cps.t);
        MakeCheckpoint(82f, -10f, art, cps.t);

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

        // --- Música por zonas + ambiente de cueva ---
        var oldMusic = GameObject.Find("MusicBackground");
        if (oldMusic != null) oldMusic.SetActive(false);
        var audio = new Group(root, "Musica");
        audio.t.gameObject.AddComponent<MusicManager>();   // sin pista inicial: la deciden las zonas
        var cave = NaliAudio.Clip(NaliAudio.CaveAmbient);
        MusicZoneAt("Zona_CuevaInicio", new Rect(-62f, -34f, 89f, 36f), NaliAudio.Clip(NaliAudio.GreatPyramids), cave, audio.t);   // hasta el 1er checkpoint (x=28)
        MusicZoneAt("Zona_Cenote", new Rect(27f, -34f, 125f, 39f), NaliAudio.Clip(NaliAudio.FaceToFace), cave, audio.t);
        MusicZoneAt("Zona_Selva", new Rect(-62f, 6f, 214f, 40f), NaliAudio.Clip(NaliAudio.LonelyJungle), null, audio.t);      // fuera de la cueva
        var victory = NaliAudio.Clip(NaliAudio.Victory);
        foreach (var goal in Object.FindObjectsByType<ZonaSalida>(FindObjectsSortMode.None))
        {
            var gso = new SerializedObject(goal);
            gso.FindProperty("victoryJingle").objectReferenceValue = victory;
            gso.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Nali] Nivel 1 mejorado.");
    }

    public static void MusicZoneAt(string name, Rect area, AudioClip music, AudioClip ambient, UnityEngine.Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = area.center;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = area.size;
        var zone = go.AddComponent<MusicZone>();
        var so = new SerializedObject(zone);
        so.FindProperty("music").objectReferenceValue = music;
        so.FindProperty("ambient").objectReferenceValue = ambient;
        so.ApplyModifiedProperties();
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
        if (groundMask == 0) groundMask = LayerMask.GetMask("Ground");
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

    static SpriteRenderer Child(string name, UnityEngine.Transform parent, Sprite sprite, Vector2 local, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.transform.localPosition = local;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    public static void MakeCheckpoint(float x, float yFrom, CheckpointArt.Result art, UnityEngine.Transform parent)
    {
        if (!Ground(x, yFrom, 10f, out Vector2 s)) { Debug.LogWarning("[Nali] Sin suelo para checkpoint en x=" + x); return; }
        var go = new GameObject("Checkpoint");
        go.transform.SetParent(parent);
        go.transform.position = s;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true; box.size = new Vector2(2f, 4f); box.offset = new Vector2(0f, 2f);

        Child("Estela", go.transform, art.stela, Vector2.zero, 4);
        var glyph = Child("Glifo", go.transform, art.glyph, Vector2.zero, 5);
        var flame = Child("Fuego", go.transform, art.flames[0], new Vector2(0f, art.stelaHeight - 0.2f), 6);

        var cp = go.AddComponent<Checkpoint>();
        var cso = new SerializedObject(cp);
        cso.FindProperty("glyph").objectReferenceValue = glyph;
        cso.FindProperty("flame").objectReferenceValue = flame;
        var fp = cso.FindProperty("flameFrames");
        fp.arraySize = art.flames.Length;
        for (int i = 0; i < art.flames.Length; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = art.flames[i];
        cso.FindProperty("activateSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/transitionUI.mp3");
        cso.ApplyModifiedProperties();

        var label = Hint("PUNTO DE CONTROL", s + new Vector2(0f, art.stelaHeight + 2f), go.transform);
        var so = new SerializedObject(label.GetComponent<HintText>());
        so.FindProperty("proximity").boolValue = false;
        so.ApplyModifiedProperties();
    }

    public static TextMeshPro Hint(string text, Vector2 pos, UnityEngine.Transform parent)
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

}

// Pixel art de la estela maya del checkpoint, definido como cuadrícula de caracteres (fila superior primero).
public static class CheckpointArt
{
    public class Result { public Sprite stela, glyph; public Sprite[] flames; public float stelaHeight; }

    const int PPU = 10;

    // O contorno · L piedra clara · M piedra · D sombra/tallado · G glifo tallado · m musgo · B brasero · b borde del brasero
    static readonly string[] Stela =
    {
        "..OOOOOOOOOOOOOOOO..",
        "..ObbbbbbbbbbbbbbO..",
        "...OBBBBBBBBBBBBO...",
        "....OBBBBBBBBBBO....",
        ".....OOOOOOOOOO.....",
        "......OOOOOOOO......",
        "......OLLLLLLO......",
        "....OOOMMMMMMOOO....",
        "....OLLLLLLLLLLO....",
        "...OOMMMMMMMMMMOO...",
        "...OLLLLLLLLLLLLO...",
        "...OLMMMMMMMMMMDO...",
        "...OLMGGGGGGGGMDO...",
        "...OLMGMMMMMMGMDO...",
        "...OLMGMGGGGMGMDO...",
        "...OLMGMGMMGMGMDO...",
        "...OLMGMGMGGMGMDO...",
        "...OLMGMGMMMMGMDO...",
        "...OLMGMGGGGGGMDO...",
        "...OLMGMMMMMMGMDO...",
        "...OLMGGGGGGMGMDO...",
        "...OLMGMMMMGMGMDO...",
        "...OLMGMGGMGMGMDO...",
        "...OLMGGGGGGGGMDO...",
        "...OLMMMMMMMMMMDO...",
        "...OLmMMMMMMMMmDO...",
        "...OLmmMMMMMMmmDO...",
        "...OLMMMMMMMMMMDO...",
        "...ODDDDDDDDDDDDO...",
        "..OOOOOOOOOOOOOOOO..",
        ".OLLLLLLLLLLLLLLLLO.",
        ".OMMMmMMMMMMMMMMMDO.",
        ".ODDDDDDDDDDDDDDDDO.",
        ".OOOOOOOOOOOOOOOOOO.",
    };

    static readonly string[] Flame =
    {
        "....r.....",
        "....rr....",
        "...rRr....",
        "...rRRr...",
        "..rRRRr...",
        "..rRYRRr..",
        ".rRRYYRr..",
        ".rRYYYRRr.",
        ".rRYWWYRr.",
        "rRRYWWYRRr",
        "rRYYWWYYRr",
        ".rRYYYYRr.",
        "..rRRRRr..",
        "...rrrr...",
    };

    static Color C(char ch, bool glyphOnly)
    {
        if (glyphOnly) return ch == 'G' ? Color.white : Color.clear;
        switch (ch)
        {
            case 'O': return new Color(0.22f, 0.16f, 0.11f);
            case 'L': return new Color(0.94f, 0.87f, 0.69f);
            case 'M': return new Color(0.81f, 0.71f, 0.51f);
            case 'D': case 'G': return new Color(0.56f, 0.46f, 0.31f);
            case 'm': return new Color(0.42f, 0.62f, 0.30f);
            case 'B': return new Color(0.29f, 0.21f, 0.15f);
            case 'b': return new Color(0.58f, 0.44f, 0.29f);
            case 'W': return new Color(1f, 1f, 0.88f);
            case 'Y': return new Color(1f, 0.9f, 0.45f);
            case 'R': return new Color(1f, 0.56f, 0.15f);
            case 'r': return new Color(0.84f, 0.24f, 0.1f);
            default: return Color.clear;
        }
    }

    public static Result Build()
    {
        foreach (var old in new[] { "Assets/Art/Checkpoint_Gem.png", "Assets/Art/Checkpoint_Stone.png" }) AssetDatabase.DeleteAsset(old);
        var r = new Result
        {
            stela = Save("Assets/Art/Checkpoint_Estela.png", Stela, false, false),
            glyph = Save("Assets/Art/Checkpoint_Glifo.png", Stela, true, false),
            stelaHeight = Stela.Length / (float)PPU,
            flames = new Sprite[4],
        };
        for (int i = 0; i < 4; i++)
        {
            r.flames[i] = Save("Assets/Art/Checkpoint_Fuego" + i + ".png", FlameFrame(i), false, false);
        }
        return r;
    }

    // 4 cuadros: original, espejo, punta desplazada y su espejo
    static string[] FlameFrame(int i)
    {
        var rows = (string[])Flame.Clone();
        if (i >= 2)
        {
            for (int y = 0; y < 3; y++) rows[y] = "." + rows[y].Substring(0, rows[y].Length - 1);
        }
        if (i % 2 == 1)
        {
            for (int y = 0; y < rows.Length; y++) { var a = rows[y].ToCharArray(); System.Array.Reverse(a); rows[y] = new string(a); }
        }
        return rows;
    }

    static Sprite Save(string path, string[] rows, bool glyphOnly, bool unused)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, C(rows[y][x], glyphOnly));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = PPU;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
