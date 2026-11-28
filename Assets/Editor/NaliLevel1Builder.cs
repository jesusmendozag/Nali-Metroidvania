using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// Nivel 1 rediseñado: "La Cueva de la Reliquia". Se construye en Assets/_Scenes/Nivel1_Cueva.unity
// a partir de Game_CenoteV2 (jugador, UI, cámara) con el tileset oscuro.
public static class NaliLevel1Builder
{
    const string SRC = "Assets/_Scenes/Game_CenoteV2.unity";
    public const string DST = "Assets/_Scenes/Nivel1_Cueva.unity";
    const int W = 120, H = 44;

    // Leyenda: # roca · T templo · B muro rompible · = plataforma · . fondo cueva · , fondo templo · ~ abismo · ' ' cielo
    static char[,] map;
    static char[,] deco;   // G = greca

    static void Fill(char c, int x1, int y1, int x2, int y2) { for (int y = y1; y <= y2; y++) for (int x = x1; x <= x2; x++) map[x, y] = c; }
    static Vector2 Cell(float col, float row) => new Vector2(col + 0.5f, H - 1 - row);   // base de la celda (pies)

    static void Design()
    {
        map = new char[W, H];
        deco = new char[W, H];
        Fill(' ', 0, 0, W - 1, 9);                 // cielo nocturno
        Fill('#', 0, 10, W - 1, H - 1);            // roca

        // Gran salón de la cueva
        Fill('.', 1, 27, 85, 39);
        // Cámara secreta a la izquierda tras un muro agrietado (ataque fuerte del Jaguar)
        Fill('#', 1, 27, 5, 34);
        Fill('B', 5, 35, 5, 39);
        // Estalactitas
        foreach (int sx in new[] { 10, 28, 42, 58, 71 }) { Fill('#', sx, 27, sx + 1, 28); map[sx, 29] = '#'; }

        // Pirámide de la reliquia
        Fill('T', 12, 38, 26, 39);
        Fill('T', 14, 36, 24, 37);
        Fill('T', 16, 34, 22, 35);
        Fill('T', 18, 33, 20, 33);
        for (int x = 18; x <= 20; x++) for (int y = 36; y <= 37; y++) deco[x, y] = 'G';
        for (int x = 13; x <= 25; x += 4) deco[x, 39] = 'G';

        // Muro que exige el doble salto (7 de alto)
        Fill('#', 33, 33, 35, 39);

        // Abismo con plataformas
        Fill('~', 45, 40, 62, H - 1);
        Fill('=', 47, 35, 50, 35);
        Fill('=', 53, 32, 56, 32);
        Fill('=', 59, 35, 61, 35);

        // Ruinas antes del pozo
        Fill('T', 78, 37, 80, 39);
        Fill(',', 74, 30, 84, 36);
        Fill('T', 74, 29, 84, 29);

        // Pozo vertical hacia la superficie
        Fill('.', 86, 27, 86, 39);
        Fill('.', 87, 10, 100, 39);
        int[] rows = { 35, 31, 27, 23, 19, 15 };
        for (int i = 0; i < rows.Length; i++) { int x = i % 2 == 0 ? 88 : 95; Fill('=', x, rows[i], x + 3, rows[i]); }

        // Superficie: plaza del pueblo en ruinas
        Fill('T', 101, 10, W - 1, 12);
        for (int x = 103; x < W - 1; x += 5) deco[x, 11] = 'G';
    }

    [MenuItem("Nali/8 Construir nivel 1 (cueva)")]
    public static void Build()
    {
        NaliTilesetAssets.LoadOrGenerate();
        Design();

        // --- escena base ---
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.DeleteAsset(DST);
        AssetDatabase.CopyAsset(SRC, DST);
        var scene = EditorSceneManager.OpenScene(DST);

        var coinT = Take("Coin"); var hongoT = Take("EnemiesHongos"); var skelT = Take("EnemiesEsqueletos");
        float hongoOff = FeetOffset(hongoT), skelOff = FeetOffset(skelT);
        var exit = GameObject.Find("ZonaFinal");
        foreach (var n in new[] { "Grid", "CaveBackground", "BackgroundParallax", "DestructuveObjects", "PlataformController", "Start", "End",
                                  "Confiner", "Confiner_CenoteV2", "_NivelMejoras", "MusicBackground", "DeadZone", "ZonaFinal (1)", "Power" })
            Kill(n);
        foreach (var go in scene.GetRootGameObjects())
            if (go.name.StartsWith("Coin") || go.name.StartsWith("Enemies")) Object.DestroyImmediate(go);

        var root = new GameObject("_Nivel1").transform;

        // --- tilemaps ---
        var grid = new GameObject("Grid", typeof(Grid)).transform;
        grid.SetParent(root);
        int ground = LayerMask.NameToLayer("Ground");
        var bg = MakeMap("Fondo", grid, -20, false, 0);
        var solid = MakeMap("Suelo", grid, -5, true, ground);
        var plats = MakeMap("Plataformas", grid, -5, true, ground, oneWay: true);
        var breakable = MakeMap("Rompibles", grid, -5, true, ground);
        breakable.color = new Color(0.85f, 0.8f, 0.72f);
        breakable.gameObject.AddComponent<BreakableTilemap>();
        var decoMap = MakeMap("Deco", grid, -4, false, 0);

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                var cell = new Vector3Int(x, H - 1 - y, 0);
                char c = map[x, y];
                if (c != ' ' && c != '#' && c != 'T') bg.SetTile(cell, c == ',' ? NaliTilesetAssets.TempleBg : NaliTilesetAssets.RockBg);
                if (c == 'T' || c == 'B') bg.SetTile(cell, NaliTilesetAssets.TempleBg);
                if (c == '#') solid.SetTile(cell, NaliTilesetAssets.Rock);
                else if (c == 'T') solid.SetTile(cell, NaliTilesetAssets.Temple);
                else if (c == '=') plats.SetTile(cell, NaliTilesetAssets.Platform);
                else if (c == 'B') breakable.SetTile(cell, NaliTilesetAssets.Temple);
                if (deco[x, y] == 'G') decoMap.SetTile(cell, NaliTilesetAssets.Greca);
            }
        foreach (var tcol in grid.GetComponentsInChildren<TilemapCollider2D>()) tcol.ProcessTilemapChanges();
        foreach (var comp in grid.GetComponentsInChildren<CompositeCollider2D>()) comp.GenerateGeometry();
        Physics2D.SyncTransforms();

        // --- jugador, salida, abismo ---
        var player = GameObject.FindGameObjectWithTag("Player");
        player.transform.position = Cell(8, 39);
        if (player.GetComponent<NahualAbilities>() == null) player.AddComponent<NahualAbilities>();
        exit.transform.position = Cell(116, 9) + new Vector2(0f, 2f);
        exit.GetComponent<BoxCollider2D>().size = new Vector2(3f, 4f);
        var dead = new GameObject("Abismo", typeof(BoxCollider2D));
        dead.transform.SetParent(root);
        dead.transform.position = new Vector2(54f, 1f);
        var db = dead.GetComponent<BoxCollider2D>(); db.isTrigger = true; db.size = new Vector2(20f, 2f);
        dead.AddComponent<ZonaMuerte>();

        // --- reliquia ---
        var relic = new GameObject("Reliquia");
        relic.transform.SetParent(root);
        relic.transform.position = Cell(19, 32);
        var relicType = System.Type.GetType("Relic, Assembly-CSharp");
        if (relicType != null) relic.AddComponent(relicType);

        // --- enemigos y monedas ---
        var objs = new GameObject("Objetos").transform; objs.SetParent(root);
        void Enemy(GameObject t, float off, int col, int row) { var e = Object.Instantiate(t, Cell(col, row) + Vector2.up * off, Quaternion.identity, objs); e.name = t.name; }
        Enemy(hongoT, hongoOff, 41, 39); Enemy(hongoT, hongoOff, 67, 39); Enemy(skelT, skelOff, 72, 39); Enemy(hongoT, hongoOff, 108, 9);
        var coinSpots = new List<Vector2Int>
        {
            new Vector2Int(2, 38), new Vector2Int(3, 37), new Vector2Int(4, 38),          // cámara secreta
            new Vector2Int(19, 30), new Vector2Int(30, 31),
            new Vector2Int(48, 33), new Vector2Int(54, 30), new Vector2Int(60, 33),      // sobre el abismo
            new Vector2Int(66, 38), new Vector2Int(70, 38), new Vector2Int(79, 35),
            new Vector2Int(90, 33), new Vector2Int(97, 29), new Vector2Int(90, 25), new Vector2Int(97, 21), new Vector2Int(90, 17), new Vector2Int(97, 13),
            new Vector2Int(106, 8), new Vector2Int(110, 8), new Vector2Int(113, 8),
        };
        foreach (var p in coinSpots) { var c = Object.Instantiate(coinT, Cell(p.x, p.y) + new Vector2(0f, 0.4f), Quaternion.identity, objs); c.name = "Coin"; c.AddComponent<CoinFX>(); }
        Object.DestroyImmediate(coinT); Object.DestroyImmediate(hongoT); Object.DestroyImmediate(skelT);

        // --- checkpoints ---
        var art = CheckpointArt.Build();
        var cps = new GameObject("PuntosDeControl").transform; cps.SetParent(root);
        NaliLevelBuilder.MakeCheckpoint(Cell(38, 39).x, Cell(38, 39).y + 1f, art, cps);
        NaliLevelBuilder.MakeCheckpoint(Cell(83, 39).x, Cell(83, 39).y + 1f, art, cps);
        foreach (var sr in cps.GetComponentsInChildren<SpriteRenderer>())
            if (sr.name == "Estela") sr.color = new Color(0.55f, 0.62f, 0.78f);   // piedra pizarra como el tileset

        // --- pistas ---
        var hints = new GameObject("Pistas").transform; hints.SetParent(root);
        NaliLevelBuilder.Hint("A / D  MOVERTE\nESPACIO  SALTAR", Cell(9, 34), hints);
        NaliLevelBuilder.Hint("SUBE A LA PIRAMIDE", Cell(13, 31), hints);
        NaliLevelBuilder.Hint("MANTEN J\nATAQUE FUERTE", Cell(3, 32), hints);
        NaliLevelBuilder.Hint("ESPACIO EN EL AIRE\nDOBLE SALTO", Cell(30, 30), hints);
        NaliLevelBuilder.Hint("CUIDADO CON EL ABISMO", Cell(45, 31), hints);
        NaliLevelBuilder.Hint("SUBE HACIA LA LUZ", Cell(93, 37), hints);
        NaliLevelBuilder.Hint("EL PUEBLO", Cell(112, 4), hints);

        // --- pueblo (siluetas de casas bajo la luna) ---
        var village = new GameObject("Pueblo").transform; village.SetParent(root);
        string props = "Assets/Sprites/SunnyLand House Props Expansion Pack/Props PNG/";
        string[] houses = { "straw-house.png", "plant-house.png", "straw-house.png" };
        for (int i = 0; i < houses.Length; i++)
        {
            var spr = AssetDatabase.LoadAssetAtPath<Sprite>(props + houses[i]);
            if (spr == null) continue;
            var h = new GameObject("Casa").AddComponent<SpriteRenderer>();
            h.transform.SetParent(village);
            h.sprite = spr;
            h.color = new Color(0.32f, 0.36f, 0.48f);
            h.sortingOrder = -8;
            float bottom = spr.bounds.min.y;
            h.transform.position = new Vector3(104f + i * 5.5f, H - 1 - 9 - bottom, 0f);
        }

        // --- luz y atmósfera ---
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) { l.intensity = 0.55f; l.color = new Color(0.62f, 0.72f, 0.95f); }
        var pl = new GameObject("LuzJugador").AddComponent<Light2D>();
        pl.transform.SetParent(player.transform, false);
        pl.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        pl.lightType = Light2D.LightType.Point;
        pl.pointLightOuterRadius = 8f; pl.pointLightInnerRadius = 1f;
        pl.intensity = 0.7f; pl.color = new Color(0.75f, 0.95f, 0.9f);
        PointLight("LuzReliquia", Cell(19, 31), 6f, 1.2f, new Color(0.45f, 1f, 0.85f), root);
        PointLight("LuzSalida", Cell(94, 12), 12f, 1f, new Color(0.6f, 0.75f, 1f), root);
        Camera.main.backgroundColor = new Color(0.02f, 0.03f, 0.07f);

        // --- cámara confinada al nivel ---
        var conf = new GameObject("Confiner", typeof(PolygonCollider2D));
        conf.transform.SetParent(root);
        conf.layer = LayerMask.NameToLayer("Ignore Raycast");
        var pc = conf.GetComponent<PolygonCollider2D>();
        pc.isTrigger = true;
        pc.points = new[] { new Vector2(0, 0), new Vector2(W, 0), new Vector2(W, H + 4), new Vector2(0, H + 4) };
        var cam = Object.FindAnyObjectByType<CinemachineCamera>();
        var cf = cam.GetComponent<CinemachineConfiner2D>();
        if (cf != null) { cf.BoundingShape2D = pc; cf.InvalidateBoundingShapeCache(); }
        cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y + 3f, cam.transform.position.z);

        // --- música ---
        var audio = new GameObject("Musica").transform; audio.SetParent(root);
        audio.gameObject.AddComponent<MusicManager>();
        var cave = NaliAudio.Clip(NaliAudio.CaveAmbient);
        NaliLevelBuilder.MusicZoneAt("Zona_Reliquia", new Rect(0f, 0f, 36.5f, 33.5f), NaliAudio.Clip(NaliAudio.GreatPyramids), cave, audio);
        NaliLevelBuilder.MusicZoneAt("Zona_Cueva", new Rect(36.5f, 0f, W - 36.5f, 33.5f), NaliAudio.Clip(NaliAudio.FaceToFace), cave, audio);
        NaliLevelBuilder.MusicZoneAt("Zona_Pueblo", new Rect(0f, 33.5f, W, 20f), NaliAudio.Clip(NaliAudio.LonelyJungle), null, audio);
        var victory = NaliAudio.Clip(NaliAudio.Victory);
        var gso = new SerializedObject(exit.GetComponent<ZonaSalida>());
        gso.FindProperty("victoryJingle").objectReferenceValue = victory;
        gso.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        RegisterInBuild();
        Debug.Log("[Nali] Nivel 1 (cueva) construido: " + DST);
    }

    static GameObject Take(string name)
    {
        var src = GameObject.Find(name);
        var copy = Object.Instantiate(src);
        copy.name = "TPL_" + name;   // no coincide con los objetos que se borran
        copy.SetActive(true);
        return copy;
    }

    // Distancia del pivote a la base del collider del cuerpo (para apoyar al enemigo en el suelo)
    static float FeetOffset(GameObject e)
    {
        var cap = e.GetComponent<CapsuleCollider2D>();
        if (cap == null) return 1f;
        return -(cap.offset.y - cap.size.y * 0.5f) * Mathf.Abs(e.transform.lossyScale.y) + 0.02f;
    }

    static void Kill(string name) { var g = GameObject.Find(name); if (g != null) Object.DestroyImmediate(g); else foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == name && t.parent == null && t.gameObject.scene.IsValid()) { Object.DestroyImmediate(t.gameObject); break; } }

    static Tilemap MakeMap(string name, Transform grid, int order, bool collider, int layer, bool oneWay = false)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid);
        go.layer = layer;
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        if (collider)
        {
            var tc = go.AddComponent<TilemapCollider2D>();
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
            var comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            if (oneWay)
            {
                comp.usedByEffector = true;
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true; eff.surfaceArc = 160f;
            }
        }
        return go.GetComponent<Tilemap>();
    }

    static void PointLight(string name, Vector2 pos, float radius, float intensity, Color color, Transform parent)
    {
        var l = new GameObject(name).AddComponent<Light2D>();
        l.transform.SetParent(parent);
        l.transform.position = pos;
        l.lightType = Light2D.LightType.Point;
        l.pointLightOuterRadius = radius; l.pointLightInnerRadius = 0.5f;
        l.intensity = intensity; l.color = color;
    }

    static void RegisterInBuild()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == DST)) scenes.Add(new EditorBuildSettingsScene(DST, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
