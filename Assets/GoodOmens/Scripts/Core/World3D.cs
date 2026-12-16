using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>
    /// Builds a level's 3D scenery from the same Level data the 2D game uses: ground, buildings, props, camera
    /// colliders, a backdrop beyond the play area, and the lighting and mood. Positions come straight from the
    /// level's pixel coordinates (32 px = 1 m, y down the screen becomes z into the screen).
    /// </summary>
    public static partial class World3D
    {
        public const float PX = 32f;
        public static float MapW => Game.W / PX;                     // 40 m
        public static float MapD => (Game.H - Game.TopY) / PX;       // ~18 m of walkable depth
        public static Vector3 Center => new Vector3(MapW * 0.5f, 0f, MapD * 0.5f);

        public static Vector3 W(float x, float y) => new Vector3(x / PX, 0f, (Game.H - y) / PX);
        public static Vector3 W(Vector2 p) => W(p.x, p.y);

        static System.Random R = new System.Random(1);
        static bool night;
        static string era = "modern";
        static Font signFont;
        static float Rf(float a, float b) => a + (float)R.NextDouble() * (b - a);
        static Color Col(Color32 c) => c;

        public static Font SignFont
        {
            get
            {
                if (signFont == null)
                    signFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman", "Arial" }, 64);
                return signFont;
            }
        }

        public static void Build(Level L, Transform root, int seed)
        {
            R = new System.Random(seed);
            night = L.dark > 0;
            era = L.era;
            if (!ExtraGround(L, root)) GroundFor(L, root);
            foreach (var o in L.obstacles) Obstacle(L, o, root);
            Backdrop(L, root);
        }

        // ------------------------------------------------------------------ helpers
        static Transform Group(Transform parent, string name, Vector3 pos) => Pivot(parent, pos, name);

        static void Solid(Transform parent, Vector3 localCenter, Vector3 size)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.AddComponent<BoxCollider>().size = size;
        }

        public static void Text3D(Transform parent, string s, Vector3 pos, float height, Color c, bool facingCamera = true)
        {
            var go = new GameObject("Text " + s);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            if (!facingCamera) go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.font = SignFont;
            tm.fontSize = 64;
            tm.characterSize = height * 10f / 64f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
            tm.text = s;
            var r = go.GetComponent<MeshRenderer>();
            if (r == null) r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.WorldText(SignFont);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Material Glass(bool lit, float chance = 0.6f, bool fire = false)
        {
            if (fire) return Mats.Emissive(C(255, 140, 50), new Color(3.5f, 1.2f, 0.3f));
            if (lit && R.NextDouble() < chance) return Mats.Emissive(C(255, 216, 150), new Color(1.6f, 1.05f, 0.45f));
            return Mats.Lit(C(70, 86, 100), 0.94f);
        }

        /// <summary>A sash window: frame, glass, glazing bars, sill.</summary>
        static void SashWindow(Transform g, Vector3 p, float ww, float wh, Material frame, Material glass, bool boarded = false)
        {
            Part(g, Cube, p + V(0, 0, -0.03f), V(ww + 0.22f, wh + 0.22f, 0.1f), frame, name: "Frame");
            Part(g, Cube, p + V(0, 0, -0.07f), V(ww, wh, 0.04f), glass, name: "Glass");
            Part(g, Cube, p + V(0, 0, -0.1f), V(0.05f, wh, 0.03f), frame, name: "Bar");
            Part(g, Cube, p + V(0, 0, -0.1f), V(ww, 0.05f, 0.03f), frame, name: "Bar");
            Part(g, Cube, p + V(0, -wh * 0.5f - 0.12f, -0.12f), V(ww + 0.35f, 0.08f, 0.22f), frame, name: "Sill");
            if (boarded)
            {
                var wood = Mats.Tex(Tex.Wood, C(150, 116, 80), 0.1f);
                for (int k = 0; k < 3; k++)
                    Part(g, Cube, p + V(0, -wh * 0.3f + k * wh * 0.3f, -0.16f), V(ww + 0.3f, 0.18f, 0.04f), wood, V(0, 0, (k - 1) * 9f), "Board");
            }
        }

        static float FrontZ(Obstacle o) => (Game.H - o.y) / PX;

        /// <summary>Depth of a building from its collision box; back-row buildings run on past the edge of the map.</summary>
        static float DepthOf(Obstacle o, float min)
        {
            if (!o.rect.HasValue) return min;
            var r = o.rect.Value;
            float d = r.h / PX;
            if (r.y <= Game.TopY) d += 8f;
            return Mathf.Max(min, d);
        }

        // ------------------------------------------------------------------ ground
        static void GroundFor(Level L, Transform root)
        {
            Material baseM;
            switch (L.ground)
            {
                case "sand": baseM = Mats.Tex(Tex.Sand, C(222, 190, 140), 0.05f, new Vector2(40, 40)); break;
                case "graveyard": baseM = Mats.Tex(Tex.Grass, C(70, 86, 58), 0.08f, new Vector2(30, 30)); break;
                case "blitz": baseM = Mats.Tex(Tex.Cobbles, C(110, 104, 98), 0.25f, new Vector2(60, 60)); break;
                default: baseM = Mats.Tex(Tex.Paving, C(170, 166, 158), 0.18f, new Vector2(70, 70)); break;
            }
            var g = Part(root, Cube, V(MapW * 0.5f, -0.5f, MapD * 0.5f), V(240, 1, 240), baseM, name: "Ground");
            g.AddComponent<BoxCollider>();
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            if (L.ground == "street")
            {
                // a cobbled Soho street across the middle, kerbs and pavements either side
                float z0 = (Game.H - 470) / PX, z1 = (Game.H - 380) / PX, zc = (z0 + z1) * 0.5f;
                NoShadow(Part(root, Cube, V(MapW * 0.5f, 0.005f, zc), V(240, 0.02f, z1 - z0), Mats.Tex(Tex.Cobbles, C(96, 94, 92), 0.35f, new Vector2(120, 4)), name: "Road"));
                var kerb = Mats.Tex(Tex.Stone, C(150, 146, 140), 0.15f, new Vector2(60, 1));
                foreach (float z in new[] { z0, z1 })
                    Part(root, Cube, V(MapW * 0.5f, 0.07f, z), V(240, 0.14f, 0.3f), kerb, name: "Kerb");
                var yellow = Mats.Lit(C(220, 180, 40), 0.3f);
                foreach (float z in new[] { z0 + 0.35f, z1 - 0.35f })
                    for (int k = 0; k < 2; k++)
                        NoShadow(Part(root, Cube, V(MapW * 0.5f, 0.02f, z + (k == 0 ? -0.05f : 0.05f)), V(240, 0.01f, 0.06f), yellow, name: "DoubleYellow"));
                for (int i = 0; i < 6; i++)   // a few bollards and drains
                    Part(root, Cylinder, W(80 + i * 230, 360) + V(0, 0.45f, 0), V(0.18f, 0.45f, 0.18f), Mats.Lit(C(20, 20, 22), 0.5f), name: "Bollard");
            }
            else if (L.ground == "sand")
            {
                var dune = Mats.Tex(Tex.Sand, C(214, 180, 128), 0.05f, new Vector2(6, 6));
                for (int i = 0; i < 40; i++)
                    NoShadow(Part(root, Sphere, V(Rf(-30, 70), -Rf(0.6f, 1.2f), Rf(-25, 45)), V(Rf(4, 12), Rf(1.6f, 2.8f), Rf(4, 10)), dune, name: "Ripple"));
                var scrub = Mats.Lit(C(110, 112, 60), 0.05f);
                for (int i = 0; i < 50; i++)
                    Part(root, Sphere, V(Rf(-10, 50), 0.12f, Rf(-6, 24)), V(Rf(0.3f, 0.7f), Rf(0.2f, 0.4f), Rf(0.3f, 0.7f)), scrub, name: "Scrub");
            }
            else if (L.ground == "graveyard")
            {
                var path = Mats.Tex(Tex.Cobbles, C(110, 104, 96), 0.3f, new Vector2(4, 30));
                NoShadow(Part(root, Cube, V(MapW * 0.5f, 0.006f, 3.2f), V(240, 0.02f, 3.2f), Mats.Tex(Tex.Cobbles, C(100, 96, 90), 0.3f, new Vector2(80, 2)), name: "Lane"));
                NoShadow(Part(root, Cube, W(880, 420) + V(0, 0.008f, 0), V(2.2f, 0.02f, 14f), path, V(0, 15, 0), "Path"));
                var moss = Mats.Lit(C(52, 66, 44), 0.05f);
                for (int i = 0; i < 90; i++)
                    NoShadow(Part(root, Sphere, V(Rf(-6, 46), 0.02f, Rf(-4, 22)), V(Rf(0.4f, 1.2f), 0.12f, Rf(0.4f, 1.2f)), moss, name: "Tuft"));
            }
            else   // blitz: rubble-strewn cobbles, puddles, craters
            {
                var puddle = Mats.Lit(C(30, 34, 40), 0.97f);
                for (int i = 0; i < 12; i++)
                    NoShadow(Part(root, Cylinder, V(Rf(1, 39), 0.012f, Rf(1, 17)), V(Rf(0.8f, 2.4f), 0.004f, Rf(0.6f, 1.6f)), puddle, name: "Puddle"));
                var scorch = Mats.Lit(C(30, 28, 26), 0.05f);
                for (int i = 0; i < 7; i++)
                    NoShadow(Part(root, Cylinder, V(Rf(2, 38), 0.01f, Rf(1, 16)), V(Rf(2, 3.5f), 0.004f, Rf(2, 3.5f)), scorch, name: "Scorch"));
                var bricks = Mats.Tex(Tex.Brick, C(140, 80, 64), 0.1f, new Vector2(0.5f, 0.5f));
                for (int i = 0; i < 60; i++)
                    Part(root, Cube, V(Rf(-2, 42), 0.06f, Rf(-2, 19)), V(0.22f, 0.1f, 0.11f), bricks, V(0, Rf(0, 180), 0), "Brick");
            }
        }

        // ------------------------------------------------------------------ obstacles
        static void Obstacle(Level L, Obstacle o, Transform root)
        {
            switch (o.kind)
            {
                case "shop": Shop(L, o, root); break;
                case "house": House(o, root); break;
                case "kirk": Kirk(o, root); break;
                case "tent": Tent(o, root); break;
                case "cave": Cave(o, root); break;
                case "tree": Tree(root, W(o.x, o.y), true); break;
                case "deadtree": DeadTree(root, W(o.x, o.y)); break;
                case "palm": Palm(root, W(o.x, o.y), true); break;
                case "rock": Rock(root, W(o.x, o.y), o.s, true); break;
                case "grave": Grave(root, W(o.x, o.y)); break;
                case "lamp": Lamp(root, W(o.x, o.y)); break;
                case "crate": Crate(root, W(o.x, o.y)); break;
                case "rubble": Rubble(root, W(o.x, o.y)); break;
                case "phonebox": Phonebox(root, W(o.x, o.y)); break;
                case "wall": Wall(o, root); break;
                case "sandbags": Sandbags(o, root); break;
                default: ExtraObstacle(L, o, root); break;
            }
        }

        static void Shop(Level L, Obstacle o, Transform root)
        {
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 6f);
            var g = Group(root, o.label, V(left + w * 0.5f, 0, front));
            bool bookshop = o.label.StartsWith("A.Z.");
            bool theatre = o.marquee;
            float h = bookshop ? 10.5f : theatre ? 12f : 8.5f + Rf(0f, 3f);
            Color[] bricks = { C(150, 86, 70), C(176, 150, 128), C(124, 74, 62), C(110, 96, 90) };
            Material walls = o.label == "Bank"
                ? Mats.Tex(Tex.Stone, C(196, 186, 168), 0.12f, new Vector2(w / 2.4f, h / 2.4f))
                : Mats.Tex(Tex.Brick, bookshop ? C(140, 88, 70) : bricks[R.Next(bricks.Length)], 0.1f, new Vector2(w / 2f, h / 2f));
            var trim = Mats.Lit(C(232, 226, 212), 0.3f);
            Part(g, Cube, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth), walls, name: "Walls");
            Part(g, Cube, V(0, h + 0.15f, depth * 0.5f), V(w + 0.3f, 0.3f, depth + 0.3f), trim, name: "Cornice");
            Part(g, Cube, V(0, h + 0.65f, 0.15f), V(w, 0.9f, 0.3f), walls, name: "Parapet");
            for (int k = 0; k < Mathf.Max(1, (int)(w / 4f)); k++)
                Part(g, Cube, V(-w * 0.5f + (k + 0.5f) * w / Mathf.Max(1, (int)(w / 4f)), h + 1.4f, depth * 0.6f), V(0.7f, 1.2f, 0.7f), walls, name: "Chimney");

            var frontM = Mats.Lit(Col(o.front), 0.55f);
            float doorX = bookshop ? 0f : w * 0.5f - 1.2f;
            // shopfront: pilasters, fascia with the name, windows and a door
            Part(g, Cube, V(0, 1.95f, -0.1f), V(w - 0.2f, 3.9f, 0.22f), frontM, name: "Shopfront");
            Part(g, Cube, V(0, 3.6f, -0.3f), V(w - 0.1f, 0.7f, 0.2f), frontM, name: "Fascia");
            for (int s = -1; s <= 1; s += 2)
                Part(g, Cube, V(s * (w * 0.5f - 0.15f), 2.0f, -0.32f), V(0.3f, 4.0f, 0.24f), frontM, name: "Pilaster");
            Text3D(g, o.label, V(0, 3.6f, -0.42f), 0.44f, bookshop ? C(236, 204, 120) : C(240, 230, 210));

            bool lit = night || bookshop || theatre;
            Material shopGlass = o.boarded ? Mats.Lit(C(40, 40, 44), 0.6f)
                               : lit ? Mats.Emissive(C(255, 222, 160), new Color(1.5f, 1.05f, 0.55f)) : Mats.Lit(C(130, 156, 170), 0.95f);
            float winW = bookshop ? (w - 2.6f) * 0.5f : w - 3.2f;
            foreach (float wx in bookshop ? new[] { -w * 0.25f - 0.35f, w * 0.25f + 0.35f } : new[] { -0.9f })
            {
                Part(g, Cube, V(wx, 1.75f, -0.24f), V(winW, 2.3f, 0.06f), shopGlass, name: "ShopWindow");
                int panes = Mathf.Max(2, (int)(winW / 0.6f));
                for (int k = 1; k < panes; k++)
                    Part(g, Cube, V(wx - winW * 0.5f + k * winW / panes, 1.75f, -0.29f), V(0.05f, 2.3f, 0.04f), frontM, name: "Glazing");
                Part(g, Cube, V(wx, 2.3f, -0.29f), V(winW, 0.05f, 0.04f), frontM, name: "Glazing");
                Part(g, Cube, V(wx, 0.42f, -0.3f), V(winW + 0.1f, 0.84f, 0.1f), frontM, name: "Stallriser");
                if (bookshop)   // shelves of books behind the glass
                {
                    Color[] spines = { C(120, 30, 30), C(30, 80, 50), C(40, 50, 110), C(90, 40, 90), C(150, 110, 40), C(60, 40, 30) };
                    for (int row = 0; row < 3; row++)
                        for (float bx = -winW * 0.5f + 0.15f; bx < winW * 0.5f - 0.1f; bx += 0.09f)
                            Part(g, Cube, V(wx + bx, 1.0f + row * 0.62f, 0.12f), V(0.07f, Rf(0.3f, 0.42f), 0.22f),
                                 Mats.Lit(spines[R.Next(spines.Length)], 0.3f), name: "Book");
                }
            }
            if (o.boarded)
            {
                var wood = Mats.Tex(Tex.Wood, C(156, 120, 82), 0.1f, new Vector2(2, 1));
                for (int k = 0; k < 4; k++)
                    Part(g, Cube, V(-0.9f, 0.9f + k * 0.5f, -0.33f), V(w - 2.6f, 0.32f, 0.05f), wood, V(0, 0, (k % 2 == 0 ? 4f : -5f)), "Boards");
                Text3D(g, "BUSINESS AS USUAL", V(-0.9f, 1.4f, -0.37f), 0.2f, C(250, 250, 240));
            }
            Part(g, Cube, V(doorX, 1.25f, -0.26f), V(1.15f, 2.5f, 0.06f), Mats.Lit(Col(o.front) * 0.6f, 0.5f), name: "Door");
            Part(g, Cube, V(doorX, 2.7f, -0.27f), V(1.15f, 0.35f, 0.05f), shopGlass, name: "Fanlight");
            Part(g, Sphere, V(doorX + 0.4f, 1.2f, -0.31f), Vector3.one * 0.08f, Mats.Lit(C(214, 172, 60), 0.9f, 1f), name: "Knob");
            NoShadow(Part(g, Cube, V(doorX, 0.06f, -0.5f), V(1.6f, 0.12f, 0.5f), Mats.Tex(Tex.Stone, C(160, 156, 150), 0.1f), name: "Step"));

            if (!o.boarded && !theatre)
            {
                int stripes = Mathf.Max(3, Mathf.RoundToInt((w - 0.6f) / 0.75f));
                float sw = (w - 0.6f) / stripes;
                var cream = Mats.Lit(C(236, 230, 214), 0.2f);
                for (int k = 0; k < stripes; k++)
                    Part(g, Cube, V(-w * 0.5f + 0.3f + (k + 0.5f) * sw, 3.05f, -0.95f), V(sw + 0.01f, 0.05f, 1.4f), k % 2 == 0 ? cream : frontM, V(-22, 0, 0), "Awning");
            }
            if (bookshop)   // hanging bracket sign
            {
                var sign = Pivot(g, V(w * 0.5f + 0.1f, 4.6f, -0.6f), "BracketSign");
                Part(sign, Cube, V(0, 0.45f, 0.3f), V(0.06f, 0.06f, 1.0f), Mats.Lit(C(30, 30, 30), 0.6f, 0.8f), name: "Bracket");
                Part(sign, Cube, V(0, 0f, 0.4f), V(0.06f, 0.75f, 0.75f), frontM, name: "Board");
                var face = Pivot(sign, V(-0.04f, 0, 0.4f), "Face");
                face.localRotation = Quaternion.Euler(0, 90, 0);
                Text3D(face, "Books", V(0, 0, 0), 0.18f, C(236, 204, 120));
                var lgo = new GameObject("ShopLight");
                lgo.transform.SetParent(g, false);
                lgo.transform.localPosition = V(0, 2.2f, -1.6f);
                var light = lgo.AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, 0.8f, 0.5f); light.range = 8f; light.intensity = night ? 4f : 1.2f;
            }
            if (theatre)   // marquee with bulbs
            {
                var marquee = Mats.Lit(C(28, 20, 22), 0.5f);
                Part(g, Cube, V(0, 4.6f, -1.3f), V(w * 0.8f, 0.9f, 2.4f), marquee, name: "Marquee");
                Text3D(g, "TONIGHT: THE GREAT FELL - MAGIC!", V(0, 4.6f, -2.52f), 0.26f, C(255, 236, 170));
                var bulb = Mats.Emissive(C(255, 236, 170), new Color(4f, 3.2f, 1.6f));
                for (float bx = -w * 0.4f + 0.2f; bx < w * 0.4f; bx += 0.4f)
                {
                    NoShadow(Part(g, Sphere, V(bx, 5.08f, -2.5f), Vector3.one * 0.09f, bulb, name: "Bulb"));
                    NoShadow(Part(g, Sphere, V(bx, 4.12f, -2.5f), Vector3.one * 0.09f, bulb, name: "Bulb"));
                }
                var lgo = new GameObject("MarqueeLight");
                lgo.transform.SetParent(g, false);
                lgo.transform.localPosition = V(0, 3f, -3f);
                var light = lgo.AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, 0.85f, 0.6f); light.range = 11f; light.intensity = 5f;
                foreach (float px in new[] { -w * 0.32f, w * 0.32f })
                {
                    Part(g, Cube, V(px, 1.6f, -0.3f), V(1.0f, 1.4f, 0.05f), Mats.Lit(C(220, 200, 150), 0.2f), name: "Poster");
                    Text3D(g, "FELL", V(px, 1.8f, -0.34f), 0.22f, C(120, 20, 20));
                }
            }

            int n = Mathf.Max(2, (int)(w / 2.2f));
            var frameM = trim;
            for (float y = 5.4f; y < h - 1.2f; y += 2.4f)
                for (int i = 0; i < n; i++)
                    SashWindow(g, V(-w * 0.5f + (i + 0.5f) * w / n, y, 0), 0.95f, 1.5f, frameM, Glass(night || bookshop, 0.5f), o.boarded && R.NextDouble() < 0.4);
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void House(Obstacle o, Transform root)
        {
            // The Resurrectionist: an old stone tavern with a slate roof and a hanging sign
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 6f), h = 6.2f;
            var g = Group(root, o.label, V(left + w * 0.5f, 0, front));
            var stone = Mats.Tex(Tex.Stone, Col(o.wall), 0.1f, new Vector2(w / 2.5f, h / 2.5f));
            var trim = Mats.Lit(C(70, 60, 52), 0.3f);
            Part(g, Cube, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth), stone, name: "Walls");
            MeshPart(g, Prism, V(0, h, depth * 0.5f), V(w + 0.6f, 3.2f, depth + 0.8f), Mats.Lit(Col(o.roof), 0.35f), name: "Roof");
            foreach (float cx in new[] { -w * 0.35f, w * 0.35f })
                Part(g, Cube, V(cx, h + 2.4f, depth * 0.5f), V(0.8f, 2.4f, 0.9f), stone, name: "Chimney");
            for (int i = 0; i < 4; i++)
            {
                float x = -w * 0.5f + (i + 0.5f) * w / 4f;
                SashWindow(g, V(x, 4.3f, 0), 0.9f, 1.2f, trim, Glass(true, 0.8f));
                if (Mathf.Abs(x) > 1.2f) SashWindow(g, V(x, 1.7f, 0), 1.1f, 1.3f, trim, Glass(true, 0.9f));
            }
            Part(g, Cube, V(0, 1.2f, -0.06f), V(1.3f, 2.4f, 0.1f), Mats.Tex(Tex.Wood, C(70, 46, 30), 0.3f), name: "Door");
            Part(g, Cube, V(0, 2.65f, -0.2f), V(w * 0.7f, 0.55f, 0.12f), Mats.Lit(C(30, 24, 20), 0.4f), name: "Fascia");
            Text3D(g, o.label, V(0, 2.65f, -0.28f), 0.36f, C(232, 200, 120));
            var sign = Pivot(g, V(1.6f, 3.3f, -0.6f), "TavernSign");
            Part(sign, Cube, V(0, 0.4f, 0.3f), V(0.05f, 0.05f, 0.9f), Mats.Lit(C(30, 30, 30), 0.6f, 0.8f), name: "Bracket");
            Part(sign, Cube, V(0, 0f, 0.4f), V(0.05f, 0.6f, 0.6f), Mats.Tex(Tex.Wood, C(90, 60, 40), 0.3f), name: "Board");
            var lgo = new GameObject("TavernLight");
            lgo.transform.SetParent(g, false);
            lgo.transform.localPosition = V(0, 2.4f, -1.4f);
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.7f, 0.4f); light.range = 9f; light.intensity = 4f;
            lgo.AddComponent<Flicker>().baseIntensity = 4f;
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void Kirk(Obstacle o, Transform root)
        {
            // Greyfriars Kirk: dark sandstone, buttresses, tall pointed windows and a squat tower
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 8f), h = 8f;
            var g = Group(root, o.label, V(left + w * 0.5f, 0, front));
            var stone = Mats.Tex(Tex.Stone, C(120, 112, 100), 0.08f, new Vector2(w / 2.5f, h / 2.5f));
            var slate = Mats.Lit(C(52, 56, 64), 0.35f);
            Part(g, Cube, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth), stone, name: "Nave");
            MeshPart(g, Prism, V(0, h, depth * 0.5f), V(w + 0.4f, 4.5f, depth + 0.6f), slate, name: "Roof");
            Part(g, Cube, V(-w * 0.5f + 2f, 6.5f, 1.6f), V(3.4f, 13f, 3.4f), stone, name: "Tower");
            for (int k = 0; k < 4; k++)
                Part(g, Cube, V(-w * 0.5f + 0.7f + k * 0.9f, 13.25f, 0.05f), V(0.5f, 0.5f, 0.3f), stone, name: "Battlement");
            var glassM = Mats.Emissive(C(70, 60, 50), night ? new Color(0.5f, 0.32f, 0.14f) : new Color(0.05f, 0.04f, 0.03f));
            for (int i = 0; i < 5; i++)
            {
                float x = -w * 0.5f + 4f + i * (w - 5f) / 5f;
                Part(g, Cube, V(x, 3.6f, -0.05f), V(1.0f, 3.2f, 0.08f), glassM, name: "Window");
                Part(g, Sphere, V(x, 5.2f, -0.05f), V(1.0f, 1.1f, 0.08f), glassM, name: "Arch");
                Part(g, Cube, V(x + (w - 5f) / 10f, 2.6f, -0.35f), V(0.5f, 5.2f, 0.7f), stone, name: "Buttress");
            }
            Part(g, Cube, V(-w * 0.5f + 2f, 1.6f, -0.08f), V(1.4f, 3.2f, 0.1f), Mats.Tex(Tex.Wood, C(60, 40, 28), 0.3f), name: "Door");
            Text3D(g, o.label, V(1.2f, 7.2f, -0.12f), 0.5f, C(220, 214, 190));
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void Tent(Obstacle o, Transform root)
        {
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 1.25f), h = 2.6f;
            var g = Group(root, "Tent", V(left + w * 0.5f, 0, front));
            var fabric = Mats.Tex(Tex.Cloth, Col(o.color), 0.1f, new Vector2(4, 4));
            MeshPart(g, Prism, V(0, 0, depth * 0.5f), V(w, h, depth + 0.6f), fabric, name: "Canvas");
            Part(g, Cube, V(0, 1.0f, -0.32f), V(1.1f, 2.0f, 0.04f), Mats.Lit(Col(o.color) * 0.45f, 0.1f), name: "Opening");
            var pole = Mats.Tex(Tex.Wood, C(120, 90, 60), 0.2f);
            foreach (float px in new[] { -w * 0.5f, w * 0.5f })
                Part(g, Cylinder, V(px, h * 0.5f + 0.2f, depth * 0.5f), V(0.08f, h * 0.5f + 0.2f, 0.08f), pole, name: "Pole");
            var rug = Mats.Tex(Tex.Tartan(C(150, 50, 40), C(200, 160, 80), C(40, 40, 60)), Color.white, 0.1f, new Vector2(2, 1));
            NoShadow(Part(g, Cube, V(0.4f, 0.01f, -1.0f), V(1.6f, 0.02f, 1.0f), rug, name: "Rug"));
            Part(g, Cylinder, V(-w * 0.35f, 0.35f, -0.8f), V(0.5f, 0.35f, 0.5f), Mats.Lit(C(170, 110, 70), 0.3f), name: "Pot");
            Solid(g, V(0, h * 0.5f, depth * 0.5f), V(w, h, depth));
        }

        static void Cave(Obstacle o, Transform root)
        {
            float left = o.x / PX, w = o.w / PX, front = FrontZ(o), depth = DepthOf(o, 4f);
            var g = Group(root, "Cave", V(left + w * 0.5f, 0, front));
            var rock = Mats.Tex(Tex.Rock, o.color.a > 0 ? Col(o.color) : C(178, 140, 104), 0.08f, new Vector2(3, 3));
            Part(g, Sphere, V(0, 1.2f, depth * 0.6f), V(w * 1.05f, 7.5f, depth * 1.3f + 2f), rock, name: "Hill");
            Part(g, Sphere, V(-w * 0.35f, 2.5f, depth * 0.7f), V(w * 0.6f, 6f, depth), rock, V(0, 0, 10), "Crag");
            Part(g, Sphere, V(w * 0.32f, 2.2f, depth * 0.8f), V(w * 0.55f, 5f, depth), rock, V(0, 0, -12), "Crag");
            Part(g, Sphere, V(0, 0.9f, -0.35f), V(2.6f, 3.4f, 1.2f), Mats.Lit(C(14, 10, 8), 0.0f), name: "Mouth");
            Text3D(g, "", V(0, 0, 0), 0.1f, Color.white);
            Solid(g, V(0, 2f, depth * 0.5f), V(w, 4f, depth));
        }

        static void Tree(Transform root, Vector3 p, bool collider)
        {
            float s = Rf(0.9f, 1.15f);
            var g = Group(root, "Tree", p);
            g.localRotation = Quaternion.Euler(0, Rf(0, 360), 0);
            var bark = Mats.Tex(Tex.Stone, C(110, 96, 80), 0.1f, new Vector2(1, 3));
            Part(g, Cylinder, V(0, 1.8f * s, 0), V(0.32f * s, 1.8f * s, 0.32f * s), bark, name: "Trunk");
            var leaves = new[] { Mats.Lit(C(58, 96, 44), 0.1f), Mats.Lit(C(70, 112, 50), 0.1f), Mats.Lit(C(50, 86, 38), 0.1f) };
            for (int k = 0; k < 6; k++)
                Part(g, Sphere, V(Rf(-1.1f, 1.1f) * s, (4.4f + Rf(-0.6f, 1f)) * s, Rf(-1.1f, 1.1f) * s), Vector3.one * Rf(1.8f, 2.6f) * s, leaves[k % 3], name: "Leaves");
            if (collider) Solid(g, V(0, 1.5f, 0), V(0.6f, 3f, 0.6f));
        }

        static void DeadTree(Transform root, Vector3 p)
        {
            var g = Group(root, "DeadTree", p);
            g.localRotation = Quaternion.Euler(0, Rf(0, 360), 0);
            var bark = Mats.Lit(C(52, 46, 42), 0.1f);
            Part(g, Cylinder, V(0, 1.6f, 0), V(0.28f, 1.6f, 0.28f), bark, V(0, 0, 3), "Trunk");
            for (int k = 0; k < 5; k++)
            {
                var b = Pivot(g, V(0, 2.2f + k * 0.4f, 0), "Branch");
                b.localRotation = Quaternion.Euler(Rf(-15, 15), k * 72f + Rf(-20, 20), Rf(35, 60));
                Part(b, Cylinder, V(0, 0.8f, 0), V(0.1f, 0.8f, 0.1f), bark, name: "Limb");
                var t = Pivot(b, V(0, 1.5f, 0), "Twig");
                t.localRotation = Quaternion.Euler(0, 0, Rf(-40, 40));
                Part(t, Cylinder, V(0, 0.4f, 0), V(0.05f, 0.4f, 0.05f), bark, name: "Twig");
            }
            Solid(g, V(0, 1.5f, 0), V(0.5f, 3f, 0.5f));
        }

        static void Palm(Transform root, Vector3 p, bool collider)
        {
            var g = Group(root, "Palm", p);
            g.localRotation = Quaternion.Euler(0, Rf(0, 360), 0);
            var bark = Mats.Tex(Tex.Wood, C(130, 104, 70), 0.1f, new Vector2(1, 4));
            float lean = Rf(4, 12);
            Vector3 top = Vector3.zero;
            for (int k = 0; k < 7; k++)
            {
                var seg = Pivot(g, top, "Segment");
                seg.localRotation = Quaternion.Euler(0, 0, lean * k * 0.4f);
                Part(seg, Cylinder, V(0, 0.4f, 0), V(0.3f - k * 0.02f, 0.42f, 0.3f - k * 0.02f), bark, name: "Trunk");
                top += seg.localRotation * V(0, 0.8f, 0);
            }
            var frond = Mats.Lit(C(70, 120, 50), 0.15f);
            for (int k = 0; k < 8; k++)
            {
                var f = Pivot(g, top, "Frond");
                f.localRotation = Quaternion.Euler(Rf(20, 45), k * 45f, 0);
                Part(f, Cube, V(0, 0, 1.2f), V(0.5f, 0.04f, 2.4f), frond, V(-10, 0, 0), "Leaf");
            }
            if (collider) Solid(g, V(0, 1.5f, 0), V(0.55f, 3f, 0.55f));
        }

        static void Rock(Transform root, Vector3 p, float s, bool collider)
        {
            var g = Group(root, "Rock", p);
            var rock = Mats.Tex(Tex.Rock, C(184, 152, 116), 0.1f, new Vector2(1.5f, 1.5f));
            Part(g, Sphere, V(0, 0.35f * s, 0), V(1.7f * s, 0.95f * s, 1.0f * s), rock, V(0, Rf(0, 360), Rf(-8, 8)), "Boulder");
            Part(g, Sphere, V(0.6f * s, 0.25f * s, 0.3f * s), V(0.9f * s, 0.6f * s, 0.7f * s), rock, V(0, Rf(0, 360), 0), "Stone");
            if (collider) Solid(g, V(0, 0.5f * s, 0), V(1.6f * s, 1f * s, 0.8f * s));
        }

        static void Grave(Transform root, Vector3 p)
        {
            var g = Group(root, "Grave", p);
            g.localRotation = Quaternion.Euler(Rf(-4, 4), Rf(-8, 8), Rf(-6, 6));
            var stone = Mats.Tex(Tex.Stone, C(150, 146, 136), 0.1f, new Vector2(0.4f, 0.5f));
            float h = Rf(0.8f, 1.2f);
            Part(g, Cube, V(0, h * 0.5f, 0.15f), V(0.75f, h, 0.14f), stone, name: "Headstone");
            Part(g, Cylinder, V(0, h, 0.15f), V(0.75f, 0.07f, 0.75f), stone, V(90, 0, 0), "Top");
            NoShadow(Part(g, Sphere, V(0, 0.02f, -0.6f), V(0.8f, 0.2f, 1.6f), Mats.Lit(C(58, 70, 48), 0.05f), name: "Mound"));
            if (R.NextDouble() < 0.4) Part(g, Cube, V(0, 0.08f, -0.6f), V(0.2f, 0.16f, 0.5f), stone, name: "Kerb");
        }

        static void Lamp(Transform root, Vector3 p)
        {
            // a Victorian gas lamp (lit at night)
            var g = Group(root, "Lamp", p);
            var iron = Mats.Lit(C(26, 30, 28), 0.5f, 0.6f);
            Part(g, Cylinder, V(0, 0.3f, 0), V(0.34f, 0.3f, 0.34f), iron, name: "Base");
            Part(g, Cylinder, V(0, 2.1f, 0), V(0.12f, 2.0f, 0.12f), iron, name: "Post");
            Part(g, Cube, V(0, 3.9f, 0), V(0.62f, 0.06f, 0.06f), iron, name: "Crossbar");
            var glow = night ? Mats.Emissive(C(255, 226, 150), new Color(3.2f, 2.4f, 1.0f)) : Mats.Lit(C(220, 220, 200), 0.9f);
            MeshPart(g, Loft(new[] { new Ring(0f, 0.16f, 0.16f), new Ring(0.55f, 0.27f, 0.27f) }, 6), V(0, 4.0f, 0), Vector3.one, glow, name: "Lantern");
            MeshPart(g, Loft(new[] { new Ring(0f, 0.3f, 0.3f), new Ring(0.22f, 0.05f, 0.05f) }, 6), V(0, 4.55f, 0), Vector3.one, iron, name: "Cap");
            if (night)
            {
                var lgo = new GameObject("LampLight");
                lgo.transform.SetParent(g, false);
                lgo.transform.localPosition = V(0, 4.1f, 0);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.5f); l.range = 12f; l.intensity = 6f;
                l.shadows = LightShadows.Soft;
                lgo.AddComponent<Flicker>().amount = 0.08f;
                lgo.GetComponent<Flicker>().baseIntensity = 6f;
            }
            Solid(g, V(0, 2.3f, 0), V(0.36f, 4.6f, 0.36f));
        }

        static void Crate(Transform root, Vector3 p)
        {
            var g = Group(root, "Crate", p);
            g.localRotation = Quaternion.Euler(0, Rf(-10, 10), 0);
            var wood = Mats.Tex(Tex.Wood, C(176, 132, 80), 0.15f);
            var edge = Mats.Lit(C(120, 84, 46), 0.15f);
            int stack = R.NextDouble() < 0.4 ? 2 : 1;
            for (int k = 0; k < stack; k++)
            {
                float s = k == 0 ? 1.1f : 0.8f, y = k == 0 ? 0.55f : 1.5f;
                var c = Pivot(g, V(0, y, 0), "Box");
                c.localRotation = Quaternion.Euler(0, k * 17f, 0);
                Part(c, Cube, Vector3.zero, V(s, s, s * 0.7f), wood, name: "Crate");
                for (int f = 0; f < 2; f++)
                {
                    var face = Pivot(c, Vector3.zero, "Face");
                    face.localRotation = Quaternion.Euler(0, f * 180, 0);
                    Part(face, Cube, V(0, 0, -s * 0.35f - 0.02f), V(s * 1.25f, 0.12f, 0.04f), edge, V(0, 0, 45), "Brace");
                    Part(face, Cube, V(0, s * 0.45f, -s * 0.35f - 0.02f), V(s, 0.1f, 0.05f), edge, name: "Edge");
                    Part(face, Cube, V(0, -s * 0.45f, -s * 0.35f - 0.02f), V(s, 0.1f, 0.05f), edge, name: "Edge");
                }
            }
            Solid(g, V(0, 0.6f * stack, 0), V(1.1f, 1.2f * stack, 0.8f));
        }

        static void Rubble(Transform root, Vector3 p)
        {
            var g = Group(root, "Rubble", p);
            var bricks = new[] { Mats.Tex(Tex.Brick, C(140, 80, 64), 0.1f, new Vector2(0.6f, 0.6f)), Mats.Tex(Tex.Stone, C(150, 146, 140), 0.1f) };
            Part(g, Sphere, V(0, 0.1f, 0), V(2.2f, 0.9f, 1.1f), bricks[0], name: "Heap");
            for (int k = 0; k < 14; k++)
                Part(g, Cube, V(Rf(-1f, 1f), Rf(0.1f, 0.5f), Rf(-0.5f, 0.5f)), V(Rf(0.2f, 0.6f), Rf(0.15f, 0.3f), Rf(0.15f, 0.4f)), bricks[k % 2],
                     V(Rf(0, 40), Rf(0, 180), Rf(0, 40)), "Chunk");
            Part(g, Cube, V(0.2f, 0.6f, 0), V(2.4f, 0.16f, 0.18f), Mats.Tex(Tex.Wood, C(70, 50, 36), 0.1f), V(0, 20, 18), "Beam");
            Solid(g, V(0, 0.4f, 0), V(1.9f, 0.8f, 0.8f));
        }

        static void Phonebox(Transform root, Vector3 p)
        {
            var g = Group(root, "Phonebox", p);
            var red = Mats.Lit(C(196, 30, 32), 0.6f);
            var pane = night ? Mats.Emissive(C(240, 240, 220), new Color(0.9f, 0.9f, 0.75f)) : Mats.Lit(C(200, 220, 230), 0.9f);
            Part(g, Cube, V(0, 1.3f, 0), V(1.05f, 2.6f, 1.05f), red, name: "Box");
            Part(g, Cube, V(0, 2.68f, 0), V(1.18f, 0.18f, 1.18f), red, name: "Roof");
            Part(g, Sphere, V(0, 2.78f, 0), V(1.05f, 0.32f, 1.05f), red, name: "Dome");
            for (int side = 0; side < 4; side++)
            {
                var face = Pivot(g, Vector3.zero, "Face");
                face.localRotation = Quaternion.Euler(0, side * 90, 0);
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 2; c++)
                        Part(face, Cube, V(-0.2f + c * 0.4f, 0.8f + r * 0.5f, -0.535f), V(0.32f, 0.42f, 0.02f), pane, name: "Pane");
                Part(face, Cube, V(0, 2.38f, -0.535f), V(0.9f, 0.18f, 0.02f), Mats.Lit(C(20, 20, 20), 0.4f), name: "Band");
                Text3D(face, "TELEPHONE", V(0, 2.38f, -0.55f), 0.1f, C(250, 250, 250));
            }
            Solid(g, V(0, 1.4f, 0), V(1.05f, 2.8f, 1.05f));
        }

        static void Wall(Obstacle o, Transform root)
        {
            var r = o.rect.Value;
            var c = W(r.x + r.w * 0.5f, r.y + r.h * 0.5f);
            float sx = r.w / PX, sz = r.h / PX;
            var g = Group(root, "Wall", c);
            Color col = Col(o.color);
            bool hedge = col.g > col.r * 1.1f;
            if (hedge)
            {
                Part(g, Cube, V(0, 0.65f, 0), V(sx, 1.3f, sz), Mats.Tex(Tex.Grass, C(60, 92, 44), 0.05f, new Vector2(sx, 1)), name: "Hedge");
                Part(g, Cube, V(0, 1.35f, 0), V(sx + 0.1f, 0.25f, sz + 0.1f), Mats.Tex(Tex.Grass, C(76, 110, 54), 0.05f, new Vector2(sx, 1)), name: "HedgeTop");
            }
            else
            {
                var stone = Mats.Tex(Tex.Stone, col, 0.08f, new Vector2(Mathf.Max(sx, sz) / 1.5f, 0.8f));
                Part(g, Cube, V(0, 0.75f, 0), V(sx, 1.5f, sz), stone, name: "Wall");
                Part(g, Cube, V(0, 1.55f, 0), V(sx + 0.12f, 0.12f, sz + 0.12f), Mats.Lit(col * 0.85f, 0.1f), name: "Coping");
            }
            Solid(g, V(0, 0.8f, 0), V(sx, 1.6f, sz));
        }

        static void Sandbags(Obstacle o, Transform root)
        {
            var r = o.rect.Value;
            var c = W(r.x + r.w * 0.5f, r.y + r.h * 0.5f);
            float sx = r.w / PX;
            var g = Group(root, "Sandbags", c);
            var bag = Mats.Tex(Tex.Cloth, C(160, 140, 100), 0.05f);
            for (int row = 0; row < 3; row++)
                for (float x = -sx * 0.5f + 0.3f + (row % 2) * 0.25f; x < sx * 0.5f - 0.2f; x += 0.55f)
                    Part(g, Capsule, V(x, 0.15f + row * 0.26f, 0), V(0.3f, 0.3f, 0.5f), bag, V(0, 0, 90), "Bag");
            Solid(g, V(0, 0.4f, 0), V(sx, 0.8f, 0.6f));
        }

        // ------------------------------------------------------------------ beyond the play area
        static void Backdrop(Level L, Transform root)
        {
            var g = Group(root, "Backdrop", Vector3.zero);
            float back = (Game.H - (Game.TopY - 20)) / PX;   // the back edge of the back-row buildings
            if (ExtraBackdrop(L, g, back))
            {
                Boss(L, g, back);
                return;
            }
            switch (L.ground)
            {
                case "street":
                case "blitz":
                {
                    bool blitz = L.ground == "blitz";
                    Color[] bricks = { C(120, 70, 58), C(150, 120, 100), C(96, 80, 74), C(160, 150, 136), C(110, 96, 90) };
                    // the far side of the street, behind the camera
                    for (float x = -24; x < 64; x += 0)
                    {
                        float bw = Rf(6, 10);
                        Block(g, V(x + bw * 0.5f, 0, -16f), V(bw - 0.2f, Rf(9, 14), 8), bricks[R.Next(bricks.Length)], V(0, 0, 1), true, blitz);
                        x += bw;
                    }
                    // side streets
                    for (float z = -12; z < back + 10; z += 0)
                    {
                        float bd = Rf(6, 9);
                        Block(g, V(-8f, 0, z + bd * 0.5f), V(8, Rf(9, 15), bd - 0.2f), bricks[R.Next(bricks.Length)], V(1, 0, 0), true, blitz);
                        Block(g, V(MapW + 8f, 0, z + bd * 0.5f), V(8, Rf(9, 15), bd - 0.2f), bricks[R.Next(bricks.Length)], V(-1, 0, 0), true, blitz);
                        z += bd;
                    }
                    // rooftops beyond
                    for (int i = 0; i < 26; i++)
                        Block(g, V(Rf(-20, 60), 0, back + Rf(9, 30)), V(Rf(6, 12), Rf(12, 26), Rf(6, 10)), bricks[R.Next(bricks.Length)], V(0, 0, -1), true, blitz);
                    if (blitz)
                    {
                        // St Paul's on the skyline, fires, smoke and searchlights
                        var stPauls = Group(g, "StPauls", V(MapW * 0.5f + 6, 0, back + 70));
                        var stone = Mats.Lit(C(70, 64, 60), 0.1f);
                        Part(stPauls, Cube, V(0, 12, 0), V(40, 24, 24), stone, name: "Body");
                        Part(stPauls, Cylinder, V(0, 30, 0), V(18, 6, 18), stone, name: "Drum");
                        Part(stPauls, Sphere, V(0, 38, 0), V(17, 16, 17), stone, name: "Dome");
                        Part(stPauls, Cylinder, V(0, 48, 0), V(2.2f, 3, 2.2f), stone, name: "Lantern");
                        for (int i = 0; i < 6; i++)
                        {
                            var p = V(Rf(-15, 55), Rf(8, 18), back + Rf(14, 34));
                            Fx.Fire(g, p, V(Rf(5, 9), 1, 3), 90f);
                            Fx.Smoke(g, p + V(0, 3, 0), V(6, 1, 3), 10f);
                            var lgo = new GameObject("FireGlow");
                            lgo.transform.SetParent(g, false);
                            lgo.transform.position = p + V(0, 2, -6);
                            var light = lgo.AddComponent<Light>();
                            light.type = LightType.Point; light.color = new Color(1f, 0.45f, 0.15f); light.range = 30f; light.intensity = 6f;
                            lgo.AddComponent<Flicker>().baseIntensity = 6f;
                        }
                        for (int i = 0; i < 4; i++)
                        {
                            var beam = Pivot(g, V(Rf(-10, 50), 0, back + Rf(20, 50)), "Searchlight");
                            beam.gameObject.AddComponent<Sweep>().Init(Rf(10, 30), Rf(0.15f, 0.35f), Rf(0, 6));
                            NoShadow(Part(beam, Cylinder, V(0, 45, 0), V(2.2f, 45, 2.2f), Mats.Glow(new Color(0.8f, 0.85f, 1f, 0.08f)), name: "Beam"));
                        }
                    }
                    break;
                }
                case "sand":
                {
                    var dune = Mats.Tex(Tex.Sand, C(214, 176, 124), 0.05f, new Vector2(8, 8));
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 2f, d = Rf(40, 70);
                        NoShadow(Part(g, Sphere, Center + V(Mathf.Cos(a) * d, -6, Mathf.Sin(a) * d), V(Rf(40, 70), Rf(14, 22), Rf(30, 50)), dune, name: "Dune"));
                    }
                    var mountain = Mats.Lit(C(150, 110, 90), 0.05f);
                    for (int i = 0; i < 8; i++)
                        NoShadow(Part(g, Sphere, V(Rf(-80, 120), -10, Rf(90, 130)), V(Rf(60, 100), Rf(40, 70), Rf(30, 50)), mountain, name: "Mountain"));
                    for (int i = 0; i < 16; i++)
                    {
                        var p = V(Rf(-25, 65), 0, Rf(-20, 45));
                        bool inside = p.x > -3 && p.x < MapW + 3 && p.z > -3 && p.z < back + 2;
                        if (!inside) Palm(g, p, false);
                    }
                    break;
                }
                case "graveyard":
                {
                    var stone = Mats.Tex(Tex.Stone, C(96, 90, 82), 0.08f, new Vector2(4, 6));
                    // Edinburgh tenements and, high on its rock, the castle
                    for (float x = -24; x < 64; x += 0)
                    {
                        float bw = Rf(7, 11);
                        var b = Group(g, "Tenement", V(x + bw * 0.5f, 0, -16f));
                        float h = Rf(12, 18);
                        Part(b, Cube, V(0, h * 0.5f, 0), V(bw - 0.2f, h, 8), stone, name: "Walls");
                        Solid(b, V(0, h * 0.5f, 0), V(bw - 0.2f, h, 8));
                        for (float y = 2f; y < h - 1; y += 2.6f)
                            for (float wx = -bw * 0.5f + 1f; wx < bw * 0.5f - 0.5f; wx += 1.8f)
                                Part(b, Cube, V(wx, y, 4.02f), V(0.8f, 1.2f, 0.05f), Glass(true, 0.35f), name: "Window");
                        x += bw;
                    }
                    for (float z = -12; z < back + 10; z += 0)
                    {
                        float bd = Rf(7, 10);
                        foreach (float x in new[] { -8.5f, MapW + 8.5f })
                        {
                            var b = Group(g, "Tenement", V(x, 0, z + bd * 0.5f));
                            float h = Rf(12, 18);
                            Part(b, Cube, V(0, h * 0.5f, 0), V(9, h, bd - 0.2f), stone, name: "Walls");
                            Solid(b, V(0, h * 0.5f, 0), V(9, h, bd - 0.2f));
                            float face = x < 0 ? 4.52f : -4.52f;
                            for (float y = 2f; y < h - 1; y += 2.6f)
                                for (float wz = -bd * 0.5f + 1f; wz < bd * 0.5f - 0.5f; wz += 1.8f)
                                    Part(b, Cube, V(face, y, wz), V(0.05f, 1.2f, 0.8f), Glass(true, 0.3f), name: "Window");
                        }
                        z += bd;
                    }
                    var rock = Mats.Lit(C(36, 38, 40), 0.05f);
                    NoShadow(Part(g, Sphere, V(MapW * 0.5f, -10, back + 90), V(140, 60, 60), rock, name: "CastleRock"));
                    var castle = Group(g, "Castle", V(MapW * 0.5f - 8, 18, back + 84));
                    var dark = Mats.Lit(C(40, 40, 46), 0.05f);
                    Part(castle, Cube, V(0, 6, 0), V(46, 12, 10), dark, name: "Ramparts");
                    foreach (float tx in new[] { -18f, -4f, 10f, 20f })
                        Part(castle, Cube, V(tx, 12, 0), V(5, Rf(8, 14), 6), dark, name: "Tower");
                    for (int i = 0; i < 10; i++)
                        Part(castle, Cube, V(Rf(-20, 20), Rf(4, 12), -5.1f), V(0.8f, 1.2f, 0.1f), Glass(true, 1f), name: "Window");
                    // a big low moon
                    NoShadow(Part(g, Sphere, V(MapW * 0.5f + 30, 70, back + 160), Vector3.one * 16, Mats.Emissive(C(230, 230, 210), new Color(1.6f, 1.6f, 1.5f)), name: "Moon"));
                    break;
                }
            }
            Boss(L, g, back);
            if (L.mood == "soho_night")
                NoShadow(Part(g, Sphere, V(MapW * 0.5f - 25, 60, back + 150), Vector3.one * 12, Mats.Emissive(C(230, 230, 210), new Color(1.5f, 1.5f, 1.4f)), name: "Moon"));
        }

        static void Block(Transform root, Vector3 baseCenter, Vector3 size, Color c, Vector3 face, bool windows, bool burnt)
        {
            var b = Group(root, "Block", baseCenter);
            var brick = Mats.Tex(Tex.Brick, burnt ? c * 0.6f : c, 0.1f, new Vector2(Mathf.Max(size.x, size.z) / 2f, size.y / 2f));
            Part(b, Cube, V(0, size.y * 0.5f, 0), size, brick, name: "Block");
            Solid(b, V(0, size.y * 0.5f, 0), size);
            Part(b, Cube, V(0, size.y + 0.15f, 0), V(size.x + 0.3f, 0.3f, size.z + 0.3f), Mats.Lit(c * 0.75f, 0.1f), name: "Roofline");
            if (!windows) return;
            float faceW = Mathf.Abs(face.x) > 0.5f ? size.z : size.x;
            float faceD = Mathf.Abs(face.x) > 0.5f ? size.x : size.z;
            var f = Pivot(b, face * (faceD * 0.5f), "Face");
            f.localRotation = Quaternion.LookRotation(-face);
            var frame = Mats.Lit(C(220, 214, 200), 0.3f);
            int cols = Mathf.Max(1, (int)(faceW / 2.2f));
            for (float y = 1.8f; y < size.y - 1.2f; y += 2.6f)
                for (int i = 0; i < cols; i++)
                {
                    var glass = burnt && R.NextDouble() < 0.15 ? Glass(false, 0, true) : Glass(night, 0.4f);
                    SashWindow(f, V(-faceW * 0.5f + (i + 0.5f) * faceW / cols, y, 0), 0.9f, 1.4f, frame, glass);
                }
        }

        // ------------------------------------------------------------------ pickups
        public static Transform Item(string kind, Transform parent)
        {
            var t = Pivot(parent, Vector3.zero, kind);
            var gold = Mats.Lit(C(230, 190, 70), 0.85f, 1f);
            switch (kind)
            {
                case "spark":
                {
                    var glow = Mats.Emissive(C(255, 236, 160), new Color(4f, 3.4f, 1.6f));
                    for (int k = 0; k < 4; k++)
                        NoShadow(Part(t, Cube, Vector3.zero, V(0.08f, 0.6f, 0.08f), glow, V(0, 0, k * 45f), "Ray"));
                    NoShadow(Part(t, Sphere, Vector3.zero, Vector3.one * 0.22f, glow, name: "Core"));
                    var lgo = new GameObject("SparkLight");
                    lgo.transform.SetParent(t, false);
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Point; l.color = new Color(1f, 0.9f, 0.6f); l.range = 3.5f; l.intensity = 2.5f;
                    break;
                }
                case "sovereign":
                    Part(t, Cylinder, Vector3.zero, V(0.42f, 0.025f, 0.42f), gold, V(90, 0, 0), "Coin");
                    Part(t, Cylinder, V(0, 0, -0.02f), V(0.3f, 0.01f, 0.3f), Mats.Lit(C(250, 214, 110), 0.9f, 1f), V(90, 0, 0), "Face");
                    break;
                case "wand":
                    Part(t, Cylinder, Vector3.zero, V(0.05f, 0.4f, 0.05f), Mats.Lit(C(16, 16, 18), 0.7f), V(0, 0, 40), "Wand");
                    foreach (float e in new[] { -0.36f, 0.36f })
                        Part(t, Cylinder, V(Mathf.Sin(-40 * Mathf.Deg2Rad) * e, Mathf.Cos(40 * Mathf.Deg2Rad) * e, 0), V(0.055f, 0.06f, 0.055f),
                             Mats.Lit(C(248, 248, 244), 0.6f), V(0, 0, 40), "Tip");
                    break;
                case "tophat":
                    Part(t, Cylinder, V(0, -0.18f, 0), V(0.62f, 0.02f, 0.62f), Mats.Lit(C(20, 20, 24), 0.4f), name: "Brim");
                    Part(t, Cylinder, V(0, 0.02f, 0), V(0.4f, 0.2f, 0.4f), Mats.Lit(C(20, 20, 24), 0.4f), name: "Crown");
                    Part(t, Cylinder, V(0, -0.1f, 0), V(0.41f, 0.04f, 0.41f), Mats.Lit(C(150, 30, 36), 0.4f), name: "Band");
                    break;
                case "cards":
                {
                    var white = Mats.Lit(C(250, 248, 240), 0.4f);
                    for (int k = 0; k < 4; k++)
                    {
                        Part(t, Cube, V(k * 0.05f - 0.08f, 0, k * 0.01f), V(0.26f, 0.38f, 0.008f), white, V(0, 0, -20 + k * 14), "Card");
                        Part(t, Sphere, V(k * 0.05f - 0.08f, 0.02f, k * 0.01f - 0.006f), V(0.06f, 0.06f, 0.004f),
                             Mats.Lit(k % 2 == 0 ? C(190, 30, 40) : C(30, 30, 34), 0.3f), name: "Pip");
                    }
                    break;
                }
                case "crepe":
                {
                    Part(t, Cylinder, V(0, -0.1f, 0), V(0.6f, 0.015f, 0.6f), Mats.Lit(C(250, 250, 250), 0.8f), name: "Plate");
                    var crepe = Mats.Lit(C(222, 170, 90), 0.3f);
                    Part(t, Capsule, V(0, -0.02f, -0.07f), V(0.13f, 0.22f, 0.13f), crepe, V(0, 0, 90), "Crepe");
                    Part(t, Capsule, V(0, -0.02f, 0.08f), V(0.13f, 0.22f, 0.13f), crepe, V(0, 10, 90), "Crepe");
                    var berry = Mats.Lit(C(210, 30, 40), 0.6f);
                    Part(t, Sphere, V(0.1f, 0.08f, 0), V(0.07f, 0.08f, 0.07f), berry, name: "Strawberry");
                    Part(t, Sphere, V(-0.06f, 0.08f, 0.03f), V(0.07f, 0.08f, 0.07f), berry, name: "Strawberry");
                    Part(t, Sphere, V(0.02f, 0.09f, -0.02f), V(0.1f, 0.07f, 0.1f), Mats.Lit(C(255, 252, 240), 0.4f), name: "Cream");
                    break;
                }
                default: ExtraItem(kind, t); break;
            }
            return t;
        }

        // ------------------------------------------------------------------ lighting
        /// <summary>Sets sky, sun, ambient light, fog and colour grade for the level. Returns the sun's base intensity.</summary>
        public static float ApplyAtmosphere(Level L, Light sun, ColorAdjustments grade)
        {
            Color skyTint, groundC, sunC, amSky, amEq, amGround, fogC, filter;
            float exposure, thick, sunI, fogStart, fogEnd, post;
            Vector3 sunRot;
            MoodFor(L.mood, out skyTint, out groundC, out exposure, out thick, out sunRot, out sunC, out sunI,
                    out amSky, out amEq, out amGround, out fogC, out fogStart, out fogEnd, out filter, out post);
            var sky = Mats.NewSky();
            sky.SetColor("_SkyTint", skyTint);
            sky.SetColor("_GroundColor", groundC);
            sky.SetFloat("_Exposure", exposure);
            sky.SetFloat("_AtmosphereThickness", thick);
            sky.SetFloat("_SunSize", night ? 0.0f : 0.035f);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            sun.transform.rotation = Quaternion.Euler(sunRot);
            sun.color = sunC;
            sun.intensity = sunI;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = amSky;
            RenderSettings.ambientEquatorColor = amEq;
            RenderSettings.ambientGroundColor = amGround;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(amEq * 0.8f);
            sh.AddDirectionalLight(Vector3.up, amSky * 0.6f, 1f);
            sh.AddDirectionalLight(Vector3.down, amGround * 0.5f, 1f);
            RenderSettings.ambientProbe = sh;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogC;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            if (grade != null)
            {
                grade.colorFilter.Override(filter);
                grade.postExposure.Override(post);
            }
            return sunI;
        }
    }

    /// <summary>Swings a searchlight beam back and forth across the sky.</summary>
    public class Sweep : MonoBehaviour
    {
        float tilt, speed, offset;

        public void Init(float tiltDeg, float spd, float off) { tilt = tiltDeg; speed = spd; offset = off; }

        void Update()
        {
            float a = Mathf.Sin(Time.time * speed + offset);
            transform.localRotation = Quaternion.Euler(tilt * 0.6f, a * 50f, a * tilt);
        }
    }

    public static class PostFx
    {
        /// <summary>A global volume with bloom, vignette, tonemapping and a colour grade; returns the grade.</summary>
        public static ColorAdjustments Create(Transform parent)
        {
            var go = new GameObject("Post Processing");
            if (parent) go.transform.SetParent(parent, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = p;
            var bloom = p.Add<Bloom>(true);
            bloom.intensity.Override(0.7f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.65f);
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.3f); vig.smoothness.Override(0.45f);
            var tm = p.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            var ca = p.Add<ColorAdjustments>(true);
            ca.saturation.Override(4f); ca.contrast.Override(10f); ca.colorFilter.Override(Color.white); ca.postExposure.Override(0f);
            return ca;
        }
    }
}
