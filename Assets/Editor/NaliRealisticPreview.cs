using System.IO;
using UnityEditor;
using UnityEngine;

// Vista previa de un tileset de cueva realista (caliza de Yucatán / cenote).
// Renderizado por píxel con ruido fractal enlosable, sombreado por relieve y tramado ordenado.
public static class NaliRealisticPreview
{
    const int T = 32;

    // Paleta: caliza fría y apagada, tierra, musgo oscuro, agua de cenote
    static readonly Color[] Rock = { new Color(0.07f, 0.07f, 0.08f), new Color(0.15f, 0.14f, 0.14f), new Color(0.25f, 0.23f, 0.22f), new Color(0.37f, 0.34f, 0.31f), new Color(0.50f, 0.46f, 0.40f) };
    static readonly Color[] Ruin = { new Color(0.12f, 0.12f, 0.12f), new Color(0.24f, 0.23f, 0.21f), new Color(0.38f, 0.36f, 0.32f), new Color(0.52f, 0.49f, 0.43f), new Color(0.63f, 0.59f, 0.51f) };
    static readonly Color[] MossC = { new Color(0.10f, 0.13f, 0.08f), new Color(0.17f, 0.22f, 0.11f), new Color(0.26f, 0.32f, 0.15f) };
    static readonly Color Soil = new Color(0.19f, 0.14f, 0.10f), Outline = new Color(0.03f, 0.03f, 0.04f);
    static readonly Color[] Water = { new Color(0.02f, 0.08f, 0.10f), new Color(0.04f, 0.17f, 0.19f), new Color(0.10f, 0.32f, 0.33f), new Color(0.38f, 0.62f, 0.58f) };
    static readonly Color Fog = new Color(0.05f, 0.06f, 0.08f);

    static readonly float[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

    static readonly string[] Map =
    {
        "#########....#############",
        "########......############",
        "###..................#####",
        "##.....................###",
        "#.......................##",
        "#........................#",
        "#.....TTT................#",
        "#....TTTTT.........####..#",
        "#...TTTTTTT.......######.#",
        "#..TTTTTTTTT......#......#",
        "###########~~~~~~#########",
        "###########~~~~~~#########",
        "##########################",
        "##########################",
    };

    // ---------- ruido ----------
    static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }

    static float Value(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float x, float y, int seed, int oct = 5)
    {
        float v = 0, amp = 0.5f, f = 1f / 24f;
        for (int i = 0; i < oct; i++) { v += Value(x * f, y * f, seed + i * 17) * amp; amp *= 0.5f; f *= 2f; }
        return v;
    }

    static Color Pick(Color[] pal, float t, int x, int y)
    {
        float d = (Bayer[x & 3, y & 3] / 16f - 0.5f) / (pal.Length - 1);
        int i = Mathf.Clamp(Mathf.RoundToInt((t + d) * (pal.Length - 1)), 0, pal.Length - 1);
        return pal[i];
    }

    // ---------- máscara ----------
    static int W, H;
    static char CellAt(int px, int py)   // py = 0 arriba
    {
        int c = px / T, r = py / T;
        if (c < 0 || r < 0 || c >= Map[0].Length || r >= Map.Length) return '#';
        return Map[r][c];
    }

    // Bordes orgánicos: la roca se deforma con ruido; las ruinas solo se astillan.
    static char Solid(int x, int y)
    {
        char raw = CellAt(x, y);
        if (raw == 'T')
        {
            int lx = x % T, ly = y % T;
            bool corner = (lx < 3 || lx > T - 4) && (ly < 3 || ly > T - 4);
            if (corner && Hash(x / T, y / T, 4) > 0.4f) return '.';
            return 'T';
        }
        float dx = (Fbm(x, y, 11, 4) - 0.5f) * 44f, dy = (Fbm(x, y, 23, 4) - 0.5f) * 44f;
        char c = CellAt(x + (int)dx, y + (int)dy);
        return c == 'T' ? '.' : c;
    }

    [MenuItem("Nali/6c Vista previa tileset realista")]
    public static void Preview()
    {
        W = Map[0].Length * T; H = Map.Length * T;
        var mask = new char[W, H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) mask[x, y] = Solid(x, y);

        Distance(mask);
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                char m = mask[x, y];
                Color c = m == '#' ? RockPixel(mask, x, y) : m == 'T' ? RuinPixel(mask, x, y) : m == '~' ? WaterPixel(x, y) : BackgroundPixel(x, y);
                tex.SetPixel(x, H - 1 - y, c);
            }

        Roots(tex, mask);
        Stalactites(tex, mask);
        LightShaft(tex);
        tex.Apply();

        var big = new Texture2D(W * 2, H * 2, TextureFormat.RGBA32, false);
        for (int y = 0; y < big.height; y++) for (int x = 0; x < big.width; x++) big.SetPixel(x, y, tex.GetPixel(x / 2, y / 2));
        big.Apply();
        string path = Path.Combine(Path.GetTempPath(), "nali_tileset_realista.png");
        File.WriteAllBytes(path, big.EncodeToPNG());
        Object.DestroyImmediate(tex); Object.DestroyImmediate(big);
        Debug.Log("[Nali] Vista previa realista: " + path);
    }

    static int[,] dist;
    // Distancia (en píxeles) de cada píxel sólido al aire más cercano
    static void Distance(char[,] m)
    {
        dist = new int[W, H];
        var q = new System.Collections.Generic.Queue<Vector2Int>();
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            if (Air(m, x, y)) { dist[x, y] = 0; q.Enqueue(new Vector2Int(x, y)); } else dist[x, y] = 999;
        }
        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (q.Count > 0)
        {
            var p = q.Dequeue();
            if (dist[p.x, p.y] >= 40) continue;
            foreach (var d in dirs)
            {
                var n = p + d;
                if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H || dist[n.x, n.y] <= dist[p.x, p.y] + 1) continue;
                dist[n.x, n.y] = dist[p.x, p.y] + 1; q.Enqueue(n);
            }
        }
    }

    static bool Air(char[,] m, int x, int y) => x >= 0 && y >= 0 && x < W && y < H && m[x, y] != '#' && m[x, y] != 'T';

    static Color RockPixel(char[,] m, int x, int y)
    {
        // contorno oscuro y superficie con tierra y musgo
        if (Air(m, x - 1, y) || Air(m, x + 1, y) || Air(m, x, y - 1) || Air(m, x, y + 1)) return Outline;
        int airAbove = 0; for (int i = 1; i <= 7; i++) if (Air(m, x, y - i)) { airAbove = i; break; }
        float h = Fbm(x, y, 1);
        float gx = Fbm(x + 1, y, 1) - Fbm(x - 1, y, 1), gy = Fbm(x, y + 1, 1) - Fbm(x, y - 1, 1);
        float lit = Mathf.Clamp01(0.45f + (-gx - gy) * 9f);                    // luz desde arriba-izquierda
        float strata = Mathf.Sin(y * 0.35f + Fbm(x, y, 5, 2) * 6f) * 0.08f;    // vetas de sedimento
        float t = Mathf.Clamp01(h * 0.5f + lit * 0.55f + strata - 0.12f);
        if (Fbm(x * 2, y * 2, 9, 2) > 0.68f) t *= 0.55f;                         // grietas
        if (airAbove > 0 && airAbove <= 2) return Pick(MossC, Fbm(x, y, 3, 2) + 0.2f, x, y);
        if (airAbove > 2 && airAbove <= 5) return Hash(x, y, 8) > 0.5f ? Soil : Pick(MossC, 0.2f, x, y);
        // la masa de roca se oscurece hacia dentro: solo el borde recibe luz
        float depth = Mathf.Clamp01(dist[x, y] / 36f);
        t = t * Mathf.Lerp(1.1f, 0.12f, Mathf.Sqrt(depth));
        return Pick(Rock, t, x, y);
    }

    static Color RuinPixel(char[,] m, int x, int y)
    {
        if (Air(m, x - 1, y) || Air(m, x + 1, y) || Air(m, x, y - 1) || Air(m, x, y + 1)) return Outline;
        int lx = x % T, ly = y % 16;
        int off = ((y / 16) % 2) * 16;
        int bx = (x + off) % T;
        if (ly == 15 || bx == 0) return Pick(Ruin, 0.1f, x, y);                  // juntas
        float wear = Fbm(x, y, 31, 4);
        float t = 0.55f + (ly < 2 ? 0.25f : 0f) - (ly > 12 ? 0.2f : 0f) + (wear - 0.5f) * 0.6f;
        if (Fbm(x * 3, y * 3, 41, 2) > 0.8f) t = 0.2f;                          // desconchados
        bool topExposed = Air(m, x, y - 1) || Air(m, x, y - 2) || Air(m, x, y - 3);
        if (topExposed && Fbm(x, y, 3, 2) > 0.45f) return Pick(MossC, 0.6f, x, y);
        return Pick(Ruin, Mathf.Clamp01(t), x, y);
    }

    static Color WaterPixel(int x, int y)
    {
        int surface = 10 * T;
        float depth = (y - surface) / (float)(2 * T);
        float ripple = Mathf.Sin(x * 0.25f + Fbm(x, y, 7, 2) * 8f) * 0.5f + 0.5f;
        float t = Mathf.Clamp01(0.7f - depth * 0.9f + (y - surface < 3 ? 0.35f : 0f) + ripple * 0.1f);
        if (y - surface < 2 && ripple > 0.7f) return Water[3];
        return Pick(Water, t, x, y);
    }

    static Color BackgroundPixel(int x, int y)
    {
        // dos capas de roca lejana con niebla
        float far = Fbm(x * 0.5f + 300, y * 0.5f, 51, 4);
        float near = Fbm(x * 0.8f + 100, y * 0.8f, 61, 4);
        float t = far * 0.16f + (near > 0.6f ? 0.12f + (near - 0.6f) * 0.5f : 0f);
        Color c = Pick(Rock, Mathf.Clamp01(t), x, y);
        float fog = Mathf.Clamp01(y / (float)H * 0.6f + 0.25f);
        return Color.Lerp(c, Fog, fog * 0.7f);
    }

    static void Roots(Texture2D tex, char[,] m)
    {
        for (int x = 8 * T - 10; x < 14 * T + 10; x += 3)
        {
            if (Hash(x, 0, 71) < 0.55f) continue;
            int y = 0; while (y < H && !Air(m, x, y)) y++;
            int len = 10 + (int)(Hash(x, 1, 72) * 70);
            float sway = 0f;
            for (int i = 0; i < len && y + i < H; i++)
            {
                sway += (Hash(x, i, 73) - 0.5f) * 0.6f;
                int px = x + Mathf.RoundToInt(sway);
                if (px < 0 || px >= W) break;
                Color c = i % 9 == 4 && Hash(x, i, 74) > 0.4f ? MossC[2] : new Color(0.20f, 0.15f, 0.10f);
                tex.SetPixel(px, H - 1 - (y + i), c);
            }
        }
    }

    static void Stalactites(Texture2D tex, char[,] m)
    {
        for (int x = 4; x < W - 4; x++)
        {
            if (Hash(x, 5, 81) < 0.93f) continue;
            int y = 0;
            while (y < H - 1 && !(m[x, y] == '#' && Air(m, x, y + 1))) y++;
            if (y >= H - 1 || y > 8 * T) continue;
            int len = 8 + (int)(Hash(x, 6, 82) * 30), half = 2 + (int)(Hash(x, 7, 83) * 3);
            for (int i = 0; i < len; i++)
            {
                int w = Mathf.Max(0, Mathf.RoundToInt(half * (1f - i / (float)len)));
                for (int dx = -w; dx <= w; dx++)
                {
                    int px = x + dx, py = y + 1 + i;
                    if (px < 0 || px >= W || py >= H || !Air(m, px, py)) continue;
                    Color c = Mathf.Abs(dx) == w ? Outline : Pick(Rock, 0.35f + (dx < 0 ? 0.2f : -0.1f), px, py);
                    tex.SetPixel(px, H - 1 - py, c);
                }
            }
        }
    }

    static void LightShaft(Texture2D tex)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float axis = 11 * T + y * 0.22f;
                float b = Mathf.Max(0f, 1f - Mathf.Abs(x - axis) / (2.4f * T)) * Mathf.Clamp01(1f - y / (float)(11 * T));
                if (b <= 0f) continue;
                var c = tex.GetPixel(x, H - 1 - y);
                c += new Color(0.55f, 0.52f, 0.42f) * b * 0.22f;
                if (Hash(x, y, 91) > 0.9985f) c = new Color(0.85f, 0.82f, 0.7f);   // polvo en el haz
                tex.SetPixel(x, H - 1 - y, c);
            }
    }
}
