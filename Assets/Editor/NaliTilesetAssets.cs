using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Genera el tileset oscuro "Templo del Cenote" (32x32) y sus RuleTiles en Assets/Art/Tileset.
public static class NaliTilesetAssets
{
    public const string DIR = "Assets/Art/Tileset/";
    const int S = 32;

    // Paleta oscura
    static readonly Color O = new Color(0.03f, 0.04f, 0.07f);
    static readonly Color StoneL = new Color(0.40f, 0.45f, 0.54f), StoneM = new Color(0.25f, 0.29f, 0.37f), StoneD = new Color(0.17f, 0.20f, 0.27f), Mortar = new Color(0.08f, 0.09f, 0.13f);
    static readonly Color RockL = new Color(0.24f, 0.26f, 0.34f), RockM = new Color(0.14f, 0.15f, 0.21f), Crack = new Color(0.04f, 0.04f, 0.07f);
    static readonly Color MossGlow = new Color(0.50f, 1.00f, 0.85f), Moss = new Color(0.14f, 0.46f, 0.44f), MossDark = new Color(0.07f, 0.24f, 0.26f);
    static readonly Color Jade = new Color(0.55f, 1.00f, 0.90f), JadeDark = new Color(0.14f, 0.48f, 0.46f);
    static readonly Color BgTint = new Color(0.03f, 0.04f, 0.07f);

    public static RuleTile Rock, Temple, Platform, RockBg, TempleBg;
    public static Tile Greca;

    [MenuItem("Nali/7 Generar tileset oscuro")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Tileset")) AssetDatabase.CreateFolder("Assets/Art", "Tileset");

        Rock = TerrainRuleTile("Roca", seed => RockBase(seed, false), true);
        Temple = TerrainRuleTile("Templo", seed => BrickBase(seed, false), false);
        RockBg = RandomTile("RocaFondo", seed => RockBase(seed, true));
        TempleBg = RandomTile("TemploFondo", seed => BrickBase(seed, true));
        Platform = PlatformTile();
        Greca = SimpleTile("Greca", GrecaPixels(), Tile.ColliderType.None);

        AssetDatabase.SaveAssets();
        Debug.Log("[Nali] Tileset oscuro generado en " + DIR);
    }

    public static void LoadOrGenerate()
    {
        Rock = AssetDatabase.LoadAssetAtPath<RuleTile>(DIR + "Roca.asset");
        if (Rock == null) { Generate(); return; }
        Temple = AssetDatabase.LoadAssetAtPath<RuleTile>(DIR + "Templo.asset");
        RockBg = AssetDatabase.LoadAssetAtPath<RuleTile>(DIR + "RocaFondo.asset");
        TempleBg = AssetDatabase.LoadAssetAtPath<RuleTile>(DIR + "TemploFondo.asset");
        Platform = AssetDatabase.LoadAssetAtPath<RuleTile>(DIR + "Plataforma.asset");
        Greca = AssetDatabase.LoadAssetAtPath<Tile>(DIR + "Greca.asset");
    }

    // ---------- bases procedurales (y = 0 arriba) ----------
    static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177; return h ^ (h >> 16); } }

    static Color[] BrickBase(int seed, bool bg)
    {
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int row = y / 8, yy = y % 8;
                int off = (row % 2) * 8;
                int bx = (x + off) % 16;
                int brickId = ((x + off) / 16) % 2 + row * 2;
                Color c;
                if (yy == 7 || bx == 15) c = Mortar;
                else
                {
                    c = yy == 0 ? StoneL : yy == 6 ? StoneD : StoneM;
                    if (bx == 0 && yy < 6) c = Color.Lerp(c, StoneL, 0.5f);
                    float tone = (Hash(brickId, seed, 3) % 100) / 100f;
                    c = Color.Lerp(c, StoneD, tone * 0.35f);
                    uint n = Hash(x, y, seed) % 23;
                    if (n == 0) c = StoneD; else if (n == 1) c = Color.Lerp(c, StoneL, 0.4f);
                }
                if (bg) c = Color.Lerp(c, BgTint, 0.8f);
                px[y * S + x] = c;
            }
        return px;
    }

    static Color[] RockBase(int seed, bool bg)
    {
        var rnd = new System.Random(seed * 13 + 1);
        var pts = new Vector2[9];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(rnd.Next(S), rnd.Next(S));
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d1 = 999f, d2 = 999f; Vector2 near = Vector2.zero;
                foreach (var p in pts)
                    for (int ox = -1; ox <= 1; ox++)
                        for (int oy = -1; oy <= 1; oy++)
                        {
                            var q = p + new Vector2(ox * S, oy * S);
                            float d = Vector2.Distance(new Vector2(x, y), q);
                            if (d < d1) { d2 = d1; d1 = d; near = q; } else if (d < d2) d2 = d;
                        }
                Color c = RockM;
                if (d2 - d1 < 1.3f) c = Crack;
                else
                {
                    float lit = Mathf.Clamp01(((near.x - x) + (near.y - y)) / 10f);   // luz desde arriba-izquierda
                    c = Color.Lerp(RockM, RockL, lit * 0.8f);
                    if (Hash(x, y, seed) % 29 == 0) c = Crack;
                }
                if (bg) c = Color.Lerp(c, BgTint, 0.8f);
                px[y * S + x] = c;
            }
        return px;
    }

    // Aplica bordes expuestos: musgo arriba, luz de borde a la izquierda, sombra a la derecha, contorno abajo.
    static Color[] Edged(Color[] src, bool top, bool right, bool bottom, bool left, int seed, bool hangingMoss)
    {
        var px = (Color[])src.Clone();
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = px[y * S + x];
                if (left && x == 0 || right && x == S - 1 || bottom && y == S - 1) c = O;
                else if (left && x == 1) c = Color.Lerp(c, MossGlow, 0.18f);
                else if (right && x == S - 2) c = Color.Lerp(c, O, 0.4f);
                else if (bottom && y == S - 2) c = Color.Lerp(c, O, 0.45f);
                px[y * S + x] = c;
            }
        if (top)
        {
            for (int x = 0; x < S; x++)
            {
                uint h = Hash(x, 0, seed);
                int depth = 4 + (int)(h % 3);
                px[0 * S + x] = (h % 3 == 0) ? MossGlow : Color.clear;          // briznas
                for (int y = 1; y <= depth; y++)
                    px[y * S + x] = y == 1 ? MossGlow : y == 2 ? Color.Lerp(MossGlow, Moss, 0.5f) : y < depth ? Moss : MossDark;
                px[(depth + 1) * S + x] = O;
            }
        }
        if (bottom && hangingMoss)
        {
            for (int x = 2; x < S - 2; x += 1)
            {
                uint h = Hash(x, 99, seed);
                if (h % 5 != 0) continue;
                int len = 2 + (int)(h % 4);
                for (int i = 0; i < len; i++) px[(S - 2 - i) * S + x] = i == len - 1 ? MossGlow : Moss;
            }
        }
        // esquinas redondeadas
        if (top && left) { px[0] = Color.clear; px[1] = Color.clear; px[S] = Color.clear; }
        if (top && right) { px[S - 1] = Color.clear; px[S - 2] = Color.clear; px[2 * S - 1] = Color.clear; }
        if (bottom && left) { px[(S - 1) * S] = Color.clear; px[(S - 1) * S + 1] = Color.clear; px[(S - 2) * S] = Color.clear; }
        if (bottom && right) { px[S * S - 1] = Color.clear; px[S * S - 2] = Color.clear; px[(S - 1) * S - 1] = Color.clear; }
        return px;
    }

    static Color[] PlatformPixels(bool leftCap, bool rightCap)
    {
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = Color.clear;
                if (y <= 10)
                {
                    c = y == 0 || y == 10 ? O : y == 1 ? StoneL : y >= 8 ? StoneD : StoneM;
                    if (y == 1 && Hash(x, 0, 5) % 3 == 0) c = MossGlow;
                    if ((x == 6 || x == 25) && y >= 4 && y <= 6) c = Jade;
                    if (leftCap && x == 0 || rightCap && x == S - 1) c = O;
                    if (leftCap && x == 1 && y > 0 && y < 10) c = Color.Lerp(c, MossGlow, 0.18f);
                    if ((leftCap && x == 0 || rightCap && x == S - 1) && (y == 0 || y == 10)) c = Color.clear;
                }
                else
                {
                    uint h = Hash(x, 7, 11);
                    int len = (int)(h % 9);
                    if (h % 4 == 0 && y - 10 <= len && x > 2 && x < S - 3) c = y - 10 == len ? MossGlow : Moss;
                }
                px[y * S + x] = c;
            }
        return px;
    }

    static Color[] GrecaPixels()
    {
        string[] g =
        {
            "KKKKKKKKKKKKKKKK", "LLLLLLLLLLLLLLLL", "DDDDDDDDDDDDDDDD", "DjjjjjjDDjjjjjjD",
            "DjDDDDjDDjDDDDjD", "DjDjjDjDDjDjjDjD", "DjDjDDjDDjDjDDjD", "DjDjjjjDDjDjjjjD",
            "DjDDDDDDDjDDDDDD", "DjjjjjjjjjjjjjjD", "DDDDDDjDDDDDDjDD", "DjjjjDjDDjjjjDjD",
            "DDDDjjjDDDDDjjjD", "DDDDDDDDDDDDDDDD", "MMMMMMMMMMMMMMMM", "KKKKKKKKKKKKKKKK",
        };
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                char ch = g[y / 2][x / 2];
                px[y * S + x] = ch == 'j' ? Jade : ch == 'L' ? StoneL : ch == 'M' ? StoneM : ch == 'K' ? Mortar : StoneD;
            }
        return px;
    }

    // ---------- creación de assets ----------
    static Sprite SaveSprite(string name, Color[] topDown)
    {
        string path = DIR + name + ".png";
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) tex.SetPixel(x, S - 1 - y, topDown[y * S + x]);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = S;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static T SaveTile<T>(T tile, string name) where T : TileBase
    {
        string path = DIR + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) { EditorUtility.CopySerialized(tile, existing); EditorUtility.SetDirty(existing); return existing; }
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    static readonly Vector3Int Up = new Vector3Int(0, 1, 0), Right = new Vector3Int(1, 0, 0), Down = new Vector3Int(0, -1, 0), Left = new Vector3Int(-1, 0, 0);

    // 16 variantes según qué lados están expuestos (vecino distinto arriba/derecha/abajo/izquierda).
    static RuleTile TerrainRuleTile(string name, System.Func<int, Color[]> baseFn, bool hangingMoss)
    {
        var tile = ScriptableObject.CreateInstance<RuleTile>();
        var fills = new List<Sprite>();
        for (int v = 0; v < 3; v++) fills.Add(SaveSprite(name + "_relleno" + v, baseFn(v)));
        tile.m_DefaultSprite = fills[0];
        tile.m_DefaultColliderType = Tile.ColliderType.Grid;

        for (int mask = 0; mask < 16; mask++)
        {
            bool top = (mask & 1) != 0, right = (mask & 2) != 0, bottom = (mask & 4) != 0, left = (mask & 8) != 0;
            var rule = new RuleTile.TilingRule
            {
                m_ColliderType = Tile.ColliderType.Grid,
                m_NeighborPositions = new List<Vector3Int> { Up, Right, Down, Left },
                m_Neighbors = new List<int>
                {
                    top ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                    right ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                    bottom ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                    left ? RuleTile.TilingRuleOutput.Neighbor.NotThis : RuleTile.TilingRuleOutput.Neighbor.This,
                },
            };
            if (mask == 0)
            {
                rule.m_Sprites = fills.ToArray();
                rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random;
            }
            else
            {
                rule.m_Sprites = new[] { SaveSprite(name + "_borde" + mask, Edged(baseFn(mask % 3), top, right, bottom, left, mask, hangingMoss)) };
            }
            tile.m_TilingRules.Add(rule);
        }
        return SaveTile(tile, name);
    }

    static RuleTile RandomTile(string name, System.Func<int, Color[]> baseFn)
    {
        var tile = ScriptableObject.CreateInstance<RuleTile>();
        var sprites = new Sprite[3];
        for (int v = 0; v < 3; v++) sprites[v] = SaveSprite(name + v, baseFn(v + 10));
        tile.m_DefaultSprite = sprites[0];
        tile.m_DefaultColliderType = Tile.ColliderType.None;
        tile.m_TilingRules.Add(new RuleTile.TilingRule
        {
            m_Sprites = sprites,
            m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random,
            m_ColliderType = Tile.ColliderType.None,
        });
        return SaveTile(tile, name);
    }

    static RuleTile PlatformTile()
    {
        var tile = ScriptableObject.CreateInstance<RuleTile>();
        var mid = SaveSprite("Plataforma_medio", PlatformPixels(false, false));
        var l = SaveSprite("Plataforma_izq", PlatformPixels(true, false));
        var r = SaveSprite("Plataforma_der", PlatformPixels(false, true));
        var single = SaveSprite("Plataforma_sola", PlatformPixels(true, true));
        tile.m_DefaultSprite = single;
        tile.m_DefaultColliderType = Tile.ColliderType.Grid;
        int This = RuleTile.TilingRuleOutput.Neighbor.This, Not = RuleTile.TilingRuleOutput.Neighbor.NotThis;
        void Add(Sprite s, int left, int right) => tile.m_TilingRules.Add(new RuleTile.TilingRule
        {
            m_Sprites = new[] { s },
            m_ColliderType = Tile.ColliderType.Grid,
            m_NeighborPositions = new List<Vector3Int> { Left, Right },
            m_Neighbors = new List<int> { left, right },
        });
        Add(mid, This, This); Add(l, Not, This); Add(r, This, Not); Add(single, Not, Not);
        return SaveTile(tile, "Plataforma");
    }

    static Tile SimpleTile(string name, Color[] px, Tile.ColliderType collider)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = SaveSprite(name, px);
        tile.colliderType = collider;
        return SaveTile(tile, name);
    }
}
