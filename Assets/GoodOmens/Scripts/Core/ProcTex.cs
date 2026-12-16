using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>
    /// Tileable textures generated in code: fabric weaves, leather, grime, hair strands, skin, snakeskin and
    /// tartan. Each has a colour map (tinted by the material colour) and a matching normal map.
    /// </summary>
    public static class ProcTex
    {
        public enum Kind { Wool, Cotton, Leather, Grime, Hair, Skin, Snake, Tartan, Denim, Hide }

        const int N = 128;
        static readonly Dictionary<Kind, Texture2D> albedo = new Dictionary<Kind, Texture2D>();
        static readonly Dictionary<Kind, Texture2D> normal = new Dictionary<Kind, Texture2D>();

        public static Texture2D Albedo(Kind k)
        {
            if (!albedo.TryGetValue(k, out var t) || t == null) Make(k);
            return albedo[k];
        }

        public static Texture2D Normal(Kind k)
        {
            if (!normal.TryGetValue(k, out var t) || t == null) Make(k);
            return normal[k];
        }

        // ------------------------------------------------------------------ noise
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>Tileable value noise with `period` cells across the texture.</summary>
        static float Noise(float x, float y, int period, int seed)
        {
            float fx = x / N * period, fy = y / N * period;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            int Wrap(int v) => ((v % period) + period) % period;
            float a = Hash(Wrap(x0), Wrap(y0), seed), b = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float c = Hash(Wrap(x0), Wrap(y0 + 1), seed), d = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        static float Fbm(float x, float y, int period, int seed, int octaves = 3)
        {
            float v = 0, amp = 0.5f, sum = 0;
            for (int o = 0; o < octaves; o++)
            {
                v += Noise(x, y, period << o, seed + o * 17) * amp;
                sum += amp;
                amp *= 0.5f;
            }
            return v / sum;
        }

        // ------------------------------------------------------------------ generators
        static void Make(Kind k)
        {
            var col = new Color[N * N];
            var h = new float[N * N];
            bool tinted = k != Kind.Snake && k != Kind.Tartan;
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int i = y * N + x;
                float v = 1f, ht = 0f;
                Color c = Color.white;
                switch (k)
                {
                    case Kind.Wool:
                    {
                        float twill = Mathf.Sin((x + y) * Mathf.PI * 2f / 4f) * 0.5f + 0.5f;
                        float fuzz = Fbm(x, y, 32, 1);
                        v = 0.86f + 0.08f * twill + 0.08f * fuzz;
                        ht = twill * 0.5f + fuzz * 0.5f;
                        break;
                    }
                    case Kind.Cotton:
                    {
                        float weave = (Mathf.Sin(x * Mathf.PI) * Mathf.Sin(y * Mathf.PI)) * 0.5f + 0.5f;
                        float n = Noise(x, y, 16, 2);
                        v = 0.92f + 0.05f * weave + 0.04f * n;
                        ht = weave * 0.6f + n * 0.2f;
                        break;
                    }
                    case Kind.Denim:
                    {
                        float twill = Mathf.Sin((x * 2 + y) * Mathf.PI * 2f / 6f) * 0.5f + 0.5f;
                        float fade = Fbm(x, y, 8, 3);
                        v = 0.78f + 0.14f * twill + 0.15f * fade;
                        ht = twill;
                        break;
                    }
                    case Kind.Leather:
                    {
                        float n = Fbm(x, y, 8, 4, 4);
                        float crease = 1f - Mathf.Abs(Noise(x, y, 16, 5) - 0.5f) * 2f;
                        crease = Mathf.Pow(crease, 8f);
                        v = 0.8f + 0.25f * n - 0.15f * crease;
                        ht = n * 0.6f - crease * 0.6f;
                        break;
                    }
                    case Kind.Grime:
                    {
                        float twill = Mathf.Sin((x + y) * Mathf.PI * 2f / 4f) * 0.5f + 0.5f;
                        float blot = Fbm(x, y, 4, 6, 4);
                        float stain = Mathf.SmoothStep(0.45f, 0.75f, blot);
                        v = (0.9f + 0.06f * twill) * (1f - 0.45f * stain) + 0.06f * Noise(x, y, 64, 7);
                        ht = twill * 0.4f + Noise(x, y, 32, 8) * 0.6f;
                        break;
                    }
                    case Kind.Hair:
                    {
                        // strands run along V (the long way on spheres and capsules)
                        float strands = Fbm(x * 1f, y * 0.06f, 64, 9, 2);
                        float clumps = Noise(x, y * 0.1f, 8, 10);
                        v = 0.62f + 0.3f * strands + 0.15f * clumps;
                        ht = strands;
                        break;
                    }
                    case Kind.Skin:
                    {
                        float n = Fbm(x, y, 16, 11, 3);
                        float pores = Noise(x, y, 64, 12);
                        v = 0.95f + 0.05f * n;
                        ht = pores * 0.5f + n * 0.5f;
                        break;
                    }
                    case Kind.Snake:
                    {
                        const int cell = 16;
                        int row = y / cell;
                        float u = ((x + (row % 2) * cell / 2) % cell) / (float)cell - 0.5f;
                        float w = (y % cell) / (float)cell - 0.5f;
                        float d = Mathf.Abs(u) + Mathf.Abs(w);          // diamond scales
                        float dome = Mathf.Clamp01(1f - d * 2f);
                        float band = Fbm(x, y, 4, 13, 3);
                        float patch = Mathf.SmoothStep(0.5f, 0.62f, band);
                        float g = Mathf.Lerp(0.07f, 0.2f, dome) + patch * 0.16f * dome;
                        c = new Color(g, g * 0.98f, g * 0.95f);
                        if (d > 0.44f) c *= 0.4f;                         // dark gaps between scales
                        ht = dome;
                        break;
                    }
                    case Kind.Hide:
                    {
                        // dragon hide: small, rounded, overlapping scales with a soft mottle, tinted by the material
                        const int cell = 8;
                        int row = y / cell;
                        float u = ((x + (row % 2) * cell / 2) % cell) / (float)cell - 0.5f;
                        float w = (y % cell) / (float)cell - 0.5f;
                        float dome = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + w * w * 1.4f) * 1.6f);
                        float mottle = Fbm(x, y, 8, 14, 3);
                        v = 0.8f + 0.12f * dome + 0.12f * mottle;
                        ht = dome * 0.8f + mottle * 0.2f;
                        break;
                    }
                    case Kind.Tartan:
                    {
                        c = TartanAt(x, y);
                        ht = Mathf.Sin((x + y) * Mathf.PI * 2f / 4f) * 0.5f + 0.5f;
                        break;
                    }
                }
                if (tinted) c = new Color(v, v, v, 1f);
                c.a = 1f;
                col[i] = c;
                h[i] = ht;
            }

            var a = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = k + "Albedo", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            a.SetPixels(col);
            a.Apply(true);
            albedo[k] = a;

            float strength = k == Kind.Snake ? 6f : k == Kind.Hide ? 3f : k == Kind.Leather ? 3f : k == Kind.Hair ? 2.5f : k == Kind.Skin ? 1.2f : 2f;
            var nm = new Color[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float l = h[y * N + (x + N - 1) % N], r = h[y * N + (x + 1) % N];
                float d = h[((y + N - 1) % N) * N + x], u = h[((y + 1) % N) * N + x];
                var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                nm[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            var nt = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = k + "Normal", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            nt.SetPixels(nm);
            nt.Apply(true);
            normal[k] = nt;
        }

        // A light-tan tartan with brown, blue, red and white lines, like Aziraphale's bow tie.
        static readonly (Color c, int w)[] Sett =
        {
            (Shapes.C(196, 170, 120), 12), (Shapes.C(110, 74, 44), 6), (Shapes.C(196, 170, 120), 4), (Shapes.C(70, 92, 130), 4),
            (Shapes.C(196, 170, 120), 12), (Shapes.C(150, 40, 40), 2), (Shapes.C(196, 170, 120), 8), (Shapes.C(110, 74, 44), 6),
            (Shapes.C(196, 170, 120), 6), (Shapes.C(240, 236, 220), 2), (Shapes.C(196, 170, 120), 2),
        };

        static Color Band(int p)
        {
            p %= 64;
            foreach (var (c, w) in Sett)
            {
                if (p < w) return c;
                p -= w;
            }
            return Sett[0].c;
        }

        static Color TartanAt(int x, int y)
        {
            Color cx = Band(x / 2), cy = Band(y / 2);
            bool warp = ((x + y) % 4) < 2;    // 2/2 twill
            return Color.Lerp(warp ? cx : cy, (cx + cy) * 0.5f, 0.35f);
        }
    }
}
