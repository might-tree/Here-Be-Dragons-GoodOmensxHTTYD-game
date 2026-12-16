using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GoodOmens
{
    /// <summary>
    /// Material cache. The base materials live in Resources/GoodOmens (created by "Good Omens > Set Up Project")
    /// so their shaders are included in builds; if they are missing we fall back to Shader.Find.
    /// </summary>
    public static class Mats
    {
        public const string LitShader = "Universal Render Pipeline/Lit";
        public const string UnlitShader = "Universal Render Pipeline/Unlit";
        public const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
        public const string SkyShader = "Skybox/Procedural";
        public const string TextShader = "GoodOmens/WorldText";

        static Material lit, litEmissive, litNormal, glow, particleAdd, particleAlpha, lineAdd, sky, worldText;
        static Material particleAddInst, particleAlphaInst;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<Font, Material> textMats = new Dictionary<Font, Material>();
        static Texture2D dot;

        enum Blend { Opaque, Additive, Alpha }

        static Material Base(ref Material slot, string name, string shader, Blend blend)
        {
            if (slot != null) return slot;
            slot = Resources.Load<Material>("GoodOmens/" + name);
            if (slot == null)
            {
                var sh = Shader.Find(shader);
                if (sh == null) sh = Shader.Find(UnlitShader);
                slot = new Material(sh) { name = name };
                if (blend != Blend.Opaque) MakeTransparent(slot, blend == Blend.Additive);
            }
            return slot;
        }

        /// <summary>Switches a URP (Lit/Unlit/Particles) material to transparent, additive or alpha-blended.</summary>
        public static void MakeTransparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        public static Material Lit(Color c, float smooth = 0.2f, float metal = 0f) => Get(c, smooth, metal, Color.black);

        public static Material Emissive(Color c, Color emission, float smooth = 0.3f) => Get(c, smooth, 0f, emission);

        static Material Get(Color c, float s, float m, Color e)
        {
            string key = $"L{c.r:F3},{c.g:F3},{c.b:F3}|{s:F2}|{m:F2}|{e.r:F2},{e.g:F2},{e.b:F2}";
            if (cache.TryGetValue(key, out var mat) && mat != null) return mat;
            bool em = e.maxColorComponent > 0.001f;
            mat = new Material(em ? Base(ref litEmissive, "BaseLitEmissive", LitShader, Blend.Opaque)
                                  : Base(ref lit, "BaseLit", LitShader, Blend.Opaque));
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Smoothness", s);
            mat.SetFloat("_Metallic", m);
            if (em)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", e);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            cache[key] = mat;
            return mat;
        }

        /// <summary>Lit material with a generated fabric/skin/hair texture and normal map, tinted by `c`.</summary>
        public static Material Textured(Color c, float smooth, ProcTex.Kind kind, float tiling, float bump = 1f, float metal = 0f)
        {
            string key = $"P{kind}{c.r:F3},{c.g:F3},{c.b:F3}|{smooth:F2}|{metal:F2}|{tiling:F1}|{bump:F2}";
            if (cache.TryGetValue(key, out var mat) && mat != null) return mat;
            mat = new Material(Base(ref litNormal, "BaseLitNormal", LitShader, Blend.Opaque));
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", metal);
            mat.SetTexture("_BaseMap", ProcTex.Albedo(kind));
            mat.SetTextureScale("_BaseMap", Vector2.one * tiling);
            var nm = ProcTex.Normal(kind == ProcTex.Kind.Tartan ? ProcTex.Kind.Wool : kind);
            mat.SetTexture("_BumpMap", nm);
            mat.SetTextureScale("_BumpMap", Vector2.one * tiling);
            mat.SetFloat("_BumpScale", bump);
            mat.EnableKeyword("_NORMALMAP");
            cache[key] = mat;
            return mat;
        }

        /// <summary>Lit material with a (procedural) texture, tiled `tiling` times across each face.</summary>
        public static Material Tex(Texture2D tex, Color tint, float smooth = 0.2f, Vector2 tiling = default, float metal = 0f)
        {
            if (tiling == default) tiling = Vector2.one;
            string key = $"T{tex.GetHashCode()}|{tint.r:F3},{tint.g:F3},{tint.b:F3}|{smooth:F2}|{metal:F2}|{tiling.x:F2},{tiling.y:F2}";
            if (cache.TryGetValue(key, out var mat) && mat != null) return mat;
            mat = new Material(Base(ref lit, "BaseLit", LitShader, Blend.Opaque));
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", metal);
            cache[key] = mat;
            return mat;
        }

        /// <summary>Alpha-blended, unlit, vertex-coloured (the angels' gaze cones). Tint sets colour and strength.</summary>
        public static Material VertexAlpha(Color tint)
        {
            string key = $"V{tint.r:F2},{tint.g:F2},{tint.b:F2},{tint.a:F2}";
            if (cache.TryGetValue(key, out var mat) && mat != null) return mat;
            mat = new Material(Base(ref particleAlpha, "ParticleAlpha", ParticleShader, Blend.Alpha));
            mat.SetColor("_BaseColor", tint);
            cache[key] = mat;
            return mat;
        }

        /// <summary>Unlit additive glow (light beams, goal rings). Colour can be HDR; alpha sets the strength.</summary>
        public static Material Glow(Color c)
        {
            string key = $"G{c.r:F2},{c.g:F2},{c.b:F2},{c.a:F2}";
            if (cache.TryGetValue(key, out var mat) && mat != null) return mat;
            mat = new Material(Base(ref glow, "Glow", UnlitShader, Blend.Additive));
            mat.SetColor("_BaseColor", c);
            cache[key] = mat;
            return mat;
        }

        public static Material ParticleAdd
        {
            get
            {
                if (particleAddInst == null)
                {
                    particleAddInst = new Material(Base(ref particleAdd, "ParticleAdd", ParticleShader, Blend.Additive));
                    particleAddInst.SetTexture("_BaseMap", Dot);
                }
                return particleAddInst;
            }
        }

        public static Material ParticleAlpha
        {
            get
            {
                if (particleAlphaInst == null)
                {
                    particleAlphaInst = new Material(Base(ref particleAlpha, "ParticleAlpha", ParticleShader, Blend.Alpha));
                    particleAlphaInst.SetTexture("_BaseMap", Dot);
                }
                return particleAlphaInst;
            }
        }

        /// <summary>Additive, untextured, uses vertex colour: for LineRenderers.</summary>
        public static Material LineAdd => Base(ref lineAdd, "LineAdd", ParticleShader, Blend.Additive);

        public static Material NewSky() => new Material(Base(ref sky, "Sky", SkyShader, Blend.Opaque));

        /// <summary>Depth-tested material for TextMesh labels (the built-in font material draws through walls).</summary>
        public static Material WorldText(Font font)
        {
            if (textMats.TryGetValue(font, out var m) && m != null) return m;
            var b = Base(ref worldText, "WorldText", TextShader, Blend.Opaque);
            if (b.shader == null || b.shader.name != TextShader) return font.material;
            m = new Material(b) { mainTexture = font.material.mainTexture };
            textMats[font] = m;
            Font.textureRebuilt += f => { if (f == font && m != null) m.mainTexture = f.material.mainTexture; };
            return m;
        }

        static Texture2D Dot
        {
            get
            {
                if (dot != null) return dot;
                const int n = 64;
                dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftDot" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color(1f, 1f, 1f, a * a);
                }
                dot.SetPixels(px);
                dot.Apply();
                return dot;
            }
        }
    }
}
