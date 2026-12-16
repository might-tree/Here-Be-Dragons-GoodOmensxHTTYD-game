using UnityEngine;
using UnityEngine.Rendering;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>
    /// The new settings: Berk's village, the woods, the Kill Ring, the nest, the Hidden World and Drago's harbour,
    /// with their props, backdrops, pickups and the giant dragons that loom behind two of the levels.
    /// </summary>
    public static partial class World3D
    {
        static Material Scaled(Texture2D tex, Color c, float smooth, float tile) => Mats.Tex(tex, c, smooth, new Vector2(tile, tile));

        static Light PointLight(Transform parent, Vector3 local, Color c, float range, float intensity, bool flicker = false)
        {
            var lgo = new GameObject("Light");
            lgo.transform.SetParent(parent, false);
            lgo.transform.localPosition = local;
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
            if (flicker) lgo.AddComponent<Flicker>().baseIntensity = intensity;
            return l;
        }

        // ------------------------------------------------------------------ grounds
        /// <summary>Builds the ground for the new settings; false for the ones World3D already knows.</summary>
        static bool ExtraGround(Level L, Transform root)
        {
            Material baseM;
            switch (L.ground)
            {
                case "village": baseM = Scaled(Tex.Grass, C(86, 104, 62), 0.06f, 40); break;
                case "forest": baseM = Scaled(Tex.Grass, C(58, 76, 46), 0.05f, 40); break;
                case "arena": baseM = Scaled(Tex.Paving, C(130, 124, 114), 0.15f, 50); break;
                case "volcano": baseM = Scaled(Tex.Rock, C(58, 50, 48), 0.1f, 30); break;
                case "cavern": baseM = Scaled(Tex.Rock, C(62, 60, 80), 0.2f, 30); break;
                case "harbour": baseM = Mats.Tex(Tex.Wood, C(128, 98, 70), 0.2f, new Vector2(4, 60)); break;
                default: return false;
            }
            var g = Part(root, Cube, V(MapW * 0.5f, -0.5f, MapD * 0.5f), V(240, 1, 240), baseM, name: "Ground");
            g.AddComponent<BoxCollider>();
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            switch (L.ground)
            {
                case "village":
                {
                    // muddy paths between the halls, scattered stones and tufts
                    var mud = Scaled(Tex.Sand, C(110, 88, 64), 0.15f, 6);
                    NoShadow(Part(root, Cube, V(MapW * 0.5f, 0.006f, 4.5f), V(70, 0.02f, 3.2f), mud, name: "Track"));
                    NoShadow(Part(root, Cube, W(640, 420) + V(0, 0.007f, 0), V(3f, 0.02f, 14f), mud, V(0, 8, 0), "Path"));
                    var tuft = Mats.Lit(C(70, 92, 50), 0.05f);
                    for (int i = 0; i < 80; i++)
                        NoShadow(Part(root, Sphere, V(Rf(-8, 48), 0.03f, Rf(-6, 24)), V(Rf(0.3f, 0.9f), 0.14f, Rf(0.3f, 0.9f)), tuft, name: "Tuft"));
                    var stone = Scaled(Tex.Rock, C(130, 128, 120), 0.1f, 1);
                    for (int i = 0; i < 24; i++)
                        Part(root, Sphere, V(Rf(-6, 46), 0.05f, Rf(-4, 22)), V(Rf(0.2f, 0.5f), Rf(0.12f, 0.25f), Rf(0.2f, 0.4f)), stone, name: "Stone");
                    break;
                }
                case "forest":
                {
                    var needles = Mats.Lit(C(96, 70, 44), 0.05f);
                    for (int i = 0; i < 40; i++)
                        NoShadow(Part(root, Cylinder, V(Rf(-6, 46), 0.008f, Rf(-4, 22)), V(Rf(1.2f, 3f), 0.004f, Rf(1.2f, 3f)), needles, name: "Needles"));
                    var fern = Mats.Lit(C(66, 104, 52), 0.1f);
                    for (int i = 0; i < 70; i++)
                    {
                        var f = Pivot(root, V(Rf(-6, 46), 0, Rf(-4, 22)), "Fern");
                        for (int k = 0; k < 5; k++)
                            Part(f, Cube, V(0, 0.18f, 0), V(0.12f, 0.02f, 0.7f), fern, V(-25, k * 72f, 0), "Frond");
                    }
                    var moss = Scaled(Tex.Rock, C(100, 110, 96), 0.1f, 1);
                    for (int i = 0; i < 20; i++)
                        Part(root, Sphere, V(Rf(-6, 46), 0.05f, Rf(-4, 22)), V(Rf(0.3f, 0.6f), Rf(0.15f, 0.3f), Rf(0.3f, 0.5f)), moss, name: "Stone");
                    break;
                }
                case "arena":
                {
                    // flagstones in rings, scorch marks, a drain in the middle, gouges from claws
                    var ring = Scaled(Tex.Stone, C(110, 106, 98), 0.15f, 8);
                    NoShadow(MeshPart(root, Torus(9f, 0.25f, 48, 6), W(640, 470) + V(0, 0.01f, 0), new Vector3(1f, 0.02f, 0.6f), ring, name: "Ring"));
                    NoShadow(Part(root, Cylinder, W(640, 470) + V(0, 0.012f, 0), V(1.6f, 0.004f, 1.6f), Mats.Lit(C(40, 40, 42), 0.5f, 0.6f), name: "Drain"));
                    var scorch = Mats.Lit(C(36, 32, 30), 0.05f);
                    for (int i = 0; i < 10; i++)
                        NoShadow(Part(root, Cylinder, V(Rf(2, 38), 0.01f, Rf(1, 15)), V(Rf(1.5f, 3f), 0.004f, Rf(1.5f, 3f)), scorch, name: "Scorch"));
                    var gouge = Mats.Lit(C(80, 76, 70), 0.1f);
                    for (int i = 0; i < 14; i++)
                    {
                        var p = V(Rf(3, 37), 0.011f, Rf(1, 15));
                        float a = Rf(0, 180);
                        for (int k = 0; k < 3; k++)
                            NoShadow(Part(root, Cube, p + Quaternion.Euler(0, a, 0) * V(k * 0.25f, 0, 0), V(0.06f, 0.006f, Rf(1f, 1.6f)), gouge, V(0, a, 0), "Gouge"));
                    }
                    break;
                }
                case "volcano":
                {
                    // ash, glowing cracks, steaming vents
                    var crack = Mats.Emissive(C(255, 110, 30), new Color(3f, 0.9f, 0.15f));
                    for (int i = 0; i < 26; i++)
                    {
                        var p = V(Rf(-4, 44), 0.012f, Rf(-2, 20));
                        float a = Rf(0, 180);
                        NoShadow(Part(root, Cube, p, V(0.08f, 0.01f, Rf(1.5f, 4f)), crack, V(0, a, 0), "Crack"));
                        NoShadow(Part(root, Cube, p + Quaternion.Euler(0, a, 0) * V(0, 0, 1f), V(0.06f, 0.01f, Rf(0.8f, 2f)), crack, V(0, a + Rf(-50, 50), 0), "Crack"));
                    }
                    var ash = Mats.Lit(C(80, 74, 70), 0.05f);
                    for (int i = 0; i < 30; i++)
                        NoShadow(Part(root, Sphere, V(Rf(-6, 46), -0.05f, Rf(-4, 22)), V(Rf(1, 3), 0.25f, Rf(1, 3)), ash, name: "Ash"));
                    for (int i = 0; i < 5; i++) Fx.Smoke(root, V(Rf(2, 38), 0.2f, Rf(2, 16)), V(0.6f, 0.2f, 0.6f), 3f);
                    break;
                }
                case "cavern":
                {
                    // glowing moss and little mushrooms on dark stone, a stream of pale light running through
                    var glowMoss = new[] { Mats.Emissive(C(60, 180, 160), new Color(0.15f, 0.7f, 0.6f)), Mats.Emissive(C(140, 90, 200), new Color(0.5f, 0.25f, 0.8f)) };
                    for (int i = 0; i < 70; i++)
                        NoShadow(Part(root, Sphere, V(Rf(-6, 46), 0.02f, Rf(-4, 22)), V(Rf(0.3f, 1.2f), 0.1f, Rf(0.3f, 1.2f)), glowMoss[i % 2], name: "GlowMoss"));
                    var stem = Mats.Lit(C(200, 200, 190), 0.3f);
                    var cap = Mats.Emissive(C(120, 200, 255), new Color(0.4f, 0.9f, 1.4f));
                    for (int i = 0; i < 30; i++)
                    {
                        var p = V(Rf(-4, 44), 0, Rf(-2, 20));
                        float h = Rf(0.15f, 0.4f);
                        Part(root, Cylinder, p + V(0, h * 0.5f, 0), V(0.05f, h * 0.5f, 0.05f), stem, name: "Stem");
                        NoShadow(Part(root, Sphere, p + V(0, h, 0), V(0.22f, 0.1f, 0.22f), cap, name: "Cap"));
                    }
                    var stream = Mats.Emissive(C(70, 140, 200), new Color(0.2f, 0.5f, 0.9f));
                    NoShadow(Part(root, Cube, V(MapW * 0.5f, 0.006f, 2f), V(70, 0.01f, 1.2f), stream, V(0, 3, 0), "Stream"));
                    break;
                }
                case "harbour":
                {
                    // the dock's edge at the back, mooring posts, coiled ropes, nets
                    var post = Mats.Tex(Tex.Wood, C(80, 60, 44), 0.2f, new Vector2(1, 3));
                    for (int i = 0; i < 14; i++)
                        Part(root, Cylinder, V(-6 + i * 4f, 0.6f, -0.6f), V(0.3f, 0.6f, 0.3f), post, name: "Bollard");
                    var rope = Mats.Lit(C(170, 140, 90), 0.1f);
                    for (int i = 0; i < 10; i++)
                        NoShadow(MeshPart(root, Torus(0.35f, 0.07f, 20, 6), V(Rf(1, 39), 0.07f, Rf(1, 15)), Vector3.one, rope, name: "Rope"));
                    var net = Mats.Lit(C(90, 100, 90), 0.05f);
                    for (int i = 0; i < 6; i++)
                        NoShadow(Part(root, Cube, V(Rf(1, 39), 0.02f, Rf(1, 15)), V(Rf(1.4f, 2.4f), 0.02f, Rf(1f, 1.8f)), net, V(0, Rf(0, 180), 0), "Net"));
                    var gap = Mats.Lit(C(40, 30, 24), 0.1f);
                    for (float z = 0.5f; z < MapD + 2; z += 1.2f)
                        NoShadow(Part(root, Cube, V(MapW * 0.5f, 0.005f, z), V(120, 0.004f, 0.04f), gap, name: "PlankGap"));
                    break;
                }
            }
            return true;
        }

        // ------------------------------------------------------------------ obstacles
        static bool ExtraObstacle(Level L, Obstacle o, Transform root)
        {
            switch (o.kind)
            {
                case "longhouse": Longhouse(o, root); return true;
                case "hut": Hut(o, root); return true;
                case "gate": Gate(o, root); return true;
                case "ship": ShipHull(o, root); return true;
                case "pine": Pine(root, W(o.x, o.y), true, 1f); return true;
                case "boulder": Boulder(root, W(o.x, o.y), o.s, Col(o.color), true); return true;
                case "crystal": CrystalCluster(root, W(o.x, o.y), o.s, Col(o.color), true); return true;
                case "firepit": Firepit(root, W(o.x, o.y)); return true;
                case "lava": LavaPool(o, root); return true;
                case "fence": Palisade(o, root); return true;
                case "catapult": Catapult(root, W(o.x, o.y)); return true;
                case "barrel": Barrel(root, W(o.x, o.y)); return true;
                case "shieldrack": ShieldRack(root, W(o.x, o.y)); return true;
                case "pillar": Pillar(root, W(o.x, o.y)); return true;
            }
            return false;
        }

        static void Longhouse(Obstacle o, Transform root)
        {
            // a Norse longhouse: timber walls, a steep turf roof with crossed gable boards, a carved doorway
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 7f), h = 4.2f;
            var g = Group(root, o.label, V(left + w * 0.5f, 0, front));
            var timber = Mats.Tex(Tex.Wood, C(120, 88, 60), 0.15f, new Vector2(w / 1.2f, 2));
            var dark = Mats.Tex(Tex.Wood, C(74, 54, 38), 0.2f, new Vector2(1, 2));
            var turf = Scaled(Tex.Grass, Col(o.roof), 0.05f, 4);
            Part(g, Cube, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth), timber, name: "Walls");
            MeshPart(g, Prism, V(0, h, depth * 0.5f), V(w + 1.2f, 4.6f, depth + 1.2f), turf, name: "Roof");
            for (int s = -1; s <= 1; s += 2)
            {
                Part(g, Cube, V(s * w * 0.25f, h + 2.2f, -0.6f), V(0.25f, 5.4f, 0.15f), dark, V(0, 0, s * -48f), "GableBoard");
                Part(g, Cube, V(s * 0.55f, h + 4.8f, -0.6f), V(0.2f, 1.2f, 0.15f), dark, V(0, 0, s * 30f), "Finial");
            }
            for (float x = -w * 0.5f + 0.6f; x < w * 0.5f; x += 1.6f)
                Part(g, Cube, V(x, h * 0.5f, -0.05f), V(0.3f, h, 0.15f), dark, name: "Post");
            Part(g, Cube, V(0, 1.3f, -0.12f), V(1.6f, 2.6f, 0.1f), dark, name: "Door");
            Part(g, Cube, V(0, 2.75f, -0.18f), V(2.2f, 0.35f, 0.15f), dark, name: "Lintel");
            for (int s = -1; s <= 1; s += 2)
            {
                // round shields hung on the wall
                Color[] shieldCols = { C(170, 50, 40), C(60, 90, 140), C(200, 170, 70), C(70, 110, 60) };
                for (int k = 0; k < 2; k++)
                {
                    float x = s * (2.2f + k * 1.6f);
                    if (Mathf.Abs(x) > w * 0.5f - 0.6f) continue;
                    Part(g, Cylinder, V(x, 2.2f, -0.12f), V(0.9f, 0.04f, 0.9f), Mats.Lit(shieldCols[R.Next(shieldCols.Length)], 0.3f), V(90, 0, 0), "Shield");
                    Part(g, Sphere, V(x, 2.2f, -0.18f), V(0.2f, 0.2f, 0.12f), Mats.Lit(C(160, 160, 160), 0.7f, 0.8f), name: "Boss");
                }
            }
            if (!string.IsNullOrEmpty(o.label)) Text3D(g, o.label, V(0, 3.4f, -0.3f), 0.36f, C(236, 214, 170));
            var glow = night ? Mats.Emissive(C(255, 170, 80), new Color(2.4f, 1.1f, 0.35f)) : Mats.Lit(C(40, 30, 24), 0.2f);
            foreach (float x in new[] { -w * 0.3f, w * 0.3f })
                Part(g, Cube, V(x, 2.4f, -0.1f), V(0.6f, 0.5f, 0.05f), glow, name: "Window");
            if (night) PointLight(g, V(0, 2f, -1.6f), new Color(1f, 0.7f, 0.4f), 8f, 2.5f, true);
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void Hut(Obstacle o, Transform root)
        {
            // a smaller timber hall; the forge has an open front, a glowing hearth, an anvil and a chimney with sparks
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 6f), h = 3.6f;
            var g = Group(root, o.label, V(left + w * 0.5f, 0, front));
            var timber = Mats.Tex(Tex.Wood, Col(o.wall), 0.15f, new Vector2(w / 1.2f, 2));
            var dark = Mats.Tex(Tex.Wood, C(70, 52, 38), 0.2f, new Vector2(1, 2));
            var thatch = Scaled(Tex.Grass, C(150, 126, 70), 0.05f, 4);
            Part(g, Cube, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth), timber, name: "Walls");
            MeshPart(g, Prism, V(0, h, depth * 0.5f), V(w + 1f, 3.6f, depth + 1f), thatch, name: "Roof");
            bool forge = o.marquee;
            if (forge)
            {
                var stone = Scaled(Tex.Stone, C(110, 104, 96), 0.1f, 2);
                Part(g, Cube, V(w * 0.3f, h + 2.4f, depth * 0.4f), V(1.4f, 4.8f, 1.4f), stone, name: "Chimney");
                Fx.Smoke(g, g.position + V(w * 0.3f, h + 5f, depth * 0.4f), V(0.6f, 0.2f, 0.6f), 6f);
                Part(g, Cube, V(0, 1.4f, -0.05f), V(w * 0.55f, 2.8f, 0.1f), Mats.Lit(C(30, 22, 18), 0.1f), name: "Opening");
                var hearth = Mats.Emissive(C(255, 120, 40), new Color(4f, 1.4f, 0.3f));
                Part(g, Cube, V(-w * 0.12f, 0.5f, -0.3f), V(1.4f, 1f, 0.9f), stone, name: "Hearth");
                NoShadow(Part(g, Cube, V(-w * 0.12f, 1.02f, -0.3f), V(1.1f, 0.05f, 0.7f), hearth, name: "Coals"));
                Fx.Fire(g, g.position + V(-w * 0.12f, 1.2f, -0.3f), V(0.8f, 0.2f, 0.5f), 30f);
                PointLight(g, V(-w * 0.12f, 1.6f, -1.2f), new Color(1f, 0.55f, 0.2f), 9f, 4f, true);
                var iron = Mats.Lit(C(50, 50, 54), 0.6f, 0.8f);
                Part(g, Cube, V(w * 0.15f, 0.45f, -0.6f), V(0.5f, 0.9f, 0.4f), dark, name: "Block");
                Part(g, Cube, V(w * 0.15f, 1.0f, -0.6f), V(0.9f, 0.22f, 0.35f), iron, name: "Anvil");
                for (int k = 0; k < 5; k++)
                    Part(g, Cube, V(-w * 0.38f + k * 0.35f, 2.2f, -0.12f), V(0.08f, 0.8f, 0.05f), iron, V(0, 0, Rf(-10, 10)), "Tool");
            }
            else
            {
                Part(g, Cube, V(0, 1.2f, -0.1f), V(1.3f, 2.4f, 0.1f), dark, name: "Door");
            }
            for (float x = -w * 0.5f + 0.4f; x < w * 0.5f; x += 1.8f)
                Part(g, Cube, V(x, h * 0.5f, -0.05f), V(0.25f, h, 0.15f), dark, name: "Post");
            if (!string.IsNullOrEmpty(o.label))
            {
                Part(g, Cube, V(0, 3.15f, -0.2f), V(Mathf.Min(w - 0.4f, o.label.Length * 0.25f + 0.6f), 0.5f, 0.1f), dark, name: "Sign");
                Text3D(g, o.label, V(0, 3.15f, -0.27f), 0.32f, C(240, 220, 170));
            }
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void Gate(Obstacle o, Transform root)
        {
            // stone wall with a big iron grille (the Kill Ring's cells), or a carved archway of glowing crystal
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 6f), h = o.marquee ? 9f : 5.5f;
            var g = Group(root, o.label, V(left + w * 0.5f, 0, front));
            var stone = Mats.Tex(Tex.Stone, Col(o.wall), 0.1f, new Vector2(w / 2.5f, h / 2.5f));
            Part(g, Cube, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth), stone, name: "Wall");
            if (o.marquee)
            {
                // the Hidden World: a dark arch filled with light, crystals growing around it
                var glow = Mats.Emissive(C(150, 220, 255), new Color(1.2f, 2.2f, 3f));
                MeshPart(g, Torus(2.6f, 0.45f, 32, 8), V(0, 2.6f, -0.2f), V(1f, 1.2f, 0.6f), stone, V(90, 0, 0), "Arch");
                NoShadow(Part(g, Cube, V(0, 1.8f, -0.1f), V(4.4f, 3.6f, 0.05f), glow, name: "Portal"));
                NoShadow(Part(g, Sphere, V(0, 3.6f, -0.1f), V(4.4f, 3f, 0.05f), glow, name: "PortalTop"));
                for (int k = 0; k < 9; k++)
                    CrystalCluster(g, g.position + V(Rf(-w * 0.45f, w * 0.45f), Rf(0, 4), -0.3f), Rf(0.8f, 1.8f),
                                   k % 2 == 0 ? C(120, 210, 255) : C(180, 120, 255), false);
                PointLight(g, V(0, 2f, -2.5f), new Color(0.6f, 0.85f, 1f), 14f, 5f);
                Text3D(g, o.label, V(0, 6.6f, -0.3f), 0.5f, C(200, 230, 255));
            }
            else
            {
                var iron = Mats.Lit(C(40, 40, 44), 0.55f, 0.8f);
                int gates = Mathf.Max(1, (int)(w / 4f));
                for (int k = 0; k < gates; k++)
                {
                    float gx = -w * 0.5f + (k + 0.5f) * w / gates;
                    Part(g, Cube, V(gx, 1.8f, -0.02f), V(2.6f, 3.6f, 0.05f), Mats.Lit(C(14, 12, 12), 0.1f), name: "Dark");
                    for (float bx = -1.2f; bx <= 1.21f; bx += 0.3f)
                        Part(g, Cube, V(gx + bx, 1.8f, -0.12f), V(0.08f, 3.6f, 0.08f), iron, name: "Bar");
                    for (int r = 0; r < 3; r++)
                        Part(g, Cube, V(gx, 0.6f + r * 1.2f, -0.14f), V(2.6f, 0.1f, 0.08f), iron, name: "Rail");
                }
                // the ring's chain-mesh roof starts up here
                for (float x = -w * 0.5f; x < w * 0.5f; x += 1.2f)
                    Part(g, Cube, V(x, h + 0.2f, 0.2f), V(0.1f, 0.4f, 0.1f), iron, name: "Hook");
                Text3D(g, o.label, V(0, 4.4f, -0.12f), 0.42f, C(230, 220, 200));
            }
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void ShipHull(Obstacle o, Transform root)
        {
            // a beached longship side-on (or one of Drago's black warships): a curved hull, oars, a mast and a square sail
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 5f);
            var g = Group(root, string.IsNullOrEmpty(o.label) ? "Ship" : o.label, V(left + w * 0.5f, 0, front));
            bool war = o.marquee || Col(o.color).r < 0.3f;
            var hullM = Mats.Tex(Tex.Wood, war ? C(46, 40, 36) : C(120, 86, 56), 0.2f, new Vector2(w / 1.5f, 1));
            var trim = Mats.Lit(war ? C(120, 30, 26) : C(180, 150, 90), 0.3f);
            float hullH = o.marquee ? 3.6f : 2.6f;
            var hull = Loft(new[]
            {
                new Ring(-w * 0.5f, 0.1f, 0.1f, 0.6f), new Ring(-w * 0.42f, 0.7f, 0.9f, 0.25f), new Ring(-w * 0.2f, 1.1f, 1.5f),
                new Ring(w * 0.2f, 1.1f, 1.5f), new Ring(w * 0.42f, 0.7f, 0.9f, 0.25f), new Ring(w * 0.5f, 0.1f, 0.1f, 0.6f),
            }, 16);
            MeshPart(g, hull, V(0, hullH * 0.45f, depth * 0.45f), new Vector3(1f, hullH / 1.5f * 0.75f, Mathf.Max(1.4f, depth * 0.28f)), hullM, V(0, 0, 90), "Hull");
            Part(g, Cube, V(0, hullH * 0.82f, depth * 0.45f), V(w * 0.82f, 0.18f, 0.25f), trim, name: "Rail");
            // prow and stern posts curling up
            for (int s = -1; s <= 1; s += 2)
            {
                var post = Pivot(g, V(s * w * 0.47f, hullH * 0.8f, depth * 0.45f), "Post");
                for (int k = 0; k < 4; k++)
                    Part(post, Cube, V(s * k * 0.18f, k * 0.45f, 0), V(0.25f, 0.55f, 0.25f), hullM, V(0, 0, s * -k * 18f), "Curl");
            }
            // oars along the visible side, round shields on the rail
            var oarM = Mats.Tex(Tex.Wood, C(150, 120, 80), 0.2f, new Vector2(1, 3));
            Color[] shieldCols = { C(170, 50, 40), C(60, 90, 140), C(200, 170, 70), C(70, 110, 60), C(220, 210, 190) };
            for (float x = -w * 0.32f; x <= w * 0.32f; x += 1.3f)
            {
                Part(g, Cylinder, V(x, hullH * 0.45f, -0.2f), V(0.08f, 1.3f, 0.08f), oarM, V(30, 0, 10), "Oar");
                Part(g, Cylinder, V(x + 0.6f, hullH * 0.78f, depth * 0.45f - Mathf.Max(1.4f, depth * 0.28f) * 0.5f - 0.05f), V(0.7f, 0.04f, 0.7f),
                     Mats.Lit(war ? C(40, 36, 34) : shieldCols[R.Next(shieldCols.Length)], 0.3f), V(90, 0, 0), "Shield");
            }
            // mast and sail
            var mastM = Mats.Tex(Tex.Wood, C(100, 74, 50), 0.2f, new Vector2(1, 6));
            float mastH = o.marquee ? 11f : 8f;
            Part(g, Cylinder, V(0, mastH * 0.5f, depth * 0.45f), V(0.25f, mastH * 0.5f, 0.25f), mastM, name: "Mast");
            Part(g, Cylinder, V(0, mastH * 0.88f, depth * 0.45f - 0.1f), V(0.15f, w * 0.22f, 0.15f), mastM, V(0, 0, 90), "Yard");
            var sailTex = war ? Tex.Cloth : Tex.Tartan(Col(o.color), Col(o.color) * 0.7f, C(240, 230, 210));
            var sail = Mats.Tex(sailTex, war ? Col(o.color) : Color.white, 0.1f, new Vector2(2, 2));
            Part(g, Cube, V(0, mastH * 0.62f, depth * 0.45f - 0.2f), V(w * 0.4f, mastH * 0.5f, 0.05f), sail, V(4, 0, 0), "Sail");
            if (war)
            {
                var chainM = Mats.Lit(C(90, 90, 96), 0.7f, 0.9f);
                for (int k = 0; k < 6; k++)
                    Part(g, Cylinder, V(Rf(-w * 0.4f, w * 0.4f), hullH * 0.5f, -0.4f), V(0.05f, 1.4f, 0.05f), chainM, V(Rf(-30, 30), 0, Rf(-40, 40)), "Chain");
            }
            if (!string.IsNullOrEmpty(o.label)) Text3D(g, o.label, V(0, hullH + 0.6f, -0.8f), 0.4f, C(240, 220, 190));
            if (night) PointLight(g, V(w * 0.3f, hullH + 1.5f, -0.5f), new Color(1f, 0.7f, 0.4f), 8f, 2f, true);
            Solid(g, V(0, hullH * 0.5f, depth * 0.5f), V(w, hullH, depth));
        }

        static void Pine(Transform root, Vector3 p, bool collider, float scale)
        {
            float s = Rf(0.9f, 1.25f) * scale;
            var g = Group(root, "Pine", p);
            g.localRotation = Quaternion.Euler(0, Rf(0, 360), 0);
            var bark = Mats.Tex(Tex.Wood, C(90, 66, 48), 0.1f, new Vector2(1, 4));
            Part(g, Cylinder, V(0, 2.2f * s, 0), V(0.3f * s, 2.2f * s, 0.3f * s), bark, name: "Trunk");
            var needles = new[] { Mats.Lit(C(38, 70, 48), 0.08f), Mats.Lit(C(46, 82, 54), 0.08f) };
            for (int k = 0; k < 5; k++)
            {
                float y = (1.6f + k * 1.1f) * s, r = (2.0f - k * 0.34f) * s;
                MeshPart(g, Loft(new[] { new Ring(0f, r, r), new Ring(1.6f * s, r * 0.15f, r * 0.15f) }, 10), V(0, y, 0), Vector3.one, needles[k % 2], name: "Tier");
            }
            if (collider) Solid(g, V(0, 1.5f, 0), V(0.6f, 3f, 0.6f));
        }

        static void Boulder(Transform root, Vector3 p, float s, Color c, bool collider)
        {
            var g = Group(root, "Boulder", p);
            var rock = Mats.Tex(Tex.Rock, c, 0.1f, new Vector2(1.5f, 1.5f));
            Part(g, Sphere, V(0, 0.45f * s, 0), V(1.7f * s, 1.15f * s, 1.1f * s), rock, V(Rf(-10, 10), Rf(0, 360), Rf(-8, 8)), "Boulder");
            Part(g, Sphere, V(0.6f * s, 0.3f * s, 0.25f * s), V(0.9f * s, 0.7f * s, 0.7f * s), rock, V(0, Rf(0, 360), 0), "Stone");
            Part(g, Sphere, V(-0.5f * s, 0.2f * s, -0.2f * s), V(0.6f * s, 0.45f * s, 0.6f * s), rock, V(0, Rf(0, 360), 0), "Stone");
            if (collider) Solid(g, V(0, 0.6f * s, 0), V(1.6f * s, 1.2f * s, 0.8f * s));
        }

        static void CrystalCluster(Transform root, Vector3 p, float s, Color c, bool collider)
        {
            var g = Group(root, "Crystals", p);
            g.localRotation = Quaternion.Euler(0, Rf(0, 360), 0);
            var mat = Mats.Emissive(c, c * 1.6f, 0.9f);
            for (int k = 0; k < 6; k++)
            {
                float h = Rf(0.8f, 2.2f) * s, r = Rf(0.15f, 0.32f) * s;
                var shard = Loft(new[] { new Ring(0f, r, r), new Ring(h * 0.75f, r, r), new Ring(h, r * 0.05f, r * 0.05f) }, 6);
                MeshPart(g, shard, V(Rf(-0.4f, 0.4f) * s, 0, Rf(-0.4f, 0.4f) * s), Vector3.one, mat, V(Rf(-25, 25), Rf(0, 60), Rf(-25, 25)), "Shard");
            }
            if (collider)
            {
                PointLight(g, V(0, 1.4f * s, 0), c, 6f * s, 1.6f);
                Solid(g, V(0, 0.8f * s, 0), V(0.9f * s, 1.6f * s, 0.6f * s));
            }
        }

        static void Firepit(Transform root, Vector3 p)
        {
            var g = Group(root, "Firepit", p);
            var stone = Mats.Tex(Tex.Rock, C(110, 104, 96), 0.1f, Vector2.one);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 40f * Mathf.Deg2Rad;
                Part(g, Sphere, V(Mathf.Cos(a) * 0.7f, 0.15f, Mathf.Sin(a) * 0.5f), V(0.35f, 0.28f, 0.3f), stone, name: "Stone");
            }
            var logM = Mats.Tex(Tex.Wood, C(70, 50, 34), 0.1f, Vector2.one);
            for (int k = 0; k < 3; k++) Part(g, Cylinder, V(0, 0.15f, 0), V(0.12f, 0.5f, 0.12f), logM, V(80, k * 60f, 0), "Log");
            NoShadow(Part(g, Sphere, V(0, 0.15f, 0), V(0.7f, 0.15f, 0.5f), Mats.Emissive(C(255, 120, 40), new Color(3f, 1f, 0.2f)), name: "Embers"));
            Fx.Fire(g, p + V(0, 0.4f, 0), V(0.5f, 0.2f, 0.4f), 26f);
            var l = PointLight(g, V(0, 1.2f, 0), new Color(1f, 0.6f, 0.25f), 9f, night ? 4f : 1.5f, true);
            l.shadows = LightShadows.Soft;
            Solid(g, V(0, 0.3f, 0), V(1.1f, 0.6f, 0.6f));
        }

        static void LavaPool(Obstacle o, Transform root)
        {
            var r = o.rect.Value;
            var c = W(r.x + r.w * 0.5f, r.y + r.h * 0.5f);
            var g = Group(root, "Lava", c);
            var lava = Mats.Emissive(C(255, 110, 20), new Color(4f, 1.2f, 0.15f));
            var crust = Mats.Tex(Tex.Rock, C(50, 40, 38), 0.1f, Vector2.one);
            NoShadow(Part(g, Cylinder, V(0, 0.03f, 0), V(r.w / PX, 0.02f, r.h / PX * 1.6f), lava, name: "Lava"));
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f * Mathf.Deg2Rad;
                Part(g, Sphere, V(Mathf.Cos(a) * r.w / PX * 0.52f, 0.1f, Mathf.Sin(a) * r.h / PX * 0.85f), V(0.6f, 0.3f, 0.5f), crust, name: "Crust");
            }
            Fx.Smoke(g, c + V(0, 0.4f, 0), V(r.w / PX * 0.6f, 0.2f, 0.5f), 5f);
            PointLight(g, V(0, 1f, 0), new Color(1f, 0.45f, 0.15f), 7f, 3f, true);
            Solid(g, V(0, 0.4f, 0), V(r.w / PX, 0.8f, r.h / PX));
        }

        static void Palisade(Obstacle o, Transform root)
        {
            var r = o.rect.Value;
            var c = W(r.x + r.w * 0.5f, r.y + r.h * 0.5f);
            float sx = r.w / PX, sz = r.h / PX;
            var g = Group(root, "Fence", c);
            var wood = Mats.Tex(Tex.Wood, C(120, 90, 62), 0.1f, new Vector2(1, 3));
            bool alongX = sx >= sz;
            float len = alongX ? sx : sz;
            for (float k = -len * 0.5f + 0.15f; k < len * 0.5f; k += 0.32f)
            {
                var pos = alongX ? V(k, 0.9f, 0) : V(0, 0.9f, k);
                Part(g, Cylinder, pos, V(0.28f, 0.9f + Rf(-0.1f, 0.15f), 0.28f), wood, name: "Stake");
                Part(g, Sphere, pos + V(0, 0.95f, 0), V(0.18f, 0.3f, 0.18f), wood, name: "Point");
            }
            Part(g, Cube, V(0, 1.1f, 0), alongX ? V(sx, 0.12f, 0.08f) : V(0.08f, 0.12f, sz), Mats.Lit(C(80, 60, 40), 0.1f), name: "Rail");
            Solid(g, V(0, 0.9f, 0), V(sx, 1.8f, sz));
        }

        static void Catapult(Transform root, Vector3 p)
        {
            var g = Group(root, "Catapult", p);
            g.localRotation = Quaternion.Euler(0, Rf(-20, 20), 0);
            var wood = Mats.Tex(Tex.Wood, C(126, 94, 62), 0.15f, new Vector2(1, 3));
            var iron = Mats.Lit(C(60, 60, 64), 0.6f, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(g, Cube, V(s * 0.7f, 0.25f, 0), V(0.2f, 0.2f, 2.2f), wood, name: "Rail");
                Part(g, Cube, V(s * 0.7f, 0.9f, 0.2f), V(0.18f, 1.4f, 0.18f), wood, V(-15, 0, 0), "Upright");
                for (int w = -1; w <= 1; w += 2)
                    Part(g, Cylinder, V(s * 0.85f, 0.3f, w * 0.8f), V(0.55f, 0.06f, 0.55f), wood, V(0, 0, 90), "Wheel");
            }
            Part(g, Cylinder, V(0, 1.4f, 0.35f), V(0.1f, 0.75f, 0.1f), iron, V(0, 0, 90), "Axle");
            var arm = Pivot(g, V(0, 1.4f, 0.35f), "Arm");
            arm.localRotation = Quaternion.Euler(-60, 0, 0);
            Part(arm, Cube, V(0, 0, -1f), V(0.18f, 0.18f, 2.4f), wood, name: "Beam");
            Part(arm, Sphere, V(0, 0.15f, -2.1f), V(0.6f, 0.3f, 0.6f), wood, name: "Bucket");
            Part(arm, Sphere, V(0, 0.3f, -2.1f), V(0.45f, 0.45f, 0.45f), Mats.Tex(Tex.Rock, C(110, 104, 96), 0.1f, Vector2.one), name: "Stone");
            Solid(g, V(0, 0.8f, 0), V(1.8f, 1.6f, 2.2f));
        }

        static void Barrel(Transform root, Vector3 p)
        {
            var g = Group(root, "Barrel", p);
            var wood = Mats.Tex(Tex.Wood, C(140, 100, 64), 0.15f, new Vector2(3, 1));
            var hoop = Mats.Lit(C(60, 56, 54), 0.6f, 0.8f);
            MeshPart(g, Loft(new[] { new Ring(0f, 0.36f, 0.36f), new Ring(0.5f, 0.44f, 0.44f), new Ring(1f, 0.36f, 0.36f) }, 14), Vector3.zero, Vector3.one, wood, name: "Staves");
            foreach (float y in new[] { 0.15f, 0.85f })
                MeshPart(g, Torus(y < 0.5f ? 0.39f : 0.39f, 0.03f, 20, 4), V(0, y, 0), Vector3.one, hoop, V(90, 0, 0), "Hoop");
            Solid(g, V(0, 0.5f, 0), V(0.8f, 1f, 0.8f));
        }

        static void ShieldRack(Transform root, Vector3 p)
        {
            var g = Group(root, "ShieldRack", p);
            var wood = Mats.Tex(Tex.Wood, C(110, 80, 54), 0.15f, Vector2.one);
            Part(g, Cube, V(0, 0.9f, 0), V(2.2f, 0.12f, 0.12f), wood, name: "Bar");
            foreach (float x in new[] { -1f, 1f }) Part(g, Cube, V(x, 0.5f, 0), V(0.12f, 1f, 0.12f), wood, name: "Leg");
            Color[] cols = { C(170, 50, 40), C(60, 90, 140), C(200, 170, 70) };
            for (int k = 0; k < 3; k++)
            {
                Part(g, Cylinder, V(-0.65f + k * 0.65f, 0.7f, -0.1f), V(0.62f, 0.04f, 0.62f), Mats.Lit(cols[k], 0.3f), V(80, 0, 0), "Shield");
                Part(g, Sphere, V(-0.65f + k * 0.65f, 0.7f, -0.15f), V(0.14f, 0.14f, 0.08f), Mats.Lit(C(170, 170, 170), 0.7f, 0.8f), name: "Boss");
            }
            Solid(g, V(0, 0.5f, 0), V(1.8f, 1f, 0.5f));
        }

        static void Pillar(Transform root, Vector3 p)
        {
            var g = Group(root, "Pillar", p);
            var stone = Mats.Tex(Tex.Stone, C(130, 124, 114), 0.1f, new Vector2(1, 3));
            Part(g, Cylinder, V(0, 1.8f, 0), V(0.7f, 1.8f, 0.7f), stone, name: "Column");
            Part(g, Cube, V(0, 3.7f, 0), V(1f, 0.25f, 1f), stone, name: "Cap");
            Part(g, Cube, V(0, 0.12f, 0), V(1f, 0.25f, 1f), stone, name: "Base");
            var iron = Mats.Lit(C(50, 50, 54), 0.6f, 0.8f);
            MeshPart(g, Torus(0.38f, 0.04f, 16, 4), V(0, 2.4f, -0.36f), Vector3.one, iron, name: "ChainRing");
            Solid(g, V(0, 1.8f, 0), V(0.9f, 3.6f, 0.9f));
        }

        // ------------------------------------------------------------------ backdrops
        static bool ExtraBackdrop(Level L, Transform g, float back)
        {
            switch (L.ground)
            {
                case "village":
                {
                    // more halls up the hill, a watchtower, cliffs and the grey sea, mountains, fires from the raid
                    var timber = new[] { C(120, 88, 60), C(100, 74, 52), C(132, 100, 70) };
                    for (int i = 0; i < 16; i++)
                    {
                        var o = new Obstacle { kind = "longhouse", x = Rf(-500, 1700), y = -Rf(60, 700), w = Rf(180, 320), roof = (Color32)C(80, 104, 60), label = "" };
                        if (o.x > -60 && o.x < 1340 && o.y > -260) continue;
                        o.rect = new Box(o.x, o.y - 200, o.w, 200);
                        Longhouse(o, g);
                    }
                    foreach (float x in new[] { -6f, MapW + 6 })
                        for (float z = -10; z < back + 10; z += 8)
                            Pine(g, V(x + Rf(-3, 3), 0, z + Rf(-2, 2)), false, 1.3f);
                    var tower = Group(g, "Watchtower", V(MapW + 4, 0, back + 6));
                    var wood = Mats.Tex(Tex.Wood, C(110, 80, 56), 0.15f, new Vector2(1, 6));
                    for (int k = 0; k < 4; k++) Part(tower, Cube, V((k % 2) * 2f - 1f, 5, (k / 2) * 2f - 1f), V(0.3f, 10, 0.3f), wood, name: "Leg");
                    Part(tower, Cube, V(0, 10, 0), V(3, 0.3f, 3), wood, name: "Deck");
                    Fx.Fire(tower, tower.position + V(0, 10.6f, 0), V(1.2f, 0.3f, 1.2f), 40f);
                    PointLight(tower, V(0, 11.5f, -1), new Color(1f, 0.6f, 0.25f), 20f, 5f, true);
                    var sea = Mats.Lit(C(36, 52, 66), 0.95f);
                    NoShadow(Part(g, Cube, V(MapW * 0.5f, -1.2f, back + 120), V(600, 0.1f, 200), sea, name: "Sea"));
                    var cliff = Scaled(Tex.Rock, C(90, 90, 92), 0.08f, 6);
                    for (int i = 0; i < 10; i++)
                        NoShadow(Part(g, Sphere, V(Rf(-80, 120), -4, back + Rf(30, 50)), V(Rf(20, 40), Rf(10, 18), Rf(10, 20)), cliff, name: "Cliff"));
                    var mountain = Mats.Lit(C(70, 76, 86), 0.05f);
                    for (int i = 0; i < 8; i++)
                        NoShadow(Part(g, Sphere, V(Rf(-120, 160), -10, back + Rf(160, 220)), V(Rf(60, 100), Rf(60, 110), Rf(30, 50)), mountain, name: "Mountain"));
                    if (night)
                        for (int i = 0; i < 5; i++)
                        {
                            var p = V(Rf(-15, 55), Rf(3, 8), back + Rf(6, 26));
                            Fx.Fire(g, p, V(Rf(2, 4), 0.5f, 2), 60f);
                            Fx.Smoke(g, p + V(0, 2.5f, 0), V(3, 1, 2), 8f);
                            PointLight(g, p - g.position + V(0, 2, -3), new Color(1f, 0.45f, 0.15f), 24f, 5f, true);
                        }
                    return true;
                }
                case "forest":
                {
                    for (int i = 0; i < 140; i++)
                    {
                        var p = V(Rf(-30, 70), 0, Rf(-25, back + 40));
                        bool inside = p.x > -2 && p.x < MapW + 2 && p.z > -2 && p.z < back + 1;
                        if (!inside) Pine(g, p, false, Rf(1.1f, 1.8f));
                    }
                    var mountain = Mats.Lit(C(70, 72, 86), 0.05f);
                    for (int i = 0; i < 8; i++)
                        NoShadow(Part(g, Sphere, V(Rf(-120, 160), -10, back + Rf(140, 200)), V(Rf(60, 100), Rf(60, 110), Rf(30, 50)), mountain, name: "Mountain"));
                    return true;
                }
                case "arena":
                {
                    // the ring's high stone walls on three sides, terraces above with spectators' benches, chains overhead
                    var stone = Scaled(Tex.Stone, C(110, 104, 96), 0.1f, 6);
                    var iron = Mats.Lit(C(50, 50, 54), 0.6f, 0.8f);
                    foreach (float x in new[] { -3f, MapW + 3f })
                    {
                        var wall = Group(g, "SideWall", V(x, 0, MapD * 0.5f));
                        Part(wall, Cube, V(0, 4, 0), V(4, 8, MapD + 30), stone, name: "Wall");
                        Solid(wall, V(0, 4, 0), V(4, 8, MapD + 30));
                        Part(wall, Cube, V(0, 8.4f, 0), V(6, 0.6f, MapD + 30), stone, name: "Terrace");
                    }
                    for (float x = -1; x <= MapW + 1; x += 2.2f)
                        NoShadow(Part(g, Cube, V(x, 11f, MapD * 0.6f), V(0.08f, 0.08f, MapD + 10), iron, name: "Chain"));
                    for (float z = -4; z < back + 4; z += 2.2f)
                        NoShadow(Part(g, Cube, V(MapW * 0.5f, 11f, z), V(MapW + 6, 0.08f, 0.08f), iron, name: "Chain"));
                    var cliff = Scaled(Tex.Rock, C(96, 96, 100), 0.08f, 6);
                    for (int i = 0; i < 8; i++)
                        NoShadow(Part(g, Sphere, V(Rf(-60, 100), -4, back + Rf(30, 60)), V(Rf(20, 40), Rf(20, 30), Rf(12, 20)), cliff, name: "Cliff"));
                    var sea = Mats.Lit(C(50, 70, 86), 0.95f);
                    NoShadow(Part(g, Cube, V(MapW * 0.5f, -1.2f, back + 140), V(600, 0.1f, 200), sea, name: "Sea"));
                    return true;
                }
                case "volcano":
                {
                    // the nest: a jagged crater rim all round, lava falls, smoke, and the queen rising out of the mountain
                    var rock = Scaled(Tex.Rock, C(54, 46, 44), 0.08f, 6);
                    for (int i = 0; i < 40; i++)
                    {
                        float a = i / 40f * Mathf.PI * 2f, d = Rf(34, 50);
                        var p = Center + V(Mathf.Cos(a) * d * 1.3f, -2, Mathf.Sin(a) * d);
                        NoShadow(Part(g, Sphere, p, V(Rf(10, 20), Rf(16, 34), Rf(10, 18)), rock, V(Rf(-10, 10), Rf(0, 360), Rf(-10, 10)), "Crag"));
                    }
                    var lava = Mats.Emissive(C(255, 110, 20), new Color(4f, 1.2f, 0.15f));
                    for (int i = 0; i < 4; i++)
                        NoShadow(Part(g, Cube, V(Rf(-10, 50), 8, back + Rf(25, 40)), V(Rf(1, 2.5f), 18, 0.6f), lava, V(0, 0, Rf(-6, 6)), "LavaFall"));
                    for (int i = 0; i < 6; i++)
                    {
                        var p = V(Rf(-10, 50), Rf(4, 16), back + Rf(20, 40));
                        Fx.Smoke(g, p, V(8, 2, 4), 10f);
                        PointLight(g, p - g.position, new Color(1f, 0.4f, 0.1f), 30f, 4f, true);
                    }
                    var sea = Mats.Lit(C(40, 34, 36), 0.95f);
                    NoShadow(Part(g, Cube, V(MapW * 0.5f, -1.2f, -60), V(600, 0.1f, 80), sea, name: "Sea"));
                    return true;
                }
                case "cavern":
                {
                    // vast walls of dark rock rising into darkness, giant glowing crystals, a far waterfall of light
                    var rock = Scaled(Tex.Rock, C(50, 48, 66), 0.15f, 8);
                    for (int i = 0; i < 30; i++)
                    {
                        float a = i / 30f * Mathf.PI * 2f, d = Rf(30, 44);
                        var p = Center + V(Mathf.Cos(a) * d * 1.35f, Rf(4, 12), Mathf.Sin(a) * d);
                        NoShadow(Part(g, Sphere, p, V(Rf(14, 24), Rf(40, 70), Rf(14, 24)), rock, V(0, Rf(0, 360), 0), "CaveWall"));
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        var p = V(Rf(-20, 60), 0, Rf(-14, back + 26));
                        bool inside = p.x > -2 && p.x < MapW + 2 && p.z > -2 && p.z < back + 2;
                        if (!inside) CrystalCluster(g, p, Rf(2.5f, 5f), i % 3 == 0 ? C(180, 120, 255) : i % 3 == 1 ? C(120, 210, 255) : C(120, 255, 200), false);
                    }
                    var fall = Mats.Emissive(C(160, 210, 255), new Color(1f, 1.6f, 2.4f));
                    NoShadow(Part(g, Cube, V(MapW * 0.5f + 10, 15, back + 40), V(6, 40, 0.5f), fall, name: "LightFall"));
                    PointLight(g, V(MapW * 0.5f + 10, 6, back + 34), new Color(0.6f, 0.8f, 1f), 40f, 4f);
                    return true;
                }
                case "harbour":
                {
                    // open sea beyond the dock, the rest of the armada at anchor, cliffs and a lighthouse
                    var sea = Mats.Lit(C(34, 46, 56), 0.97f);
                    NoShadow(Part(g, Cube, V(MapW * 0.5f, -1.2f, back + 120), V(600, 0.1f, 260), sea, name: "Sea"));
                    NoShadow(Part(g, Cube, V(MapW * 0.5f, -1.2f, -60), V(600, 0.1f, 80), sea, name: "Sea"));
                    for (int i = 0; i < 9; i++)
                    {
                        var o = new Obstacle { kind = "ship", x = Rf(-600, 1800), y = -Rf(300, 1600), w = Rf(300, 460), color = (Color32)C(60, 56, 52), marquee = R.NextDouble() < 0.3, label = "" };
                        o.rect = new Box(o.x, o.y - 160, o.w, 160);
                        ShipHull(o, g);
                    }
                    var cliff = Scaled(Tex.Rock, C(84, 86, 90), 0.08f, 6);
                    foreach (float x in new[] { -30f, MapW + 30f })
                        NoShadow(Part(g, Sphere, V(x, -2, MapD * 0.5f + 20), V(40, 30, 90), cliff, name: "Headland"));
                    var lh = Group(g, "Lighthouse", V(MapW + 22, 12, back + 40));
                    Part(lh, Cylinder, V(0, 8, 0), V(3, 8, 3), Mats.Lit(C(220, 214, 200), 0.3f), name: "Tower");
                    NoShadow(Part(lh, Sphere, V(0, 17, 0), Vector3.one * 2.4f, Mats.Emissive(C(255, 236, 170), new Color(5f, 4f, 2f)), name: "Lamp"));
                    var beam = Pivot(lh, V(0, 17, 0), "Beam");
                    beam.gameObject.AddComponent<Sweep>().Init(80f, 0.6f, 0f);
                    NoShadow(Part(beam, Cylinder, V(0, 40, 0), V(2.4f, 40, 2.4f), Mats.Glow(new Color(1f, 0.95f, 0.7f, 0.06f)), name: "Ray"));
                    return true;
                }
            }
            return false;
        }

        /// <summary>The giant dragon looming behind a level, if it has one.</summary>
        static void Boss(Level L, Transform g, float back)
        {
            if (string.IsNullOrEmpty(L.boss)) return;
            var v = CharacterVisual.Create(g, L.boss);
            bool beast = L.boss == "bewilderbeast";
            v.transform.position = beast ? V(MapW * 0.5f + 4, -4f, back + 42) : V(MapW * 0.5f - 6, -3f, back + 38);
            v.transform.rotation = Quaternion.Euler(0, 180f + (beast ? -15f : 20f), 0);
            SetLayer(v.gameObject, 0);
            var light = PointLight(v.transform, V(0, v.Height * 0.8f, 8f), beast ? new Color(0.6f, 0.85f, 1f) : new Color(1f, 0.45f, 0.2f), 60f, 3f);
            light.transform.SetParent(g, true);
        }

        // ------------------------------------------------------------------ pickups
        static bool ExtraItem(string kind, Transform t)
        {
            switch (kind)
            {
                case "boltpart":
                {
                    // a piece of Hiccup's launcher: a toothed iron wheel on a wooden arm
                    var iron = Mats.Lit(C(150, 150, 156), 0.7f, 0.9f);
                    MeshPart(t, Torus(0.22f, 0.06f, 20, 6), Vector3.zero, Vector3.one, iron, V(90, 0, 0), "Wheel");
                    for (int k = 0; k < 8; k++)
                        Part(t, Cube, Quaternion.Euler(0, 0, k * 45f) * V(0, 0.29f, 0), V(0.07f, 0.1f, 0.06f), iron, V(0, 0, k * 45f), "Tooth");
                    Part(t, Cube, V(0.25f, -0.1f, 0), V(0.5f, 0.08f, 0.08f), Mats.Tex(Tex.Wood, C(150, 110, 70), 0.2f, Vector2.one), V(0, 0, -25), "Arm");
                    return true;
                }
                case "fish":
                {
                    var silver = Mats.Lit(C(190, 200, 210), 0.85f, 0.4f);
                    Part(t, Sphere, Vector3.zero, V(0.18f, 0.16f, 0.55f), silver, name: "Body");
                    Part(t, Cube, V(0, 0, -0.32f), V(0.02f, 0.22f, 0.16f), silver, V(45, 0, 0), "Tail");
                    Part(t, Sphere, V(0.06f, 0.04f, 0.2f), Vector3.one * 0.04f, Mats.Lit(C(10, 10, 10), 0.9f), name: "Eye");
                    return true;
                }
                case "fishsnack":
                {
                    var stick = Mats.Tex(Tex.Wood, C(140, 100, 64), 0.2f, Vector2.one);
                    Part(t, Cylinder, V(0, -0.1f, 0), V(0.03f, 0.45f, 0.03f), stick, name: "Stick");
                    var roast = Mats.Lit(C(176, 110, 50), 0.6f);
                    Part(t, Sphere, V(0, 0.15f, 0), V(0.14f, 0.45f, 0.12f), roast, name: "Fish");
                    Part(t, Cube, V(0, 0.42f, 0), V(0.02f, 0.12f, 0.16f), roast, name: "Tail");
                    return true;
                }
                case "memory":
                case "feather":
                case "ember":
                case "scale":
                {
                    Color c, e;
                    switch (kind)
                    {
                        case "memory": c = C(150, 200, 255); e = new Color(1.2f, 2f, 4f); break;
                        case "feather": c = C(255, 250, 236); e = new Color(3f, 2.8f, 2.2f); break;
                        case "ember": c = C(255, 90, 40); e = new Color(4f, 1f, 0.2f); break;
                        default: c = C(80, 220, 200); e = new Color(0.6f, 2.4f, 2f); break;
                    }
                    var glow = Mats.Emissive(c, e);
                    if (kind == "feather")
                    {
                        NoShadow(Part(t, Sphere, Vector3.zero, V(0.16f, 0.6f, 0.03f), glow, V(0, 0, 20), "Vane"));
                        Part(t, Cylinder, V(0.04f, -0.05f, 0), V(0.012f, 0.35f, 0.012f), Mats.Lit(C(230, 220, 190), 0.5f), V(0, 0, 20), "Quill");
                    }
                    else if (kind == "scale")
                    {
                        NoShadow(Part(t, Sphere, Vector3.zero, V(0.4f, 0.48f, 0.06f), glow, name: "Scale"));
                        Part(t, Sphere, V(0, 0.12f, -0.02f), V(0.3f, 0.3f, 0.06f), Mats.Lit(c * 0.7f, 0.9f), name: "Ridge");
                    }
                    else if (kind == "ember")
                    {
                        NoShadow(Part(t, Sphere, Vector3.zero, Vector3.one * 0.3f, glow, name: "Ember"));
                        for (int k = 0; k < 4; k++)
                            NoShadow(Part(t, Sphere, V(0, 0.18f + k * 0.06f, 0), V(0.18f - k * 0.04f, 0.2f, 0.18f - k * 0.04f), glow, name: "Flame"));
                    }
                    else
                    {
                        for (int k = 0; k < 4; k++)
                            NoShadow(Part(t, Cube, Vector3.zero, V(0.08f, 0.6f, 0.08f), glow, V(0, 0, k * 45f), "Ray"));
                        NoShadow(Part(t, Sphere, Vector3.zero, Vector3.one * 0.22f, glow, name: "Core"));
                    }
                    var lgo = new GameObject("ItemLight");
                    lgo.transform.SetParent(t, false);
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Point; l.color = c; l.range = 3.5f; l.intensity = 2.5f;
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ lighting
        static void MoodFor(string mood, out Color skyTint, out Color groundC, out float exposure, out float thick, out Vector3 sunRot, out Color sunC,
                            out float sunI, out Color amSky, out Color amEq, out Color amGround, out Color fogC, out float fogStart, out float fogEnd,
                            out Color filter, out float post)
        {
            post = 0f;
            switch (mood)
            {
                case "raid":        // Berk at night, lit by fires and dragon flame
                    skyTint = new Color(0.25f, 0.15f, 0.18f); groundC = new Color(0.08f, 0.06f, 0.05f); exposure = 0.4f; thick = 2.4f;
                    sunRot = V(24, 150, 0); sunC = new Color(0.6f, 0.65f, 0.9f); sunI = 0.35f;
                    amSky = new Color(0.2f, 0.17f, 0.22f); amEq = new Color(0.17f, 0.13f, 0.12f); amGround = new Color(0.06f, 0.05f, 0.04f);
                    fogC = new Color(0.16f, 0.1f, 0.1f); fogStart = 14; fogEnd = 110; filter = new Color(1f, 0.93f, 0.88f); post = 0.15f;
                    break;
                case "dusk":        // the woods at sunset
                    skyTint = new Color(0.62f, 0.42f, 0.4f); groundC = new Color(0.2f, 0.16f, 0.14f); exposure = 0.75f; thick = 2.2f;
                    sunRot = V(12, 250, 0); sunC = new Color(1f, 0.66f, 0.42f); sunI = 1.0f;
                    amSky = new Color(0.4f, 0.36f, 0.44f); amEq = new Color(0.36f, 0.3f, 0.26f); amGround = new Color(0.12f, 0.1f, 0.08f);
                    fogC = new Color(0.4f, 0.32f, 0.32f); fogStart = 20; fogEnd = 130; filter = new Color(1f, 0.94f, 0.88f);
                    break;
                case "overcast":    // a grey Berk morning
                    skyTint = new Color(0.55f, 0.6f, 0.66f); groundC = new Color(0.35f, 0.35f, 0.34f); exposure = 1.05f; thick = 1.6f;
                    sunRot = V(52, -40, 0); sunC = new Color(0.92f, 0.94f, 1f); sunI = 1.15f;
                    amSky = new Color(0.6f, 0.64f, 0.7f); amEq = new Color(0.5f, 0.5f, 0.5f); amGround = new Color(0.26f, 0.25f, 0.23f);
                    fogC = new Color(0.66f, 0.7f, 0.74f); fogStart = 40; fogEnd = 170; filter = new Color(0.98f, 1f, 1.02f);
                    break;
                case "volcano":     // the nest: smoke, ash and a red glow from below
                    skyTint = new Color(0.5f, 0.16f, 0.08f); groundC = new Color(0.12f, 0.05f, 0.03f); exposure = 0.4f; thick = 3.5f;
                    sunRot = V(30, 200, 0); sunC = new Color(1f, 0.5f, 0.3f); sunI = 0.55f;
                    amSky = new Color(0.26f, 0.12f, 0.1f); amEq = new Color(0.22f, 0.12f, 0.08f); amGround = new Color(0.14f, 0.05f, 0.02f);
                    fogC = new Color(0.24f, 0.1f, 0.07f); fogStart = 18; fogEnd = 120; filter = new Color(1f, 0.9f, 0.84f); post = 0.1f;
                    break;
                case "soho_day":    // a bright Soho morning
                    skyTint = new Color(0.5f, 0.58f, 0.72f); groundC = new Color(0.4f, 0.4f, 0.38f); exposure = 1.25f; thick = 0.9f;
                    sunRot = V(46, -30, 0); sunC = new Color(1f, 0.95f, 0.86f); sunI = 1.45f;
                    amSky = new Color(0.58f, 0.66f, 0.82f); amEq = new Color(0.55f, 0.55f, 0.52f); amGround = new Color(0.28f, 0.26f, 0.22f);
                    fogC = new Color(0.72f, 0.78f, 0.86f); fogStart = 60; fogEnd = 220; filter = new Color(1f, 0.98f, 0.95f);
                    break;
                case "cavern":      // the Hidden World: deep blue dark, lit by crystals and fungus
                    skyTint = new Color(0.08f, 0.08f, 0.18f); groundC = new Color(0.03f, 0.03f, 0.06f); exposure = 0.25f; thick = 0.8f;
                    sunRot = V(60, 120, 0); sunC = new Color(0.5f, 0.6f, 1f); sunI = 0.35f;
                    amSky = new Color(0.16f, 0.18f, 0.32f); amEq = new Color(0.12f, 0.13f, 0.22f); amGround = new Color(0.05f, 0.06f, 0.1f);
                    fogC = new Color(0.06f, 0.07f, 0.14f); fogStart = 10; fogEnd = 80; filter = new Color(0.92f, 0.98f, 1.08f); post = 0.25f;
                    break;
                case "storm":       // a dark squall over the armada
                    skyTint = new Color(0.25f, 0.28f, 0.32f); groundC = new Color(0.1f, 0.1f, 0.1f); exposure = 0.55f; thick = 2.8f;
                    sunRot = V(38, 160, 0); sunC = new Color(0.75f, 0.8f, 0.9f); sunI = 0.6f;
                    amSky = new Color(0.28f, 0.3f, 0.34f); amEq = new Color(0.22f, 0.22f, 0.24f); amGround = new Color(0.08f, 0.08f, 0.08f);
                    fogC = new Color(0.26f, 0.28f, 0.3f); fogStart = 16; fogEnd = 110; filter = new Color(0.96f, 1f, 1.04f); post = 0.1f;
                    break;
                default:            // soho_night: the end of the world, again
                    skyTint = new Color(0.14f, 0.16f, 0.3f); groundC = new Color(0.06f, 0.06f, 0.08f); exposure = 0.35f; thick = 0.8f;
                    sunRot = V(32, -140, 0); sunC = new Color(0.6f, 0.7f, 1f); sunI = 0.3f;
                    amSky = new Color(0.12f, 0.14f, 0.24f); amEq = new Color(0.1f, 0.1f, 0.14f); amGround = new Color(0.04f, 0.04f, 0.05f);
                    fogC = new Color(0.08f, 0.09f, 0.14f); fogStart = 15; fogEnd = 120; filter = new Color(0.95f, 0.97f, 1.05f);
                    break;
            }
        }
    }
}
