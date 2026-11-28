using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Tileset "Templo del Cenote" en pixel art 16x16, generado por código.
// Menú Nali/6 crea una imagen de vista previa (tiles + escena de ejemplo).
public static class NaliTileset
{
    public const int T = 16;

    // Paleta oscura (estilo metroidvania): piedra pizarra azulada, musgo y jade bioluminiscentes
    static readonly Dictionary<char, Color> DarkPal = new Dictionary<char, Color>
    {
        { 'O', new Color(0.03f, 0.04f, 0.07f) },
        { 'L', new Color(0.40f, 0.45f, 0.54f) },
        { 'M', new Color(0.25f, 0.29f, 0.37f) },
        { 'D', new Color(0.17f, 0.20f, 0.27f) },
        { 'K', new Color(0.08f, 0.09f, 0.13f) },
        { 'g', new Color(0.50f, 1.00f, 0.85f) },
        { 'G', new Color(0.14f, 0.46f, 0.44f) },
        { 'm', new Color(0.07f, 0.24f, 0.26f) },
        { 'j', new Color(0.55f, 1.00f, 0.90f) },
        { 'J', new Color(0.14f, 0.48f, 0.46f) },
        { 'c', new Color(0.21f, 0.23f, 0.31f) },
        { 'C', new Color(0.13f, 0.14f, 0.20f) },
        { 'k', new Color(0.04f, 0.04f, 0.07f) },
        { 'b', new Color(0.09f, 0.10f, 0.15f) },
        { 'B', new Color(0.04f, 0.05f, 0.08f) },
    };

    static Dictionary<char, Color> activePal;
    static Dictionary<char, Color> Pal => activePal ?? LightPal;
    public static void UseDark(bool dark) { activePal = dark ? DarkPal : LightPal; }

    static readonly Dictionary<char, Color> LightPal = new Dictionary<char, Color>
    {
        { 'O', new Color(0.22f, 0.16f, 0.11f) },   // contorno
        { 'L', new Color(0.94f, 0.87f, 0.69f) },   // caliza clara
        { 'M', new Color(0.81f, 0.71f, 0.51f) },   // caliza
        { 'D', new Color(0.62f, 0.51f, 0.35f) },   // caliza sombra
        { 'K', new Color(0.42f, 0.33f, 0.22f) },   // junta
        { 'g', new Color(0.58f, 0.80f, 0.36f) },   // pasto claro
        { 'G', new Color(0.33f, 0.60f, 0.28f) },   // pasto
        { 'm', new Color(0.24f, 0.45f, 0.25f) },   // musgo oscuro
        { 'j', new Color(0.40f, 0.85f, 0.72f) },   // jade
        { 'J', new Color(0.18f, 0.50f, 0.44f) },   // jade oscuro
        { 'c', new Color(0.47f, 0.44f, 0.52f) },   // roca cueva clara
        { 'C', new Color(0.33f, 0.30f, 0.38f) },   // roca cueva
        { 'k', new Color(0.18f, 0.16f, 0.22f) },   // grieta
        { 'b', new Color(0.30f, 0.26f, 0.24f) },   // muro de fondo
        { 'B', new Color(0.20f, 0.17f, 0.16f) },   // muro de fondo oscuro
    };

    // ---------- tiles dibujados (fila superior primero) ----------
    public static readonly string[] TempleTop =
    {
        "g..g.g...g..g.g.",
        "gggggggggggggggg",
        "GgGgGGgGgGGgGgGG",
        "GGmGGGGmGGGGmGGG",
        "LmLLLLLLLKLmLLLL",
        "LMMMMMMMMKLMMMMM",
        "MMMMMMMMDKMMMMMD",
        "DDDDDDDDDKDDDDDD",
        "KKKKKKKKKKKKKKKK",
        "LLLLKLLLLLLLLKLL",
        "MMMMKLMMMMMMMKLM",
        "MMMMKMMMMMMMMKMM",
        "MMMDKMMMMMMMDKMM",
        "DDDDKDDDDDDDDKDD",
        "KKKKKKKKKKKKKKKK",
        "LLLLLLLKLLLLLLLL",
    };

    public static readonly string[] TempleFill =
    {
        "LLLLLLLKLLLLLLLL",
        "MMMMMMMKLMMMMMMM",
        "MMMMMMMKMMMMMMMM",
        "MMMMMMDKMMMMMMMD",
        "DDDDDDDKDDDDDDDD",
        "KKKKKKKKKKKKKKKK",
        "LLLKLLLLLLLLKLLL",
        "MMMKLMMMMMMMKLMM",
        "MMMKMMMMMMMMKMMM",
        "MMDKMMMMMMMDKMMM",
        "DDDKDDDDDDDDKDDD",
        "KKKKKKKKKKKKKKKK",
        "LLLLLLLKLLLLLLLL",
        "MMMMMMMKLMMMMMMM",
        "DDDDDDDKDDDDDDDD",
        "KKKKKKKKKKKKKKKK",
    };

    // Banda con greca escalonada (xicalcoliuhqui) en jade
    public static readonly string[] Greca =
    {
        "KKKKKKKKKKKKKKKK",
        "LLLLLLLLLLLLLLLL",
        "DDDDDDDDDDDDDDDD",
        "DjjjjjjDDjjjjjjD",
        "DjDDDDjDDjDDDDjD",
        "DjDjjDjDDjDjjDjD",
        "DjDjDDjDDjDjDDjD",
        "DjDjjjjDDjDjjjjD",
        "DjDDDDDDDjDDDDDD",
        "DjjjjjjjjjjjjjjD",
        "DDDDDDjDDDDDDjDD",
        "DjjjjDjDDjjjjDjD",
        "DDDDjjjDDDDDjjjD",
        "DDDDDDDDDDDDDDDD",
        "MMMMMMMMMMMMMMMM",
        "KKKKKKKKKKKKKKKK",
    };

    // Plataforma de piedra tallada (se atraviesa desde abajo)
    public static readonly string[] Platform =
    {
        "OOOOOOOOOOOOOOOO",
        "OLLLLLLLLLLLLLLO",
        "OMjMMMMMMMMMMjMO",
        "OMMMMMMMMMMMMMMO",
        "ODDDDDDDDDDDDDDO",
        "OOOOOOOOOOOOOOOO",
        "..m.........m...",
        "..m.........G...",
        "..G.............",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    };

    // ---------- tiles procedurales (roca de cueva tipo voronoi, enlosable) ----------
    public static Color[] CaveRock(bool background, int seed)
    {
        var rnd = new System.Random(seed);
        var pts = new Vector2[6];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(rnd.Next(T), rnd.Next(T));
        var px = new Color[T * T];
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                float d1 = 999f, d2 = 999f; Vector2 nearest = Vector2.zero;
                foreach (var p in pts)
                    for (int ox = -1; ox <= 1; ox++)
                        for (int oy = -1; oy <= 1; oy++)
                        {
                            var q = p + new Vector2(ox * T, oy * T);
                            float d = Vector2.Distance(new Vector2(x, y), q);
                            if (d < d1) { d2 = d1; d1 = d; nearest = q; }
                            else if (d < d2) d2 = d;
                        }
                char ch = 'C';
                if (d2 - d1 < 1.1f) ch = 'k';                                   // grieta entre piedras
                else if (x - nearest.x < -1.5f && y - nearest.y > 1.5f) ch = 'c'; // brillo arriba-izquierda
                Color c = Pal[ch];
                if (background) c = Color.Lerp(c, Pal['B'], 0.55f);
                px[y * T + x] = c;
            }
        return px;
    }

    // Roca de cueva con musgo colgando arriba
    public static Color[] CaveTop(int seed)
    {
        var px = CaveRock(false, seed);
        var rnd = new System.Random(seed + 7);
        for (int x = 0; x < T; x++)
        {
            int depth = 2 + rnd.Next(3);
            for (int i = 0; i < depth; i++)
            {
                int y = T - 1 - i;
                px[y * T + x] = i == 0 ? Pal['g'] : (i == depth - 1 ? Pal['m'] : Pal['G']);
            }
        }
        return px;
    }

    // ---------- utilidades ----------
    public static Color[] FromGrid(string[] rows, bool darken = false)
    {
        var px = new Color[T * T];
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                char ch = rows[y][x];
                Color c = ch == '.' ? Color.clear : Pal[ch];
                if (darken && c.a > 0) c = Color.Lerp(c, Pal['B'], 0.6f);
                px[(T - 1 - y) * T + x] = c;
            }
        return px;
    }

    static void Blit(Texture2D dst, Color[] src, int tx, int ty, int w = T, int h = T)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = src[y * w + x];
                if (c.a <= 0f) continue;
                dst.SetPixel(tx + x, ty + y, c);
            }
    }

    [MenuItem("Nali/6 Vista previa del tileset")]
    public static void PreviewLight() { UseDark(false); Preview(false); }

    [MenuItem("Nali/6b Vista previa del tileset oscuro")]
    public static void PreviewDark() { UseDark(true); Preview(true); UseDark(false); }

    public static void Preview(bool dark)
    {
        // Escena de ejemplo 26x14 tiles. Leyenda: # cueva, ^ cueva con musgo, b fondo cueva, T templo con pasto,
        // F relleno templo, G greca, P plataforma, s cielo, . vacío (fondo de cueva)
        string[] map =
        {
            "ssssssssssssssssssTTTTTTTT",
            "ssssssssssssssssssFFFFFFFF",
            "#################^ssFFFFFF",
            "#bbbbbbbbbbbbbbbb#ssFFFFFF",
            "#bbbbbbbbbbbbbbbb#..FFFFFF",
            "#bbbbbbbbbbbPPPbbb..FFFFFF",
            "#bbbbbbbbbbbbbbbbbbbFFFFFF",
            "#bbbbbTbbbbbbbbbPPPbFFFFFF",
            "#bbbbTFTbbbbbbbbbbbbFFFFFF",
            "#bbbTFGFTbbbbbbbbbbbbbbbbb",
            "#bbTFFFFFTbbbbbbbbbbbbbbbb",
            "TTTTTTTTTTTTTbbbbbTTTTTTTT",
            "FFFFFFFFFFFFF^^^^^FFFFFFFF",
            "GGGGGGGGGGGGG#####GGGGGGGG",
        };
        int W = map[0].Length, H = map.Length;
        int sceneW = W * T, sceneH = H * T;
        int stripH = T + 8;
        var tex = new Texture2D(sceneW, sceneH + stripH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

        // fondo: cielo degradado en la parte de la escena
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++)
                tex.SetPixel(x, y, y >= sceneH ? new Color(0.06f, 0.07f, 0.09f)
                    : dark ? Color.Lerp(new Color(0.10f, 0.18f, 0.26f), new Color(0.03f, 0.05f, 0.12f), y / (float)sceneH)
                           : Color.Lerp(new Color(0.55f, 0.85f, 0.9f), new Color(0.85f, 0.95f, 0.95f), y / (float)sceneH));

        // Siluetas lejanas de selva y pirámide en el cielo nocturno
        if (dark)
        {
            for (int x = 0; x < sceneW; x++)
            {
                int hgt = (int)(10 + 6 * Mathf.Sin(x * 0.05f) + 4 * Mathf.Sin(x * 0.13f + 1f));
                int pyr = Mathf.Max(0, 26 - Mathf.Abs(x - 120) / 1) ;
                int top2 = sceneH - 2 * T + Mathf.Max(hgt, pyr > 0 ? pyr - (pyr % 3) : 0);
                for (int y = sceneH - 2 * T; y < Mathf.Min(top2, sceneH); y++) tex.SetPixel(x, y, new Color(0.04f, 0.08f, 0.12f));
            }
        }

        var top = FromGrid(TempleTop); var fill = FromGrid(TempleFill); var greca = FromGrid(Greca); var plat = FromGrid(Platform);
        for (int r = 0; r < H; r++)
            for (int c = 0; c < W; c++)
            {
                int px = c * T, py = (H - 1 - r) * T;
                int seed = c * 31 + r * 17;
                switch (map[r][c])
                {
                    case '#': Blit(tex, CaveRock(false, seed % 5), px, py); break;
                    case '^': Blit(tex, CaveTop(seed % 5), px, py); break;
                    case 'b': case '.': Blit(tex, CaveRock(true, seed % 5), px, py); break;
                    case 'T': Blit(tex, top, px, py); break;
                    case 'F': Blit(tex, fill, px, py); break;
                    case 'G': Blit(tex, greca, px, py); break;
                    case 'P': Blit(tex, CaveRock(true, seed % 5), px, py); Blit(tex, plat, px, py); break;
                }
            }

        // fila superior: cada tile suelto
        var tiles = new List<Color[]> { top, fill, greca, plat, CaveRock(false, 1), CaveTop(2), CaveRock(true, 3), FromGrid(TempleFill, true) };
        for (int i = 0; i < tiles.Count; i++) Blit(tex, tiles[i], 4 + i * (T + 6), sceneH + 4);

        if (dark) Atmosphere(tex, sceneW, sceneH);

        tex.Apply();
        var big = Scale(tex, 4);
        string path = Path.Combine(Path.GetTempPath(), dark ? "nali_tileset_dark.png" : "nali_tileset_preview.png");
        File.WriteAllBytes(path, big.EncodeToPNG());
        Object.DestroyImmediate(tex); Object.DestroyImmediate(big);
        Debug.Log("[Nali] Vista previa: " + path);
    }

    // Brillo de musgo/jade, haz de luz desde la salida, esporas flotantes y viñeta.
    static void Atmosphere(Texture2D tex, int w, int h)
    {
        var src = tex.GetPixels();
        var add = new Color[src.Length];
        Color g = DarkPal['g'], j = DarkPal['j'];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = src[y * tex.width + x];
                bool glow = Close(c, g) || Close(c, j);
                if (!glow) continue;
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        float f = Mathf.Max(0f, 1f - Mathf.Sqrt(dx * dx + dy * dy) / 4.5f);
                        add[ny * tex.width + nx] += new Color(0.10f, 0.35f, 0.30f) * f * 0.12f;
                    }
            }

        var rnd = new System.Random(5);
        // haz de luz diagonal entrando por la salida de la cueva (arriba a la derecha)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x - 300) + (h - y) * 0.45f;   // eje del haz
                float beam = Mathf.Max(0f, 1f - Mathf.Abs(u) / 38f) * Mathf.Clamp01((y - 40) / 120f);
                add[y * tex.width + x] += new Color(0.35f, 0.55f, 0.6f) * beam * 0.16f;
            }
        // esporas
        for (int i = 0; i < 70; i++)
        {
            int sx = rnd.Next(w), sy = rnd.Next(h - 32);
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = sx + dx, ny = sy + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    float f = (dx == 0 && dy == 0) ? 0.9f : Mathf.Max(0f, 0.25f - (Mathf.Abs(dx) + Mathf.Abs(dy)) * 0.07f);
                    add[ny * tex.width + nx] += new Color(0.5f, 1f, 0.85f) * f;
                }
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int idx = y * tex.width + x;
                var c = src[idx] + add[idx];
                // viñeta
                float vx = (x / (float)w - 0.5f) * 2f, vy = (y / (float)h - 0.5f) * 2f;
                float vig = Mathf.Clamp01(1f - (vx * vx * 0.35f + vy * vy * 0.45f));
                c = Color.Lerp(new Color(0.01f, 0.02f, 0.04f), c, 0.35f + 0.65f * vig);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
    }

    static bool Close(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.05f;

    static Texture2D Scale(Texture2D src, int k)
    {
        var dst = new Texture2D(src.width * k, src.height * k, TextureFormat.RGBA32, false);
        for (int y = 0; y < dst.height; y++)
            for (int x = 0; x < dst.width; x++)
                dst.SetPixel(x, y, src.GetPixel(x / k, y / k));
        dst.Apply();
        return dst;
    }
}
