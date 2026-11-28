using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Nivel 1 combinado: arte y objetos de Game_CenoteV2 con un recorrido nuevo,
// reliquia del Quetzal, nahuales y HUD unificado. Escena: Assets/_Scenes/Nivel1_Cenote.unity
public static class NaliCenoteBuilder
{
    const string SRC = "Assets/_Scenes/Game_CenoteV2.unity";
    public const string DST = "Assets/_Scenes/Nivel1_Cenote.unity";
    const int W = 200, H = 72, X0 = -60, Y0 = 21;   // columna c -> x = c + X0 ; fila r -> celda y = Y0 - r

    static char[,] map;   // # suelo · B rompible · ~ agua · . vacío
    static void Fill(char ch, int c1, int r1, int c2, int r2) { for (int r = r1; r <= r2; r++) for (int c = c1; c <= c2; c++) map[c, r] = ch; }
    static float X(float c) => c + X0 + 0.5f;

    // Repisas del pozo final (fila, lado izquierdo?)
    static readonly (int row, bool left)[] Ledges = { (45, true), (40, false), (35, true), (30, false), (25, true), (20, false) };

    static void Design()
    {
        map = new char[W, H];
        Fill('.', 0, 0, W - 1, 13);          // cielo
        Fill('#', 0, 14, W - 1, H - 1);      // tierra

        Fill('.', 2, 36, 111, 49);           // gran salón de la cueva (suelo en la fila 50)
        // Cámara secreta tras un muro agrietado
        Fill('#', 2, 36, 7, 44);
        Fill('B', 7, 45, 7, 49);
        // Estrado de la reliquia frente al templo
        Fill('#', 24, 49, 32, 49); Fill('#', 25, 48, 31, 48); Fill('#', 26, 47, 30, 47);
        // Muro del doble salto
        Fill('#', 42, 43, 44, 49);
        // Cenote: más alto, con abertura al cielo, agua e islas
        Fill('.', 56, 30, 84, 35);
        Fill('.', 66, 14, 70, 29);
        Fill('~', 56, 50, 84, 56);
        Fill('#', 61, 47, 64, 56);
        Fill('#', 74, 45, 77, 56);
        Fill('#', 80, 47, 82, 56);
        // Ruinas: escalones hacia un segundo secreto en el techo (solo con doble salto)
        Fill('#', 92, 46, 95, 49);
        Fill('#', 96, 42, 99, 49);
        Fill('.', 86, 30, 100, 34);          // cámara secreta superior
        Fill('.', 98, 35, 99, 35);           // hueco de entrada en el techo
        // Pozo hacia la superficie
        Fill('.', 112, 14, 125, 49);
        foreach (var l in Ledges) { int c = l.left ? 112 : 121; Fill('#', c, l.row, c + 4, l.row); }
    }

    [MenuItem("Nali/9 Construir nivel 1 combinado (Cenote)")]
    public static void Build()
    {
        Design();
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.DeleteAsset(DST);
        AssetDatabase.CopyAsset(SRC, DST);
        var scene = EditorSceneManager.OpenScene(DST);

        var rule = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/RuleTile.asset");
        var waterTop = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/SPA_Rock_Grass_Water_28.asset");
        var waterDeep = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/SPA_Rock_Grass_Water_29.asset");
        var cracked = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/RuleTileWallDestructible.asset");

        // --- tilemaps: se repinta el terreno con los tiles de la escena ---
        var grid = GameObject.Find("Grid").transform;
        Tilemap TM(string n) => grid.Find(n).GetComponent<Tilemap>();
        var ground = TM("Tilemap_Cenote_V2"); var fore = TM("RuleTIleForeground"); var water = TM("Tilemap_water_cenote_v2");
        ground.ClearAllTiles(); fore.ClearAllTiles(); water.ClearAllTiles();
        var breakGO = Object.Instantiate(fore.gameObject, grid); breakGO.name = "Rompibles";
        breakGO.SetActive(true);   // el tilemap original estaba desactivado
        var breakable = breakGO.GetComponent<Tilemap>(); breakable.ClearAllTiles();
        breakGO.AddComponent<BreakableTilemap>();
        for (int c = 0; c < W; c++)
            for (int r = 0; r < H; r++)
            {
                var cell = new Vector3Int(c + X0, Y0 - r, 0);
                switch (map[c, r])
                {
                    case '#': ground.SetTile(cell, rule); break;
                    case 'B': breakable.SetTile(cell, cracked != null ? cracked : rule); break;
                    case '~': water.SetTile(cell, map[c, r - 1] == '~' ? waterDeep : waterTop); break;
                }
            }
        foreach (var tc in grid.GetComponentsInChildren<TilemapCollider2D>()) tc.ProcessTilemapChanges();
        foreach (var cc in grid.GetComponentsInChildren<CompositeCollider2D>()) cc.GenerateGeometry();
        Physics2D.SyncTransforms();

        // --- jugador, reliquia y templo ---
        var player = GameObject.FindGameObjectWithTag("Player");
        player.transform.position = Floor(X(12), -20f);   // a la derecha de la cámara secreta
        if (player.GetComponent<NahualAbilities>() == null) player.AddComponent<NahualAbilities>();
        foreach (var t in All("Plan 2_0")) t.position = new Vector3(-41f, Floor(-41f, -20f).y + 5f, t.position.z);
        var relic = new GameObject("Reliquia");
        relic.transform.position = Floor(X(28), -20f);
        relic.AddComponent<Relic>();

        // --- enemigos (los mismos de antes, recolocados) ---
        var enemies = Object.FindObjectsByType<EnemyMovement>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        var hongos = enemies.Where(e => e.name.Contains("Hongo")).ToList();
        var skels = enemies.Where(e => e.name.Contains("Esquelet")).ToList();
        // (x, alturaDeBusqueda): primer combate, cenote, ruinas y pueblo
        var hongoSpots = new[] { (-7f, -20f), (X(75.5f), -18f), (27f, -20f), (30.5f, -20f), (78f, 12f), (95f, 12f), (116f, 12f) };
        var skelSpots = new[] { (40f, -20f), (49f, -20f), (106f, 12f) };
        Grow(hongos, hongoSpots.Length); Grow(skels, skelSpots.Length);
        for (int i = 0; i < hongoSpots.Length; i++) PlaceEnemy(hongos, i, hongoSpots[i].Item1, hongoSpots[i].Item2);
        for (int i = 0; i < skelSpots.Length; i++) PlaceEnemy(skels, i, skelSpots[i].Item1, skelSpots[i].Item2);

        // --- monedas (las mismas, recolocadas) ---
        var spots = new List<Vector2>
        {
            new Vector2(-56, -26.5f), new Vector2(-55, -25f), new Vector2(-54, -26.5f), new Vector2(-55, -23.5f),   // secreto 1
            new Vector2(-34.5f, -25.5f), new Vector2(-33, -24.5f), new Vector2(-31.5f, -22f),                       // subiendo al estrado
            new Vector2(-19f, -21f), new Vector2(-17f, -18.5f), new Vector2(-15f, -21f),                            // arco del doble salto
            new Vector2(-7f, -26.5f),
            new Vector2(-1f, -24f), new Vector2(2.5f, -23.5f), new Vector2(4f, -23.5f),                             // cenote
            new Vector2(8f, -21.5f), new Vector2(11f, -21.5f), new Vector2(15.5f, -21.5f), new Vector2(17f, -21.5f), new Vector2(21.5f, -23.5f),
            new Vector2(30, -26.5f), new Vector2(34.5f, -22.5f), new Vector2(37.5f, -18.5f),                        // escalones de las ruinas
            new Vector2(28f, -11.5f), new Vector2(30f, -11.5f), new Vector2(32f, -11.5f), new Vector2(34f, -11.5f), new Vector2(36f, -11.5f), // secreto 2
            new Vector2(45f, -26.5f),
            new Vector2(70f, 9.5f), new Vector2(74f, 10.5f), new Vector2(86f, 9.5f), new Vector2(101f, 9.5f), new Vector2(111f, 10.5f), new Vector2(125f, 9.5f), // pueblo
        };
        for (int i = 0; i < Ledges.Length; i++) { var l = Ledges[i]; spots.Add(new Vector2(X(l.left ? 114f : 123f), Y0 - l.row + 2.5f)); }
        var coins = Object.FindObjectsByType<PickUp>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).ToList();
        while (coins.Count < spots.Count)
        {
            var c = Object.Instantiate(coins[0].gameObject, coins[0].transform.parent);
            c.name = "Coin";
            coins.Add(c.GetComponent<PickUp>());
        }
        for (int i = 0; i < coins.Count; i++)
        {
            coins[i].transform.position = FreeSpot(spots[i % spots.Count], ground, breakable);
            if (coins[i].GetComponent<CoinFX>() == null) coins[i].gameObject.AddComponent<CoinFX>();
        }

        // Rocas decorativas del tileset original sobre el suelo (sin colisión)
        var rockTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Props-Rocks_26.asset");
        var deco = TM("Tilemap_wall_cenote_v2");
        if (rockTile != null)
            foreach (float rx in new[] { -50f, -44f, -22f, -12f, 26f, 44f, 72f, 90f, 120f })
            {
                var f = Floor(rx, rx > 60f ? 12f : -20f);
                deco.SetTile(deco.WorldToCell(f + Vector2.up * 0.5f), rockTile);
            }

        // --- checkpoints, pistas, salida, agua mortal ---
        var cps = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        if (cps.Length > 0) cps[0].transform.position = Floor(-11f, -20f);
        if (cps.Length > 1) cps[1].transform.position = Floor(46f, -20f);
        // Pistas nuevas para este recorrido (las antiguas no coincidían con el nivel)
        var hints = GameObject.Find("_NivelMejoras/Pistas").transform;
        for (int i = hints.childCount - 1; i >= 0; i--) Object.DestroyImmediate(hints.GetChild(i).gameObject);
        var hintList = new (string text, Vector2 pos)[]
        {
            ("A / D  MOVERTE\nESPACIO  SALTAR", new Vector2(-43f, -22.5f)),
            ("MANTEN J  Y SUELTA\nPARA ROMPER EL MURO", new Vector2(-49.5f, -20.5f)),
            ("SUBE A LA RELIQUIA", new Vector2(-32f, -19.5f)),
            ("ESPACIO EN EL AIRE\nDOBLE SALTO", new Vector2(-21f, -17.5f)),
            ("CUIDADO CON EL AGUA", new Vector2(-1f, -18.5f)),
            ("SUBE AL PUEBLO", new Vector2(58.5f, -23f)),
            ("EL PUEBLO", new Vector2(72f, 14f)),
        };
        foreach (var h in hintList) NaliLevelBuilder.Hint(h.text, FreeSpot(h.pos, ground, breakable), hints);

        var exits = Object.FindObjectsByType<ZonaSalida>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        for (int i = 0; i < exits.Length; i++) exits[i].transform.position = new Vector2(i == 0 ? 136f : 124f, 11f);

        var dead = GameObject.Find("DeadZone");
        if (dead != null)
        {
            dead.transform.position = new Vector2(10f, -34f);
            dead.transform.localScale = Vector3.one;
            var poly = dead.GetComponent<PolygonCollider2D>();
            poly.offset = Vector2.zero;
            poly.SetPath(0, new[] { new Vector2(-15, -2), new Vector2(15, -2), new Vector2(15, 2), new Vector2(-15, 2) });
            for (int i = poly.pathCount - 1; i > 0; i--) poly.pathCount = 1;
        }

        // --- plataforma móvil (antes desactivada) cruzando el cenote ---
        var movers = All("PlataformController").ToList();
        if (movers.Count > 0)
        {
            var m = movers[0];
            m.gameObject.SetActive(true);
            m.position = new Vector2(9.5f, -24f);
            foreach (var t in All("Start")) t.position = new Vector2(7.5f, -24f);
            foreach (var t in All("End")) t.position = new Vector2(11.5f, -24f);
        }

        // --- decoración de la cueva adaptada al nuevo recorrido ---
        // Las rocas que rodeaban el agua original no encajan en el nuevo cenote: se desactivan (no se borran)
        foreach (var t in All("background4b_1")) t.gameObject.SetActive(false);
        var mask = GameObject.Find("CaveMask");
        if (mask != null) { mask.transform.position = new Vector2(3f, -21f); mask.transform.localScale = new Vector3(128f, 60f, 1f); }
        foreach (var n in new[] { "BG_Far", "BG_Mid", "BG_Near" })
        {
            var bg = GameObject.Find(n);
            if (bg == null) continue;
            bg.transform.position = new Vector3(-15f, -21.5f, bg.transform.position.z);
            var copy = Object.Instantiate(bg, bg.transform.parent);
            copy.name = n + "_2";
            copy.transform.position = new Vector3(73f, -21.5f, bg.transform.position.z);
        }

        // --- música, cámara, HUD ---
        foreach (var z in Object.FindObjectsByType<MusicZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Rect r = z.name.Contains("Inicio") ? new Rect(-61f, -51f, 47f, 57.5f) : z.name.Contains("Cenote") ? new Rect(-14f, -51f, 155f, 57.5f) : new Rect(-61f, 6.5f, 202f, 40f);
            z.transform.position = r.center;
            z.GetComponent<BoxCollider2D>().size = r.size;
            z.GetComponent<BoxCollider2D>().offset = Vector2.zero;
        }
        var confiner = GameObject.Find("Confiner_CenoteV2");
        if (confiner != null)
        {
            var pc = confiner.GetComponent<PolygonCollider2D>();
            confiner.transform.position = Vector3.zero; confiner.transform.localScale = Vector3.one;
            pc.offset = Vector2.zero;
            pc.SetPath(0, new[] { new Vector2(-60, -48), new Vector2(140, -48), new Vector2(140, 34), new Vector2(-60, 34) });
            var cf = Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineConfiner2D>();
            if (cf != null) cf.InvalidateBoundingShapeCache();
        }
        var ui = GameObject.Find("UI");
        if (ui != null && ui.GetComponent<GameHUD>() == null) ui.AddComponent<GameHUD>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == DST)) scenes.Add(new EditorBuildSettingsScene(DST, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Nali] Nivel 1 combinado construido: " + DST);
    }

    // Todos los objetos de la escena con ese nombre (activos o no)
    static IEnumerable<Transform> All(string name) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).Where(t => t.name == name);

    // Punto del suelo bajo (x, yFrom)
    static Vector2 Floor(float x, float yFrom)
    {
        var hit = Physics2D.Raycast(new Vector2(x, yFrom), Vector2.down, 40f, LayerMask.GetMask("Ground"));
        return hit.collider != null ? hit.point : new Vector2(x, yFrom);
    }

    // Sube el punto hasta que no esté dentro de un bloque (ni el de arriba ni los laterales)
    static Vector2 FreeSpot(Vector2 p, Tilemap ground, Tilemap breakable)
    {
        bool Blocked(Vector2 q)
        {
            var c = ground.WorldToCell(q);
            return ground.HasTile(c) || breakable.HasTile(c);
        }
        for (int i = 0; i < 20 && (Blocked(p) || Blocked(p + Vector2.left * 0.4f) || Blocked(p + Vector2.right * 0.4f)); i++) p.y += 1f;
        return p;
    }

    // Duplica el primer enemigo de la lista hasta tener n (mismo sprite y comportamiento)
    static void Grow(List<EnemyMovement> list, int n)
    {
        if (list.Count == 0) return;
        while (list.Count < n)
        {
            var e = Object.Instantiate(list[0].gameObject, list[0].transform.parent);
            e.name = list[0].name;
            list.Add(e.GetComponent<EnemyMovement>());
        }
    }

    static void PlaceEnemy(List<EnemyMovement> list, int i, float x, float yFrom)
    {
        if (i >= list.Count) return;
        var e = list[i];
        var cap = e.GetComponent<CapsuleCollider2D>();
        float off = cap != null ? -(cap.offset.y - cap.size.y * 0.5f) * Mathf.Abs(e.transform.lossyScale.y) + 0.02f : 1f;
        e.transform.position = Floor(x, yFrom) + Vector2.up * off;
    }
}
