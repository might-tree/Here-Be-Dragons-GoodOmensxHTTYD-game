using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>
    /// Procedural textures (brick, cobbles, sand, tartan, wood, stone, cloth...), generated once and cached,
    /// so the game still needs no image files. Most are greyscale-ish detail meant to be tinted by the material.
    /// </summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D Make(string key, int size, System.Func<int, int, System.Random, Color> px, bool clamp = false)
        {
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            var rng = new System.Random(key.GetHashCode());
            t = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = key, wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    cols[y * size + x] = px(x, y, rng);
            t.SetPixels(cols);
            t.Apply(true);
            cache[key] = t;
            return t;
        }

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>Tileable value noise in 0..1.</summary>
        static float Noise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int Wrap(int v) => ((v % period) + period) % period;
            float a = Hash(Wrap(x0), Wrap(y0), seed), b = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float c = Hash(Wrap(x0), Wrap(y0 + 1), seed), d = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float u, float v, int baseFreq, int seed, int octaves = 4)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            int f = baseFreq;
            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(u * f, v * f, f, seed + o) * amp;
                norm += amp;
                amp *= 0.5f;
                f *= 2;
            }
            return sum / norm;
        }

        /// <summary>Running-bond brickwork with mortar; tint with the brick colour.</summary>
        public static Texture2D Brick => Make("brick", 256, (x, y, r) =>
        {
            float u = x / 256f, v = y / 256f;
            int row = (int)(v * 16);
            float bu = u * 8 + (row % 2) * 0.5f;
            int col = Mathf.FloorToInt(bu);
            float fu = bu - col, fv = v * 16 - row;
            bool mortar = fu < 0.06f || fv < 0.12f;
            float n = Fbm(u, v, 16, 3) * 0.25f;
            if (mortar) return new Color(0.82f, 0.8f, 0.76f) * (0.9f + n * 0.4f);
            float brick = 0.78f + Hash(col, row, 7) * 0.3f - n;
            return new Color(brick, brick * 0.97f, brick * 0.95f);
        });

        /// <summary>Square-cut sandstone blocks (Edinburgh, the kirk).</summary>
        public static Texture2D Stone => Make("stone", 256, (x, y, r) =>
        {
            float u = x / 256f, v = y / 256f;
            int row = (int)(v * 6);
            float bu = u * 4 + (row % 2) * 0.37f;
            int col = Mathf.FloorToInt(bu);
            float fu = bu - col, fv = v * 6 - row;
            bool joint = fu < 0.025f || fv < 0.04f;
            float n = Fbm(u, v, 8, 11);
            float k = joint ? 0.55f : 0.72f + Hash(col, row, 5) * 0.22f + (n - 0.5f) * 0.35f;
            return new Color(k, k * 0.98f, k * 0.93f);
        });

        /// <summary>Weathered rock: layered noise with darker cracks.</summary>
        public static Texture2D Rock => Make("rock", 256, (x, y, r) =>
        {
            float u = x / 256f, v = y / 256f;
            float n = Fbm(u, v, 4, 81, 5);
            float strata = Mathf.Sin((v * 9 + n * 2.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float crack = Mathf.Abs(Fbm(u, v, 8, 82, 3) - 0.5f) < 0.012f ? 0.85f : 1f;
            float k = (0.62f + n * 0.4f + strata * 0.08f) * crack;
            return new Color(k, k * 0.96f, k * 0.9f);
        });

        /// <summary>Rounded cobbles with dark gaps.</summary>
        public static Texture2D Cobbles => Make("cobbles", 256, (x, y, r) =>
        {
            float u = x / 256f * 10, v = y / 256f * 10;
            int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
            float best = 9, second = 9;
            int id = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j;
                    float px = gx + 0.2f + Hash(((gx % 10) + 10) % 10, ((gy % 10) + 10) % 10, 1) * 0.6f;
                    float py = gy + 0.2f + Hash(((gx % 10) + 10) % 10, ((gy % 10) + 10) % 10, 2) * 0.6f;
                    float d = (u - px) * (u - px) + (v - py) * (v - py);
                    if (d < best) { second = best; best = d; id = gx * 31 + gy; }
                    else if (d < second) second = d;
                }
            float edge = Mathf.Sqrt(second) - Mathf.Sqrt(best);
            float k = edge < 0.08f ? 0.35f : 0.62f + Hash(id, 3, 9) * 0.25f - Mathf.Sqrt(best) * 0.2f;
            return new Color(k, k * 0.98f, k * 0.95f);
        });

        /// <summary>Paving slabs (London pavements).</summary>
        public static Texture2D Paving => Make("paving", 256, (x, y, r) =>
        {
            float u = x / 256f, v = y / 256f;
            bool joint = (u * 4) % 1f < 0.02f || (v * 4) % 1f < 0.02f;
            float n = Fbm(u, v, 16, 21);
            float k = joint ? 0.5f : 0.74f + (n - 0.5f) * 0.25f + Hash((int)(u * 4), (int)(v * 4), 4) * 0.08f;
            return new Color(k, k, k * 0.97f);
        });

        /// <summary>Tarmac with grit.</summary>
        public static Texture2D Tarmac => Make("tarmac", 256, (x, y, r) =>
        {
            float n = Fbm(x / 256f, y / 256f, 32, 31, 3);
            float k = 0.8f + (n - 0.5f) * 0.3f + (Hash(x, y, 5) > 0.93f ? 0.15f : 0f);
            return new Color(k, k, k);
        });

        /// <summary>Wind-rippled sand.</summary>
        public static Texture2D Sand => Make("sand", 256, (x, y, r) =>
        {
            float u = x / 256f, v = y / 256f;
            float ripple = Mathf.Sin((v * 14 + Fbm(u, v, 4, 41) * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float k = 0.86f + ripple * 0.08f + (Fbm(u, v, 16, 42) - 0.5f) * 0.18f + (Hash(x, y, 9) - 0.5f) * 0.06f;
            return new Color(k, k * 0.97f, k * 0.92f);
        });

        /// <summary>Grass and earth, mottled.</summary>
        public static Texture2D Grass => Make("grass", 256, (x, y, r) =>
        {
            float u = x / 256f, v = y / 256f;
            float n = Fbm(u, v, 8, 51);
            float blade = Hash(x, y, 52);
            float k = 0.75f + (n - 0.5f) * 0.5f + (blade - 0.5f) * 0.15f;
            return new Color(k * 0.95f, k, k * 0.9f);
        });

        /// <summary>Wooden planks running along u.</summary>
        public static Texture2D Wood => Make("wood", 128, (x, y, r) =>
        {
            float u = x / 128f, v = y / 128f;
            int plank = (int)(v * 4);
            float grain = Fbm(u * 0.25f, v, 8, 61 + plank, 3);
            bool gap = (v * 4) % 1f < 0.05f;
            float k = gap ? 0.45f : 0.75f + Mathf.Sin((u * 30 + grain * 8)) * 0.06f + Hash(plank, 0, 6) * 0.12f;
            return new Color(k, k * 0.95f, k * 0.9f);
        });

        /// <summary>Fine woven cloth: subtle, for suits and coats.</summary>
        public static Texture2D Cloth => Make("cloth", 128, (x, y, r) =>
        {
            float w = ((x + y) % 4 < 2 ? 1f : 0.96f) * (0.97f + Hash(x, y, 71) * 0.05f);
            float n = 0.95f + Fbm(x / 128f, y / 128f, 8, 72, 2) * 0.1f;
            return new Color(w * n, w * n, w * n);
        });

        /// <summary>Suit cloth with fine pale pinstripes (tint it with the suit colour, a little over 1).</summary>
        public static Texture2D Pinstripe => Make("pinstripe", 128, (x, y, r) =>
        {
            float w = (0.78f + Hash(x, y, 81) * 0.04f) * ((x + y) % 4 < 2 ? 1f : 0.97f);
            if (x % 16 == 0) w = 1f;
            return new Color(w, w, w);
        });

        /// <summary>Cable-knit jumper: vertical twisted cables.</summary>
        public static Texture2D Knit => Make("knit", 128, (x, y, r) =>
        {
            float u = x / 128f, v = y / 128f;
            float cable = Mathf.Abs(Mathf.Sin((u * 6 + Mathf.Sin(v * Mathf.PI * 8) * 0.12f) * Mathf.PI));
            float rib = (x % 4 < 2) ? 1f : 0.93f;
            float k = (0.8f + cable * 0.2f) * rib;
            return new Color(k, k, k);
        });

        /// <summary>Fair Isle knit: cream ground with bands of small red, green and brown motifs (Jim's tank top).</summary>
        public static Texture2D FairIsle => Make("fairisle", 128, (x, y, r) =>
        {
            var cream = new Color(0.9f, 0.86f, 0.78f);
            var red = new Color(0.5f, 0.16f, 0.16f);
            var green = new Color(0.3f, 0.42f, 0.32f);
            var brown = new Color(0.4f, 0.28f, 0.2f);
            int band = (y / 16) % 4, yy = y % 16, xx = x % 16;
            Color ink = band == 0 ? red : band == 1 ? green : band == 2 ? brown : red;
            bool motif;
            if (yy < 2 || yy > 13) motif = (x / 2) % 2 == 0;                          // speckled border rows
            else
            {
                int dx = Mathf.Abs(xx - 8), dy = Mathf.Abs(yy - 8);
                motif = band % 2 == 0 ? dx + dy == 5 || (dx < 2 && dy < 2)             // diamonds with a dot
                                      : (dx == dy && dx < 6) || dy == 0 && dx < 6;      // stars
            }
            var c = motif ? ink : cream;
            float st = (x % 2 == 0 ? 1f : 0.94f) * ((y % 2 == 0) ? 1f : 0.97f);      // stitches
            return c * st;
        });

        /// <summary>Brocade: dusky pink with dark scrolling leaves (Shax's scarf).</summary>
        public static Texture2D Brocade => Make("brocade", 128, (x, y, r) =>
        {
            var ground = new Color(0.62f, 0.38f, 0.42f);
            var dark = new Color(0.18f, 0.1f, 0.14f);
            float u = x / 128f * Mathf.PI * 2f, v = y / 128f * Mathf.PI * 2f;
            float leaf = Mathf.Sin(u * 3f + Mathf.Sin(v * 2f) * 1.5f) * Mathf.Sin(v * 3f + Mathf.Cos(u * 2f) * 1.5f);
            float vein = Mathf.Abs(Mathf.Sin(u * 6f + v * 6f));
            float d = Mathf.SmoothStep(0.35f, 0.55f, Mathf.Abs(leaf)) * (0.7f + 0.3f * vein);
            return Color.Lerp(ground, dark, d * 0.85f);
        });

        /// <summary>A tartan sett from a base colour and two stripe colours.</summary>
        public static Texture2D Tartan(Color basec, Color a, Color b) => Make($"tartan{basec}{a}{b}", 128, (x, y, r) =>
        {
            Color Band(int p)
            {
                int m = p % 32;
                if (m < 3) return b;
                if (m >= 8 && m < 14) return a;
                if (m == 20 || m == 21) return b * 0.9f;
                return basec;
            }
            var cx = Band(x); var cy = Band(y);
            bool twill = ((x + y) % 4) < 2;
            var c = twill ? Color.Lerp(cx, cy, 0.35f) : Color.Lerp(cy, cx, 0.35f);
            return c;
        });

        /// <summary>Snakeskin scales.</summary>
        public static Texture2D Scales => Make("scales", 128, (x, y, r) =>
        {
            float u = x / 128f * 12, v = y / 128f * 16;
            float row = Mathf.Floor(v);
            float fu = (u + (row % 2) * 0.5f) % 1f, fv = v - row;
            float d = Mathf.Sqrt((fu - 0.5f) * (fu - 0.5f) + fv * fv * 0.5f);
            float k = d > 0.48f ? 0.55f : 0.8f + (0.48f - d) * 0.5f;
            return new Color(k, k, k);
        });

        /// <summary>Vertical gradient for the night sky backdrop and fog cards (white at the bottom, clear at the top).</summary>
        public static Texture2D Fade => Make("fade", 64, (x, y, r) => new Color(1, 1, 1, Mathf.Pow(1f - y / 63f, 1.5f)), true);
    }
}
