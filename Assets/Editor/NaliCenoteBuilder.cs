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
        // Repisa en el pasillo de las ruinas
        Fill('#', 94, 45, 99, 49);
        // Pozo hacia la superficie
        Fill('.', 112, 14, 125, 49);
        foreach (var l in Ledges) { int c = l.left ? 112 : 122; Fill('#', c, l.row, c + 3, l.row); }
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
        PlaceEnemy(hongos, 0, -8f, -20f); PlaceEnemy(hongos, 1, X(75.5f), -18f); PlaceEnemy(hongos, 2, 30f, -20f); PlaceEnemy(hongos, 3, 90f, 12f);
        PlaceEnemy(skels, 0, 42f, -20f); PlaceEnemy(skels, 1, 105f, 12f);

        // --- monedas (las mismas, recolocadas) ---
        var spots = new List<Vector2>
        {
            new Vector2(-56, -26.5f), new Vector2(-55, -25.5f), new Vector2(-54, -26.5f),     // cámara secreta
            new Vector2(-50, -26.5f), new Vector2(-46, -26.5f), new Vector2(-31.5f, -21f),
            new Vector2(-16.5f, -19.5f),                                                      // sobre el muro
            new Vector2(2.5f, -23.5f), new Vector2(4f, -23.5f), new Vector2(9.5f, -21.5f),   // cenote
            new Vector2(15.5f, -21.5f), new Vector2(17f, -21.5f), new Vector2(21.5f, -23.5f),
            new Vector2(30, -26.5f), new Vector2(34, -26.5f), new Vector2(38, -26.5f), new Vector2(37, -21.5f),
        };
        for (int i = 1; i <= 4; i++) { var l = Ledges[i]; spots.Add(new Vector2(X(l.left ? 113.5f : 123.5f), Y0 - l.row + 2.5f)); }
        var coins = Object.FindObjectsByType<PickUp>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        for (int i = 0; i < coins.Length; i++)
        {
            var p = i < spots.Count ? spots[i] : new Vector2(80f + i * 2f, 9.5f);   // sobrantes: camino del pueblo
            coins[i].transform.position = p;
            if (coins[i].GetComponent<CoinFX>() == null) coins[i].gameObject.AddComponent<CoinFX>();
        }

        // --- checkpoints, pistas, salida, agua mortal ---
        var cps = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        if (cps.Length > 0) cps[0].transform.position = Floor(-11f, -20f);
        if (cps.Length > 1) cps[1].transform.position = Floor(46f, -20f);
        var hints = GameObject.Find("_NivelMejoras/Pistas");
        string[] texts = { "A / D  MOVERTE\nESPACIO  SALTAR", "SUBE A LA RELIQUIA", "ESPACIO EN EL AIRE\nDOBLE SALTO", "CUIDADO CON EL AGUA", "SUBE AL PUEBLO" };
        Vector2[] hintPos = { new Vector2(-49, -23), new Vector2(-33, -20), new Vector2(-22, -19), new Vector2(-1, -20), new Vector2(57, -22) };
        if (hints != null)
            for (int i = 0; i < hints.transform.childCount && i < texts.Length; i++)
            {
                var h = hints.transform.GetChild(i);
                h.position = hintPos[i];
                h.GetComponent<TMP_Text>().text = texts[i];
            }
        var secretHint = Object.Instantiate(hints.transform.GetChild(0).gameObject, hints.transform);
        secretHint.transform.position = new Vector2(-55f, -22f);
        secretHint.GetComponent<TMP_Text>().text = "MANTEN J\nATAQUE FUERTE";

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
        foreach (var t in All("background4b_1")) { }
        var rocks = All("background4b_1").ToList();
        if (rocks.Count > 0) rocks[0].position = new Vector2(2f, -27.5f);
        if (rocks.Count > 1) rocks[1].position = new Vector2(19f, -27.5f);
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

    static void PlaceEnemy(List<EnemyMovement> list, int i, float x, float yFrom)
    {
        if (i >= list.Count) return;
        var e = list[i];
        var cap = e.GetComponent<CapsuleCollider2D>();
        float off = cap != null ? -(cap.offset.y - cap.size.y * 0.5f) * Mathf.Abs(e.transform.lossyScale.y) + 0.02f : 1f;
        e.transform.position = Floor(x, yFrom) + Vector2.up * off;
    }
}
