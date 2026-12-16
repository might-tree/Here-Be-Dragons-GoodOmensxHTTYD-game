using System.Collections.Generic;
using UnityEngine;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>
    /// The sculpted build (as in the Season 1 game): one smooth skinned body melted together from soft shapes
    /// (SdfModel) over a skeleton of hips, thighs, knees, ankles, spine, shoulders, elbows, wrists and neck,
    /// plus a separately sculpted head with eye sockets, cheekbones, nose, lips, ears and a single mass of hair.
    /// Clothes are part of the same surface (painted regions, coat panels on their own bones), with generated
    /// fabric, skin and hair textures. Used for the characters whose look sets <see cref="HumanLook.sculpt"/>.
    /// </summary>
    public partial class HumanRig
    {
        readonly Transform[] wrist = new Transform[2], coatTail = new Transform[2];

        // sculpted meshes are shared between every copy of the same character
        static readonly Dictionary<string, (SdfModel.Result body, SdfModel.Result head, SdfModel.Result? hair)> meshCache =
            new Dictionary<string, (SdfModel.Result, SdfModel.Result, SdfModel.Result?)>();

        // With domain reload switched off, statics survive between Play sessions but the meshes they point at don't.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSculptCache() => meshCache.Clear();

        static bool Alive(SdfModel.Result r)
        {
            if (r.mesh == null || r.materials == null) return false;
            foreach (var m in r.materials) if (m == null) return false;
            return true;
        }

        bool Robe => L.coatStyle == CoatStyle.Robe || L.coatStyle == CoatStyle.Tunic;
        bool OpenCoat => L.coatStyle == CoatStyle.Jacket || L.coatStyle == CoatStyle.Long;
        float HeadF => L.headWidth / 0.8f;                          // head width relative to an average head
        const float HeadScale = 1.12f;
        float JawK => (0.85f + 0.3f * L.jaw) * (L.female ? 0.9f : 1f);

        // ------------------------------------------------------------------ skeleton
        void ConstructSculpted()
        {
            H = L.height;
            float u = H, B = L.build;
            bool fem = L.female;
            thighLen = 0.235f * u;
            shinLen = 0.205f * u;
            float footH = 0.035f * u;
            legLen = thighLen + shinLen + footH;
            float hipW = (fem ? 0.054f : 0.05f) * u * B;
            float upper = 0.17f * u, fore = 0.15f * u;
            hh = 0.13f * u;

            hips = Pivot(transform, V(0, legLen, 0), "Hips");
            spine = Pivot(hips, V(0, 0.03f * u, 0), "Spine");
            neck = Pivot(spine, V(0, 0.30f * u, 0), "Neck");
            head = Pivot(neck, V(0, 0.036f * u, 0.006f * u), "Head");
            head.localScale = Vector3.one * HeadScale;   // animated-film proportions: a slightly larger head
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                leg[i] = Pivot(hips, V(side * hipW, 0, 0), i == 0 ? "LegL" : "LegR");
                knee[i] = Pivot(leg[i], V(0, -thighLen, 0), "Knee");
                foot[i] = Pivot(knee[i], V(0, -shinLen, 0), "Foot");
                arm[i] = Pivot(spine, V(side * (fem ? 0.104f : 0.118f) * u * Mathf.Lerp(1f, B, 0.7f), (fem ? 0.256f : 0.262f) * u, 0), i == 0 ? "ArmL" : "ArmR");
                elbow[i] = Pivot(arm[i], V(0, -upper, 0), "Elbow");
                wrist[i] = Pivot(elbow[i], V(0, -fore - 0.012f * u, 0), "Wrist");
            }
            float tail = L.coatStyle switch
            {
                CoatStyle.Jacket => 0.11f * u,
                CoatStyle.Long => 0.3f * u * L.coatLength,
                CoatStyle.Robe => legLen - 0.01f * u,
                CoatStyle.Tunic => (thighLen * 0.6f + 0.03f * u) * L.coatLength,   // to mid-thigh
                _ => 0f,
            };
            if (tail > 0f)
                for (int i = 0; i < 2; i++)
                    coatTail[i] = Pivot(hips, V((i == 0 ? -1f : 1f) * hipW * 0.45f, 0.045f * u, 0), "CoatTail");

            var bones = new List<Transform> { hips, spine, neck };
            for (int i = 0; i < 2; i++) bones.AddRange(new[] { leg[i], knee[i], foot[i], arm[i], elbow[i], wrist[i] });
            if (tail > 0f) bones.AddRange(coatTail);

            float neckR = 0.031f * u * Mathf.Lerp(1f, B, 0.5f) * (fem ? 0.86f : 1f);

            // sculpt in a bind pose with the arms and legs held away from the body so they don't melt together
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                arm[i].localRotation = Quaternion.Euler(0, 0, side * 35f);
                leg[i].localRotation = Quaternion.Euler(0, 0, side * 5f);
            }

            if (L.id == null || !meshCache.TryGetValue(L.id, out var meshes) || !Alive(meshes.body) || !Alive(meshes.head) || (meshes.hair.HasValue && !Alive(meshes.hair.Value)))
            {
                // melted a little further together, with softer hair and fur, and smoothed: a sculpted, animated look
                var body = new SdfModel { blend = 1.3f, detail = 0.6f, smoothPasses = 3 };
                SculptBody(body, tail, upper, fore, footH, hipW, neckR);
                var headModel = new SdfModel { blend = 1.3f, detail = 0.65f, smoothPasses = 2 };
                // hair is its own shell over the scalp, so the hairline and fringe have clean edges
                var hairModel = new SdfModel { blend = 1.1f, detail = 0.5f, smoothPasses = 3, inflate = 0.014f * hh };
                SculptHead(headModel, neckR, hairModel);
                meshes = (body.Build(transform, bones.ToArray(), 0.004f * u, "Body_" + L.id),
                          headModel.Build(head, null, 0.0105f * hh, "Head_" + L.id),
                          hairModel.Empty ? (SdfModel.Result?)null : hairModel.Build(head, null, 0.0105f * hh, "Hair_" + L.id));
                if (L.id != null) meshCache[L.id] = meshes;
            }

            var bodyGo = new GameObject("Body");
            bodyGo.layer = gameObject.layer;
            bodyGo.transform.SetParent(transform, false);
            var smr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = meshes.body.mesh;
            smr.sharedMaterials = meshes.body.materials;
            smr.bones = bones.ToArray();
            smr.rootBone = hips;
            smr.localBounds = new Bounds(Vector3.zero, new Vector3(H, H * 1.4f, H));
            smr.quality = SkinQuality.Bone4;

            var headGo = new GameObject("HeadMesh");
            headGo.layer = gameObject.layer;
            headGo.transform.SetParent(head, false);
            headGo.AddComponent<MeshFilter>().sharedMesh = meshes.head.mesh;
            headGo.AddComponent<MeshRenderer>().sharedMaterials = meshes.head.materials;
            if (meshes.hair.HasValue)
            {
                var hairGo = new GameObject("HairMesh");
                hairGo.layer = gameObject.layer;
                hairGo.transform.SetParent(head, false);
                hairGo.AddComponent<MeshFilter>().sharedMesh = meshes.hair.Value.mesh;
                hairGo.AddComponent<MeshRenderer>().sharedMaterials = meshes.hair.Value.materials;
            }

            SculptedHeadDetails();
            SculptedNeckwear();
            if (L.pinkyRing)
                Part(wrist[1], Cylinder, V(0, -0.072f * u, -0.014f * u), V(0.018f * u, 0.004f * u, 0.014f * u), Mats.Lit(C(214, 172, 64), 0.9f, 1f), name: "PinkyRing");
            if (L.hat != HatStyle.None)
                BuildHat((x, f, z) => V(x, (f + 0.04f) * hh, z), 0.75f * hh * HeadF);
            if (L.halo)
            {
                haloT = Pivot(head, V(0, 1.32f * hh, -0.04f * hh), "Halo");
                haloY = haloT.localPosition.y;
                NoShadow(MeshPart(haloT, Torus(0.36f * hh, 0.022f * hh), Vector3.zero, Vector3.one,
                                  Mats.Emissive(C(255, 236, 170), new Color(3.2f, 2.8f, 1.6f)), name: "Ring"));
            }
            if (L.box) BuildBox(V(0, 0.07f * u, 0.075f * u * B + 0.16f));
            if (L.lantern) BuildLantern(wrist[1]);
            if (L.flies)
            {
                flies = new Transform[3];
                var black = Mats.Lit(C(14, 14, 14), 0.6f);
                for (int k = 0; k < 3; k++)
                {
                    flies[k] = Pivot(head, V(0, 0.9f * hh, 0), "Fly");
                    NoShadow(Part(flies[k], Sphere, Vector3.zero, V(0.012f, 0.009f, 0.016f), black, name: "Body"));
                }
            }

            for (int i = 0; i < 2; i++)
            {
                arm[i].localRotation = Quaternion.identity;
                leg[i].localRotation = Quaternion.identity;
            }
        }

        /// <summary>The cardboard box Gabriel turned up with, held in front of him.</summary>
        void BuildBox(Vector3 at)
        {
            var card = Mats.Lit(C(196, 156, 104), 0.15f);
            var bx = Pivot(spine, at, "Box");
            Part(bx, Cube, Vector3.zero, V(0.42f, 0.28f, 0.3f), card, name: "Carton");
            Part(bx, Cube, V(0, 0.142f, 0), V(0.43f, 0.006f, 0.06f), Mats.Lit(C(214, 196, 150), 0.4f), name: "Tape");
            for (int s = -1; s <= 1; s += 2)
                Part(bx, Cube, V(0, 0.15f, s * 0.11f), V(0.42f, 0.008f, 0.1f), Mats.Lit(C(212, 176, 124), 0.15f), V(s * 25f, 0, 0), "Flap");
            Part(bx, Cube, V(-0.08f, 0.02f, 0.152f), V(0.14f, 0.05f, 0.004f), Mats.Lit(C(40, 40, 40), 0.1f), name: "Label");
        }

        // ------------------------------------------------------------------ materials
        Material SkinM => Mats.Textured(L.skin, 0.4f, ProcTex.Kind.Skin, 4f, 0.06f);
        Material ShirtM => Mats.Textured(L.shirt, 0.25f, ProcTex.Kind.Cotton, 8f, 0.3f);
        bool DarkCoat => L.coat.maxColorComponent < 0.2f;
        float CoatShine => Robe ? 0.15f : DarkCoat ? 0.22f : 0.2f;
        Material CoatM => L.coatStyle == CoatStyle.None ? ShirtM
                        : L.coatTex == Tex.Pinstripe ? Mats.Tex(Tex.Pinstripe, L.coat * 1.3f, CoatShine, Vector2.one * 4f) : Mats.Textured(L.coat, CoatShine, ProcTex.Kind.Wool, 6f, 0.6f);
        Material VestM => L.vestTex != null ? Mats.Tex(L.vestTex, Color.white, 0.3f, Vector2.one * 1.5f)
                                            : Mats.Textured(L.vest, 0.35f, ProcTex.Kind.Wool, 5f, 0.5f);
        Material NeckM => L.neckTex != null ? Mats.Tex(L.neckTex, Color.white, 0.35f, Vector2.one * 1.5f) : Mats.Textured(L.neckColor, 0.45f, ProcTex.Kind.Cotton, 6f, 0.3f);
        Material HandM => L.gloves ? Mats.Textured(C(22, 20, 24), 0.5f, ProcTex.Kind.Leather, 3f, 0.4f) : SkinM;
        Material FurM => Mats.Textured(L.fur, 0.25f, ProcTex.Kind.Hair, 4f, 1f);
        static Material LeatherM(Color c) => Mats.Textured(c, 0.35f, ProcTex.Kind.Leather, 3f, 0.5f);
        static Material MetalM => Mats.Lit(C(150, 150, 156), 0.7f, 0.9f);

        // ------------------------------------------------------------------ body
        void SculptBody(SdfModel m, float tail, float upper, float fore, float footH, float hipW, float neckR)
        {
            float u = H, B = L.build;
            bool fem = L.female;
            float thighR = 0.038f * u * B * (B < 0.95f && !fem ? 0.85f : 1f), shinR = 0.029f * u * Mathf.Lerp(1f, B, 0.5f) * (fem ? 0.9f : 1f);
            float armR = 0.026f * u * Mathf.Lerp(1f, B, 0.6f) * (fem ? 0.86f : 1f);
            float wK = fem ? 0.88f : 1f;              // shoulders and chest
            bool coat = L.coatStyle != CoatStyle.None, robe = Robe, open = OpenCoat;

            var skinM = SkinM;
            var handM = HandM;
            var shirtM = ShirtM;
            var coatM = CoatM;
            var lapelM = !coat ? shirtM
                       : L.trimTex != null ? Mats.Tex(L.trimTex, Color.white, 0.3f, Vector2.one * 3f)
                       : DarkCoat ? Mats.Textured(L.coat + new Color(0.07f, 0.07f, 0.08f), 0.6f, ProcTex.Kind.Wool, 4f, 0.3f)
                       : Mats.Textured(L.coat * 0.8f, CoatShine + 0.15f, ProcTex.Kind.Wool, 4f, 0.4f);
            var vestM = L.showVest ? VestM : shirtM;
            var trouserM = L.bareLegs ? (Robe ? CoatM : skinM) : Mats.Textured(L.trousers, 0.2f, ProcTex.Kind.Wool, 6f, 0.5f);
            var torsoM = coat && !L.skirt ? coatM : shirtM;
            var gold = Mats.Lit(C(214, 172, 64), 0.9f, 1f);
            float belly = L.belly * 0.02f * u;

            // ---- pelvis and legs
            m.Ellipsoid(hips, V(0, 0.01f * u, 0), V(hipW + thighR * (fem ? 1.25f : 1.1f), 0.07f * u, 0.07f * u * B), trouserM, 0.02f * u);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                m.Ellipsoid(hips, V(side * hipW * 0.8f, -0.015f * u, -0.025f * u * B), V(0.052f * u * B, 0.06f * u, 0.05f * u * B), trouserM, 0.02f * u);
                m.Cone(leg[i], V(0, 0.01f * u, 0), V(0, -thighLen, 0), thighR * 1.1f, shinR * 1.05f, trouserM, 0.025f * u);
                float ankle = L.skinnyTie || fem || L.bareLegs ? 0.7f : 0.92f;    // skinny jeans or straight-cut trousers
                if (L.pegLeg && i == 0)
                {
                    // the trouser leg ends a little below the knee, strapped onto a metal prosthetic
                    m.Cone(knee[i], V(0, 0, 0), V(0, -shinLen * 0.36f, 0), shinR * 1.04f, shinR * 0.86f, trouserM, 0.015f * u);
                    m.Ellipsoid(knee[i], V(0, -0.2f * shinLen, -0.008f * u), V(shinR * 1.05f, shinLen * 0.2f, shinR * 1.1f), trouserM, 0.02f * u);
                    m.Ellipsoid(knee[i], V(0, -shinLen * 0.4f, 0), V(shinR * 0.95f, 0.016f * u, shinR * 0.95f), LeatherM(C(70, 50, 34)), 0.006f * u).Keep();
                    var metal = MetalM;
                    for (int s = -1; s <= 1; s += 2)
                        m.Cone(knee[i], V(s * 0.008f * u, -shinLen * 0.42f, 0.004f * u), V(s * 0.004f * u, -shinLen + 0.004f * u, 0.002f * u),
                               0.0065f * u, 0.0055f * u, metal, 0.003f * u).Keep();
                    m.Ellipsoid(knee[i], V(0, -shinLen * 0.7f, 0.004f * u), V(0.014f * u, 0.012f * u, 0.012f * u), metal, 0.004f * u).Keep();   // a sprung joint
                }
                else
                {
                    m.Cone(knee[i], V(0, 0, 0), V(0, -shinLen + 0.012f * u, 0), shinR * 1.04f, shinR * ankle, trouserM, 0.015f * u);
                    m.Ellipsoid(knee[i], V(0, -0.32f * shinLen, -0.008f * u), V(shinR * 1.05f, shinLen * 0.26f, shinR * 1.1f), trouserM, 0.02f * u);
                }
                SculptShoe(m, i, footH, shinR);
            }

            // ---- a belt with a silver buckle, seen between the open coat panels
            if (L.belt && !robe)
            {
                var beltM = Mats.Textured(C(20, 20, 22), 0.6f, ProcTex.Kind.Snake, 6f, 0.6f);
                var silver = Mats.Lit(C(190, 190, 196), 0.9f, 1f);
                m.PaintWhere(spine, beltM, p => p.z > 0.02f * u && Mathf.Abs(p.x) < 0.05f * u && p.y > -0.002f * u && p.y < 0.016f * u);
                m.PaintWhere(spine, silver, p => p.z > 0.02f * u && Mathf.Abs(p.x) < 0.012f * u && p.y > -0.002f * u && p.y < 0.017f * u);
            }

            // ---- coat panels (meeting at the back, parting at the front) or a robe, each half swinging with its leg
            if (tail > 0f)
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    if (robe)
                        m.Ellipsoid(coatTail[i], V(side * 0.012f * u, -tail * 0.7f, -0.006f * u), V(0.088f * u * B, tail * 0.95f, 0.1f * u * B), coatM, 0.02f * u)
                         .Clip(V(0, -1, 0), V(0, -tail, 0));
                    else
                    {
                        bool longCoat = L.coatStyle == CoatStyle.Long;
                        float top = 0.03f * u, flare = longCoat ? 1.0f : L.coatStyle == CoatStyle.Jacket ? 0.84f : 0.94f;
                        Vector3 pc = V(side * 0.026f * u * B, (top - tail) * 0.5f, -0.006f * u), half = V(0.052f * u * B * flare, (tail + top) * 0.5f, 0.076f * u * B * flare);
                        var rot = Quaternion.Euler(0, side * 10f, side * (longCoat ? 5f : 3f));
                        // the panel hugs the hips at the top and flares gently towards the hem, instead of jutting out in a corner
                        m.Box(coatTail[i], pc, half, 0.024f * u, coatM, 0.004f * u, rot.eulerAngles)
                         .Clip(V(side, 0.42f, 0), V(side * (pc.x * side + half.x * 0.45f), top, 0));
                        if (L.trimTex != null)   // a border down the opening edge and round the hem
                        {
                            var inv = Quaternion.Inverse(rot);
                            float pad = 0.008f * u, band = 0.016f * u;
                            m.PaintWhere(coatTail[i], lapelM, p =>
                            {
                                var q = inv * (p - pc);
                                if (Mathf.Abs(q.x) > half.x + pad || Mathf.Abs(q.y) > half.y + pad || Mathf.Abs(q.z) > half.z + pad) return false;
                                return q.y < -half.y + band || (q.z > half.z - band && -side * q.x > half.x - band);
                            });
                        }
                    }
                    if (L.studs)   // rows of metal studs on a leather skirt
                    {
                        var stud = Mats.Lit(C(120, 120, 128), 0.8f, 1f);
                        float step = 0.04f * u, hem = -(thighLen * 0.6f + 0.02f * u) * L.coatLength;
                        m.PaintWhere(coatTail[i], stud, p =>
                        {
                            if (p.y > -0.04f * u || p.y < hem) return false;
                            float row = p.y / step;
                            float a = Mathf.Repeat(row, 1f) - 0.5f;
                            // around the skirt by angle, so the studs stay round wherever the surface faces
                            float ang = Mathf.Atan2(p.x, p.z) * 0.11f * u / step;
                            float b = Mathf.Repeat(ang + (Mathf.FloorToInt(row) % 2 == 0 ? 0.5f : 0f), 1f) - 0.5f;
                            return a * a + b * b < 0.03f;
                        });
                    }
                }
            if (L.skirt)   // only the skirt is leather: the shirt shows above the belt
                m.PaintWhere(spine, shirtM, p => p.y > 0.035f * u && p.y < 0.24f * u);

            // ---- torso
            m.Ellipsoid(spine, V(0, 0.07f * u, belly * 0.3f), V((fem ? 0.076f : 0.094f) * u * B, 0.085f * u, 0.064f * u * B + belly * 0.5f), torsoM, 0.03f * u);
            if (belly > 0f) m.Ellipsoid(spine, V(0, 0.08f * u, 0.02f * u * B + belly * 0.5f), V(0.085f * u * B, 0.07f * u, 0.062f * u * B + belly * 0.4f), torsoM, 0.03f * u);
            m.Ellipsoid(spine, V(0, 0.185f * u, fem ? 0f : -0.004f * u), V(0.103f * u * B * wK, 0.095f * u, (fem ? 0.066f : 0.06f) * u * B), torsoM, 0.04f * u);
            if (fem)
                for (int s = -1; s <= 1; s += 2)
                    m.Ellipsoid(spine, V(s * 0.036f * u, 0.18f * u, 0.038f * u * B), V(0.04f * u, 0.036f * u, 0.032f * u), torsoM, 0.025f * u);
            float shR = 0.033f * u * Mathf.Lerp(1f, B, 0.5f) * (fem ? 0.85f : 1f);
            m.Cone(spine, V(-0.1f * u * B * wK, 0.255f * u, -0.005f * u), V(0.1f * u * B * wK, 0.255f * u, -0.005f * u), shR, shR, torsoM, 0.03f * u);

            // ---- a shaggy fur vest, open down the front (two halves, each clipped on a slant at the front)
            if (L.furVest)
            {
                var furM = FurM;
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Ellipsoid(spine, V(s * 0.018f * u * B, 0.165f * u, -0.004f * u + belly * 0.3f),
                                V(0.114f * u * B * wK, 0.122f * u, 0.074f * u * B + belly * 0.6f), furM, 0.01f * u)
                     .With(SdfModel.Disp.Curls, 0.0045f * u, 0.028f * u).Clip(V(-s, 0, 1.25f), 0.022f * u).Keep();
                    // the fur bunches up over each shoulder
                    m.Ellipsoid(spine, V(s * 0.085f * u * B * wK, 0.262f * u, -0.006f * u), V(0.05f * u, 0.03f * u, 0.052f * u * B), furM, 0.012f * u)
                     .With(SdfModel.Disp.Curls, 0.005f * u, 0.03f * u).Keep();
                }
            }
            if (L.flightSuit)
            {
                // Hiccup's riding armour: overlapping leather plates over the chest, a large layered pauldron on the left
                // shoulder, a smaller one on the right, and a strap with buckles across the chest
                var plate = LeatherM(Color.Lerp(L.coat, Color.black, 0.3f));
                var plateLight = LeatherM(Color.Lerp(L.coat, C(150, 110, 80), 0.25f));
                var strapM = LeatherM(C(36, 28, 22));
                for (int r = 0; r < 3; r++)
                    m.Ellipsoid(spine, V(0, (0.13f + r * 0.042f) * u, (0.046f - r * 0.002f) * u * B), V(0.082f * u * B * wK * (1f - r * 0.07f), 0.026f * u, 0.032f * u * B),
                                r % 2 == 0 ? plate : plateLight, 0.006f * u, V(-8f, 0, 0)).Keep();
                for (int k = 0; k < 2; k++)
                    m.Ellipsoid(spine, V(-(0.106f + k * 0.016f) * u * B * wK, (0.272f - k * 0.026f) * u, -0.004f * u), V((0.058f - k * 0.008f) * u, 0.026f * u, 0.058f * u),
                                k == 0 ? plate : plateLight, 0.006f * u, V(0, 0, 30f + k * 12f)).Keep();
                m.Ellipsoid(spine, V(0.108f * u * B * wK, 0.268f * u, -0.003f * u), V(0.044f * u, 0.02f * u, 0.046f * u), plate, 0.006f * u, V(0, 0, -28f)).Keep();
                m.PaintWhere(spine, strapM, p => p.z > 0.025f * u && Mathf.Abs(p.y - (0.2f * u - p.x * 0.85f)) < 0.011f * u && p.y > 0.08f * u);
                m.PaintWhere(spine, MetalM, p => p.z > 0.03f * u && Mathf.Abs(p.y - (0.2f * u - p.x * 0.85f)) < 0.009f * u && Mathf.Abs(p.x + 0.03f * u) < 0.008f * u);
                // a darker leather collar standing up round the neck
                m.Ellipsoid(spine, V(0, 0.29f * u, -0.004f * u), V(0.05f * u * B, 0.02f * u, 0.046f * u * B), plate, 0.008f * u).Keep();
            }
            if (L.shoulderPads)
                for (int s = -1; s <= 1; s += 2)
                    m.Ellipsoid(spine, V(s * 0.108f * u * B * wK, 0.268f * u, -0.002f * u), V(0.048f * u, 0.022f * u, 0.046f * u), LeatherM(C(92, 66, 44)), 0.006f * u,
                                V(0, 0, -s * 28f)).Keep();

            // ---- neck and collar
            m.Cone(neck, V(0, -0.03f * u, -0.004f * u), V(0, 0.05f * u, 0.004f * u), neckR, neckR * 0.94f, skinM, 0.02f * u);
            bool NearNeck(Vector3 p) => p.y > -0.06f * u && p.x * p.x + p.z * p.z < neckR * neckR * 2.2f;
            if (!robe)
            {
                m.PaintWhere(neck, shirtM, p => NearNeck(p) && p.y < (coat ? 0.012f : -0.004f) * u);
                m.Cone(neck, V(0, -0.025f * u, -0.003f * u), V(0, 0.012f * u, 0.003f * u), neckR * 1.18f, neckR * 1.1f, shirtM, 0.008f * u);
            }
            if (L.highCollar)
                m.Ellipsoid(neck, V(0, 0.012f * u, -0.012f * u), V(0.052f * u * B, 0.04f * u, 0.046f * u * B), coatM, 0.006f * u);
            else if (open)
                m.Ellipsoid(neck, V(0, -0.002f * u, -0.016f * u), V(0.05f * u * B * wK, 0.022f * u, 0.04f * u * B), lapelM, 0.006f * u);

            // ---- soft neckwear sculpted into the body so it drapes like cloth
            if (L.neck == NeckWear.Scarf && !robe)
            {
                var scarfM = NeckM;
                m.Ellipsoid(neck, V(0, -0.012f * u, 0.002f * u), V(neckR * 1.75f, 0.024f * u, neckR * 1.7f), scarfM, 0.008f * u)
                 .With(SdfModel.Disp.Curls, 0.003f * u, 0.03f * u).Keep();
                m.Ellipsoid(spine, V(-0.062f * u, 0.272f * u, 0.012f * u), V(0.052f * u, 0.03f * u, 0.048f * u), scarfM, 0.02f * u, V(0, 15f, 16f))
                 .With(SdfModel.Disp.Curls, 0.004f * u, 0.035f * u).Keep();
                m.Ellipsoid(spine, V(-0.03f * u, 0.262f * u, 0.045f * u), V(0.035f * u, 0.026f * u, 0.022f * u), scarfM, 0.015f * u, V(0, 0, 25f))
                 .With(SdfModel.Disp.Curls, 0.003f * u, 0.03f * u).Keep();
                m.Ellipsoid(spine, V(0.016f * u, 0.215f * u, 0.058f * u * B), V(0.026f * u, 0.065f * u, 0.009f * u), scarfM, 0.012f * u, V(-6, 0, -12f)).Keep();
            }
            if (L.neck == NeckWear.Bow && !robe)
            {
                var bowM = NeckM;
                m.Ellipsoid(neck, V(0, -0.018f * u, 0.036f * u), V(0.011f * u, 0.01f * u, 0.008f * u), bowM, 0.004f * u).Keep();
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Ellipsoid(neck, V(s * 0.024f * u, -0.016f * u, 0.032f * u), V(0.024f * u, 0.014f * u, 0.008f * u), bowM, 0.006f * u, V(0, -s * 20f, -s * 14f))
                     .With(SdfModel.Disp.Grooves, 0.0015f * u, 0.012f * u).Keep();
                    m.Ellipsoid(spine, V(s * 0.012f * u, 0.245f * u, 0.058f * u * B), V(0.011f * u, 0.042f * u, 0.005f * u), bowM, 0.006f * u, V(-10, 0, s * 12f)).Keep();
                }
            }

            // ---- costume detail painted onto the torso (spine space)
            if (open)
            {
                float yTop = 0.3f * u, wTop = 0.058f * u * B * wK;
                float y0 = L.belt ? 0.02f * u : L.coatStyle == CoatStyle.Jacket ? 0.1f * u : 0.035f * u;   // how far down the coat hangs open
                if (L.neck == NeckWear.Bow || L.neck == NeckWear.Ruffle || L.doubleBreasted) y0 = 0.13f * u;   // a suit jacket buttoned higher
                bool InV(Vector3 p) => p.z > 0.01f * u && p.y > y0 && p.y < yTop && Mathf.Abs(p.x) < wTop * (p.y - y0) / (yTop - y0);
                float Edge(float y) => wTop * (y - y0) / (yTop - y0);
                m.PaintWhere(spine, lapelM, p => p.z > 0.01f * u && p.y > 0.15f * u && p.y < yTop && Mathf.Abs(p.x) >= Edge(p.y) && Mathf.Abs(p.x) < Edge(p.y) + 0.024f * u * B);
                m.PaintWhere(spine, vestM, InV);
                if (L.showVest)
                    m.PaintWhere(spine, shirtM, p => p.z > 0.01f * u && p.y > 0.215f * u && Mathf.Abs(p.x) < 0.028f * u * B * (p.y - 0.215f * u) / (yTop - 0.215f * u));
                else
                    m.PaintWhere(spine, shirtM, InV);
                if (L.showVest && L.vestButtons)
                {
                    var button = L.watchChain ? gold : Mats.Lit(L.vest * 0.55f, 0.6f);
                    m.PaintWhere(spine, button, p =>
                    {
                        if (p.z < 0.01f * u || Mathf.Abs(p.x) > 0.006f * u) return false;
                        for (int k = 0; k < 4; k++)
                        {
                            float dy = p.y - (0.12f * u + k * 0.03f * u);
                            if (p.x * p.x + dy * dy < 0.0055f * u * 0.0055f * u) return true;
                        }
                        return false;
                    });
                }
                if (L.watchChain)
                    m.PaintWhere(spine, gold, p =>
                    {
                        if (p.z < 0.01f * u || p.x < 0f || p.x > 0.05f * u * B) return false;
                        float a = p.x / (0.05f * u * B);
                        return Mathf.Abs(p.y - (0.135f * u - Mathf.Sin(a * Mathf.PI) * 0.014f * u)) < 0.0028f * u && InV(p);
                    });
                if (L.neck == NeckWear.Tie)
                {
                    var tie = Mats.Lit(L.neckColor, 0.55f);
                    float tieTop = L.showVest && L.vestTex != null ? 0.215f * u : 0.13f * u;   // tucked into a tank top
                    if (L.skinnyTie)   // a long thin scarf-tie hanging loose to the belt
                        m.PaintWhere(spine, tie, p => p.z > 0.01f * u && p.y > 0.02f * u && p.y < yTop &&
                                                      Mathf.Abs(p.x - 0.006f * u - (yTop - p.y) * 0.03f) < 0.0035f * u);
                    else
                        m.PaintWhere(spine, tie, p => p.z > 0.01f * u && p.y > tieTop && p.y < yTop &&
                                                      Mathf.Abs(p.x - 0.004f * u) < 0.008f * u + (p.y < 0.16f * u ? 0f : 0.002f * u));
                }
                if (L.neck == NeckWear.Bow || L.doubleBreasted)   // the double-breasted jacket's buttons
                {
                    var btn = Mats.Lit(L.coat * 0.5f, 0.7f);
                    m.PaintWhere(spine, btn, p =>
                    {
                        if (p.z < 0.01f * u) return false;
                        for (int k = 0; k < 2; k++)
                            for (int s = -1; s <= 1; s += 2)
                            {
                                float dx = p.x - s * 0.026f * u, dy = p.y - (0.085f * u + k * 0.04f * u);
                                if (dx * dx + dy * dy < 0.005f * u * 0.005f * u) return true;
                            }
                        return false;
                    });
                }
            }
            if (robe && L.trimTex != null)
            {
                // woven bands running over the shoulders and down either side of the front to the hem
                var bandM = Mats.Tex(L.trimTex, Color.white, 0.2f, Vector2.one * 3f);
                bool Band(float x) => Mathf.Abs(x) > 0.026f * u * B && Mathf.Abs(x) < 0.05f * u * B;
                m.PaintWhere(spine, bandM, p => p.z > 0f && p.y > 0.02f * u && Band(p.x));
                m.PaintWhere(hips, bandM, p => p.z > 0f && p.y < 0.12f * u && p.y > -tail + 0.02f * u && Band(p.x));
            }
            if (robe && L.stole)
            {
                // a long stole falling from the left shoulder, its edges bordered with a gold zigzag
                var gold2 = Mats.Lit(C(206, 160, 70), 0.75f, 0.8f);
                Vector3 sc = V(-0.072f * u * B, -0.03f * u, 0.014f * u), sh = V(0.042f * u * B, 0.31f * u, 0.074f * u * B);
                m.Box(spine, sc, sh, 0.035f * u, coatM, 0.025f * u, V(0, 0, -3f)).Keep();
                float pad = 0.008f * u;
                m.PaintWhere(spine, gold2, p =>
                {
                    var q = p - sc;
                    if (Mathf.Abs(q.x) > sh.x + pad || Mathf.Abs(q.y) > sh.y + pad || Mathf.Abs(q.z) > sh.z + pad || q.y > 0.1f * u) return false;
                    float Zig(float t) => 0.008f * u + 0.012f * u * Mathf.Abs(Mathf.Repeat(t / (0.05f * u), 1f) * 2f - 1f);
                    float dBottom = q.y + sh.y, dInner = sh.x - q.x;
                    bool bottom = dBottom > Zig(q.x + q.z) && dBottom < Zig(q.x + q.z) + 0.008f * u;
                    bool inner = q.z > 0f && dInner > Zig(q.y) && dInner < Zig(q.y) + 0.008f * u;
                    return bottom || inner;
                });
            }
            if (robe)
            {
                // a soft V neckline, and a sash at the waist
                m.PaintWhere(spine, skinM, p => p.z > 0.02f * u && p.y > 0.26f * u && p.y < 0.36f * u && Mathf.Abs(p.x) < 0.035f * u * (p.y - 0.26f * u) / (0.04f * u));
                if (L.sash.a > 0f)
                {
                    var sashM = Mats.Textured(L.sash, 0.3f, ProcTex.Kind.Cotton, 6f, 0.5f);
                    m.PaintWhere(spine, sashM, p => p.y > 0.03f * u && p.y < 0.075f * u && Mathf.Abs(p.x) < 0.11f * u * B && Mathf.Abs(p.z) < 0.1f * u * B);
                }
                else if (L.belt)   // a broad leather belt with an iron buckle over a tunic
                {
                    var beltM = LeatherM(C(66, 46, 32));
                    float y0 = 0.008f * u, y1 = 0.036f * u;
                    m.PaintWhere(spine, beltM, p => p.y > y0 && p.y < y1 && Mathf.Abs(p.x) < 0.14f * u * B && Mathf.Abs(p.z) < 0.13f * u * B);
                    m.PaintWhere(spine, MetalM, p => p.y > y0 - 0.002f * u && p.y < y1 + 0.002f * u && p.z > 0.03f * u && Mathf.Abs(p.x) < 0.014f * u);
                }
            }

            // ---- arms and hands
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                m.Cone(arm[i], V(0, 0.005f * u, 0), V(0, -upper, 0), armR * 1.02f, armR * 0.86f, torsoM, 0.03f * u);
                m.Cone(elbow[i], V(0, 0, 0), V(0, -fore, 0), armR * 0.88f, armR * (robe ? 1.0f : 0.66f), torsoM, 0.012f * u);
                if (open)
                {
                    var cuff = L.watchChain || L.neck == NeckWear.Bow || L.neck == NeckWear.Ruffle ? shirtM : lapelM;
                    m.PaintWhere(elbow[i], cuff, p => p.y < -fore + 0.016f * u && p.y > -fore - 0.004f * u && p.x * p.x + p.z * p.z < armR * armR * 1.6f);
                }

                if (L.hookHand && i == 0)
                {
                    // Gobber's hook: a leather cuff over the stump and a curved iron hook
                    var iron = MetalM;
                    m.Cone(wrist[i], V(0, 0.02f * u, 0), V(0, -0.02f * u, 0), armR * 0.85f, armR * 0.8f, LeatherM(C(70, 50, 34)), 0.006f * u).Keep();
                    m.Cone(wrist[i], V(0, -0.02f * u, 0), V(0, -0.06f * u, 0.004f * u), 0.006f * u, 0.006f * u, iron, 0.003f * u).Keep();
                    m.Cone(wrist[i], V(0, -0.06f * u, 0.004f * u), V(0, -0.085f * u, 0.022f * u), 0.006f * u, 0.005f * u, iron, 0.002f * u).Keep();
                    m.Cone(wrist[i], V(0, -0.085f * u, 0.022f * u), V(0, -0.074f * u, 0.04f * u), 0.005f * u, 0.002f * u, iron, 0.002f * u).Keep();
                    continue;
                }
                // hand: palm faces the body, thumb forward
                float hk = fem ? 0.9f : 1f;
                m.Cone(wrist[i], V(0, 0.012f * u, 0), V(0, -0.018f * u, 0), armR * 0.6f, armR * 0.62f, handM, 0.008f * u);
                m.Box(wrist[i], V(0, -0.04f * u, 0.002f * u), V(0.0085f * u, 0.024f * u * hk, 0.021f * u * hk), 0.0075f * u, handM, 0.01f * u);
                m.Box(wrist[i], V(-side * 0.002f * u, -0.078f * u * hk, 0), V(0.0065f * u, 0.024f * u * hk, 0.019f * u * hk), 0.006f * u, handM, 0.006f * u, V(0, 0, side * 6f))
                 .With(SdfModel.Disp.Grooves, 0.001f * u, 0.0095f * u);
                m.Cone(wrist[i], V(-side * 0.004f * u, -0.028f * u, 0.019f * u * hk), V(-side * 0.007f * u, -0.058f * u * hk, 0.029f * u * hk), 0.0068f * u, 0.0055f * u, handM, 0.005f * u);
            }
        }

        void SculptShoe(SdfModel m, int i, float footH, float shinR)
        {
            float u = H;
            var f = foot[i];
            var sole = Mats.Lit(C(30, 24, 20), 0.3f);
            float fk = L.female ? 0.88f : 1f;
            if (L.pegLeg && i == 0)
            {
                // the prosthetic foot: a flat metal plate with a raised heel, on a short ankle post
                var metal = MetalM;
                m.Cone(f, V(0, 0.006f * u, 0), V(0, -footH + 0.012f * u, 0.006f * u), 0.009f * u, 0.011f * u, metal, 0.004f * u);
                m.Box(f, V(0, -footH + 0.006f * u, 0.03f * u), V(0.022f * u, 0.005f * u, 0.07f * u), 0.004f * u, metal, 0.005f * u);
                m.Box(f, V(0, -footH + 0.006f * u, -0.02f * u), V(0.018f * u, 0.009f * u, 0.016f * u), 0.004f * u, sole, 0.004f * u);
                return;
            }
            if (L.furBoots)
                m.Ellipsoid(knee[i], V(0, -shinLen + 0.07f * u, 0), V(shinR * 1.3f, 0.03f * u, shinR * 1.35f), FurM, 0.006f * u)
                 .With(SdfModel.Disp.Curls, 0.004f * u, 0.026f * u).Keep();
            switch (L.shoeStyle)
            {
                case ShoeStyle.Pointed:   // snakeskin boots
                {
                    var snake = Mats.Textured(Color.white, 0.72f, ProcTex.Kind.Snake, 3f, 1f);
                    m.Cone(f, V(0, 0.002f * u, -0.02f * u), V(0, -footH * 0.55f, 0.118f * u), 0.026f * u, 0.01f * u, snake, 0.012f * u);
                    m.Box(f, V(0, -footH + 0.012f * u, -0.034f * u), V(0.017f * u, 0.012f * u, 0.016f * u), 0.003f * u, sole, 0.003f * u);
                    m.Box(f, V(0, -footH + 0.004f * u, 0.045f * u), V(0.021f * u, 0.004f * u, 0.068f * u), 0.003f * u, sole, 0.003f * u);
                    break;
                }
                case ShoeStyle.Sandal:
                {
                    var skin = SkinM;
                    var leather = Mats.Textured(C(120, 80, 46), 0.3f, ProcTex.Kind.Leather, 2f, 0.4f);
                    m.Cone(f, V(0, -0.002f * u, -0.018f * u), V(0, -footH * 0.55f, 0.085f * u), 0.024f * u, 0.019f * u, skin, 0.012f * u);
                    m.Box(f, V(0, -footH + 0.004f * u, 0.032f * u), V(0.026f * u, 0.004f * u, 0.074f * u), 0.003f * u, leather, 0.002f * u);
                    m.PaintWhere(f, leather, p => Mathf.Abs(p.x) < 0.04f * u && p.y < 0.03f * u && p.y > -0.05f * u && p.z > -0.05f * u && p.z < 0.13f * u &&
                                                  (Mathf.Abs(p.z - 0.045f * u) < 0.006f * u || Mathf.Abs(p.y + 0.002f * u) < 0.004f * u));
                    break;
                }
                case ShoeStyle.Trainer:
                {
                    var white = Mats.Textured(L.shoes, 0.3f, ProcTex.Kind.Cotton, 4f, 0.3f);
                    m.Cone(f, V(0, -0.003f * u, -0.022f * u), V(0, -footH * 0.4f, 0.088f * u), 0.029f * u, 0.025f * u, white, 0.012f * u);
                    m.Box(f, V(0, -footH + 0.009f * u, 0.032f * u), V(0.03f * u, 0.009f * u, 0.077f * u), 0.007f * u, Mats.Lit(C(230, 226, 214), 0.2f), 0.004f * u);
                    break;
                }
                default:
                {
                    bool boot = L.shoeStyle == ShoeStyle.Boot;
                    var leather = Mats.Textured(L.shoes, boot ? 0.35f : 0.8f, ProcTex.Kind.Leather, 2f, 0.4f);
                    if (boot) m.Cone(knee[i], V(0, -shinLen + 0.065f * u, 0), V(0, -shinLen, 0), shinR * 0.98f, shinR * 0.92f, leather, 0.008f * u);
                    m.Cone(f, V(0, (boot ? 0.008f : -0.002f) * u, -0.02f * u), V(0, -footH * 0.45f, 0.09f * u * fk), 0.027f * u * fk, 0.022f * u * fk, leather, 0.012f * u);
                    m.Box(f, V(0, -footH + 0.006f * u, 0.034f * u * fk), V(0.026f * u * fk, 0.006f * u, 0.077f * u * fk), 0.004f * u, sole, 0.004f * u);
                    m.Box(f, V(0, -footH + 0.01f * u, -0.03f * u), V(0.022f * u * fk, 0.01f * u, 0.018f * u), 0.003f * u, sole, 0.003f * u);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ head
        void SculptHead(SdfModel m, float neckR, SdfModel hairModel)
        {
            float f = HeadF, jaw = JawK;
            bool fem = L.female;
            var skinM = SkinM;
            var hairM = Mats.Textured(L.hair, 0.4f, ProcTex.Kind.Hair, 3f, 0.35f);
            var hairDark = Mats.Textured(L.hair * 0.85f, 0.35f, ProcTex.Kind.Hair, 3f, 0.35f);
            var hairLight = Mats.Textured(Color.Lerp(L.hair, Color.white, 0.15f), 0.45f, ProcTex.Kind.Hair, 3f, 0.35f);
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z) * hh;
            var h = head;

            // ---- skull, face, cheekbones, jaw, chin, neck
            m.Ellipsoid(h, P(0, 0.62f, -0.03f), P(0.37f * f, 0.39f, 0.43f), skinM, 0f);
            // the face is narrower than the skull and tapers down to the chin (tight blends, so nothing puffs out)
            m.Ellipsoid(h, P(0, 0.42f, 0.07f), P(0.27f * f, 0.35f, 0.35f), skinM, 0.055f * hh);
            m.Ellipsoid(h, P(0, 0.24f, 0.13f), P(0.19f * f * jaw, 0.13f, 0.215f), skinM, 0.06f * hh);
            for (int s = -1; s <= 1; s += 2)   // jawline: from the angle below the ear, in and down to the chin
                m.Cone(h, P(s * 0.215f * f * jaw, 0.29f, -0.01f), P(s * 0.06f * jaw, 0.12f, 0.25f), 0.045f * hh, 0.04f * hh, skinM, 0.05f * hh);
            m.Ellipsoid(h, P(0, 0.11f + (1f - L.chin) * 0.02f, 0.27f), P(0.095f * jaw, 0.08f, 0.07f + L.chin * 0.012f), skinM, 0.06f * hh);
            m.Ellipsoid(h, P(0, 0.285f, 0.3f), P(0.1f, 0.075f, 0.085f), skinM, 0.05f * hh);   // the soft swell around the mouth
            float cheekK = 0.85f + L.cheek * 0.3f;
            for (int s = -1; s <= 1; s += 2)   // high, flat cheekbones rather than round cheeks
                m.Ellipsoid(h, P(s * 0.19f * f, 0.485f, 0.225f), P(0.085f * cheekK, 0.05f, 0.065f), skinM, 0.06f * hh, V(0, 0, -s * 12f));
            m.Ellipsoid(h, P(0, 0.665f, 0.30f), P(0.28f * f, fem ? 0.04f : 0.05f, fem ? 0.06f : 0.07f), skinM, 0.06f * hh);   // brow ridge
            m.Cone(h, P(0, -0.34f, -0.04f), P(0, 0.25f, 0f), neckR * 0.94f, neckR, skinM, 0.1f * hh);
            bool ears = L.hairStyle != HairStyle.LongWavy;
            if (ears)
                for (int s = -1; s <= 1; s += 2)
                    m.Ellipsoid(h, P(s * 0.36f * f, 0.5f, -0.02f), P(0.035f, 0.1f, 0.06f), skinM, 0.02f * hh, V(0, -s * 15f, s * 6f));

            // ---- eye sockets, lids, brows
            float ex = 0.145f * f, ey = 0.56f, ez = 0.325f;
            for (int s = -1; s <= 1; s += 2)
                m.Carve(h, P(s * ex, ey, ez + 0.05f), P(0.075f, 0.06f, 0.06f), 0.04f * hh);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Ellipsoid(h, P(s * ex, ey + 0.043f, ez + 0.011f), P(0.062f, 0.026f, 0.05f), skinM, 0.015f * hh, V(-10, 0, 0));
                m.Ellipsoid(h, P(s * ex, ey - 0.046f, ez + 0.002f), P(0.055f, 0.02f, 0.045f), skinM, 0.015f * hh);
            }
            // the brows and lips are separate moving parts (see BuildFace), so the face can change expression

            // ---- nose and mouth
            bool longNose = L.jaw < 0.5f && !fem;
            float nk = fem ? 0.85f : 1f;
            m.Cone(h, P(0, 0.58f, 0.355f), P(0, longNose ? 0.41f : 0.43f, longNose ? 0.45f : 0.44f), 0.028f * hh * nk, 0.038f * hh * nk, skinM, 0.03f * hh);
            for (int s = -1; s <= 1; s += 2)
                m.Ellipsoid(h, P(s * 0.042f * nk, longNose ? 0.395f : 0.405f, 0.405f), P(0.032f * nk, 0.026f, 0.032f), skinM, 0.02f * hh);

            if (L.rosy)   // rosy cheeks, fading out in steps so there's no hard edge
                for (int ring = 2; ring >= 0; ring--)
                {
                    float rr = 0.05f + ring * 0.022f;
                    var rosyM = Mats.Textured(Color.Lerp(L.skin, C(232, 150, 140), 0.24f - ring * 0.07f), 0.4f, ProcTex.Kind.Skin, 4f, 0.06f);
                    m.PaintWhere(h, rosyM, p =>
                    {
                        var q = p / hh;
                        float dx = Mathf.Abs(q.x) - 0.17f * f, dy = (q.y - 0.42f) * 1.2f;
                        return q.z > 0.2f && dx * dx + dy * dy < rr * rr;
                    });
                }
            if (L.freckles)   // a dusting of freckles over the nose and cheeks
            {
                var freckleM = Mats.Lit(Color.Lerp(L.skin, C(150, 84, 50), 0.28f), 0.35f);
                m.PaintWhere(h, freckleM, p =>
                {
                    var q = p / hh;
                    if (q.z < 0.28f || Mathf.Abs(q.x) > 0.27f * f || q.y < 0.36f || q.y > 0.53f) return false;
                    float n = Mathf.Sin(q.x * 191f + 1.3f) * Mathf.Sin(q.y * 233f + 0.4f) * Mathf.Sin(q.z * 157f + 2.1f);
                    return n > 0.78f;
                });
            }
            if (L.stubble)   // a light shadow of stubble over the jaw and top lip, fading out in steps towards the cheeks
                for (int step = 2; step >= 0; step--)
                {
                    float top = 0.33f + step * 0.025f;
                    var stubbleM = Mats.Textured(Color.Lerp(L.skin, L.hair, 0.05f + (2 - step) * 0.05f), 0.3f, ProcTex.Kind.Skin, 4f, 0.3f);
                    m.PaintWhere(h, stubbleM, p =>
                    {
                        var q = p / hh;
                        if (Mathf.Abs(q.x) < 0.085f && q.y > 0.235f && q.y < 0.31f && q.z > 0.3f) return false;   // the lips
                        return q.y < top - Mathf.Abs(q.x) * 0.3f && q.y > 0.02f && q.z > 0.02f;
                    });
                }
            if (L.tattoo)   // the little serpent by his left ear
            {
                var ink = Mats.Lit(C(40, 40, 50), 0.3f);
                m.PaintWhere(h, ink, p =>
                {
                    var q = p / hh;
                    if (q.x > -0.27f * f || q.y < 0.36f || q.y > 0.48f) return false;
                    float zc = 0.22f + 0.018f * Mathf.Sin((0.48f - q.y) / 0.03f * 1.6f);
                    return Mathf.Abs(q.z - zc) < 0.008f;
                });
            }

            if (L.beard)
            {
                // a full, wavy beard from the cheeks down over the throat, with a moustache above the lip
                m.Ellipsoid(h, P(0, 0.2f, 0.13f), P(0.3f * f, 0.2f, 0.26f), hairM, 0.04f * hh).With(SdfModel.Disp.Curls, 0.02f * hh, 0.14f * hh)
                 .Clip(V(0, 1, 0), P(0, 0.42f, 0));
                m.Ellipsoid(h, P(0, 0.02f, 0.22f), P(0.22f * f, 0.22f, 0.18f), hairM, 0.06f * hh).With(SdfModel.Disp.Curls, 0.025f * hh, 0.16f * hh);
                m.Ellipsoid(h, P(0, -0.16f, 0.2f), P(0.16f * f, 0.16f, 0.12f), hairDark, 0.06f * hh).With(SdfModel.Disp.Curls, 0.02f * hh, 0.15f * hh);
                for (int s = -1; s <= 1; s += 2)
                    m.Ellipsoid(h, P(s * 0.07f, 0.335f, 0.385f), P(0.085f, 0.026f, 0.032f), hairM, 0.015f * hh, V(0, 0, -s * 14f))
                     .With(SdfModel.Disp.Strands, 0.004f * hh, Mathf.PI * 2f / 80f);
            }

            // ---- hair, sculpted as one mass with curls, strands or comb lines in it
            float strands = Mathf.PI * 2f / 40f;
            m = hairModel;
            if (L.goatee)   // a scruffy tuft of beard on the point of the chin
                m.Ellipsoid(h, P(0, 0.03f, 0.31f), P(0.055f, 0.085f, 0.05f), hairM, 0.03f * hh, V(25, 0, 0)).With(SdfModel.Disp.Strands, 0.006f * hh, strands);
            switch (L.hairStyle)
            {
                case HairStyle.Quiff:
                {
                    // short, close and a shade darker at the back and sides; on top, a quiff combed up off the forehead
                    // to a peak at the front, sloping away as it's swept back, rolling over to one side
                    m.Ellipsoid(h, P(0, 0.64f, -0.05f), P(0.375f * f, 0.37f, 0.435f), hairDark, 0.03f * hh)
                     .With(SdfModel.Disp.Grooves, 0.003f * hh, 0.04f * hh).Clip(V(0, -1, 0.7f), P(0, 0.88f, 0.3f));
                    m.Ellipsoid(h, P(0.01f, 0.9f, -0.1f), P(0.3f * f, 0.1f, 0.32f), hairM, 0.08f * hh, V(10, 0, -4))       // the top, combed back
                     .With(SdfModel.Disp.Grooves, 0.005f * hh, 0.05f * hh);
                    m.Ellipsoid(h, P(0.02f, 0.97f, 0.15f), P(0.29f * f, 0.12f, 0.2f), hairM, 0.08f * hh, V(-30, 0, -8))     // the quiff
                     .With(SdfModel.Disp.Grooves, 0.006f * hh, 0.05f * hh);
                    m.Ellipsoid(h, P(0.05f, 1.06f, 0.28f), P(0.22f * f, 0.08f, 0.11f), hairM, 0.06f * hh, V(-58, 0, -12))   // the front, standing up
                     .With(SdfModel.Disp.Grooves, 0.006f * hh, 0.05f * hh);
                    m.Ellipsoid(h, P(0.12f, 1.1f, 0.3f), P(0.12f, 0.045f, 0.08f), hairLight, 0.04f * hh, V(-75, 0, -26))   // rolling over at the peak
                     .With(SdfModel.Disp.Grooves, 0.004f * hh, 0.04f * hh);
                    m.Ellipsoid(h, P(-0.13f, 1.0f, 0.29f), P(0.1f, 0.05f, 0.08f), hairM, 0.05f * hh, V(-50, 0, 20));
                    m.Ellipsoid(h, P(0, 0.42f, -0.31f), P(0.27f * f, 0.15f, 0.08f), hairDark, 0.05f * hh);
                    for (int s = -1; s <= 1; s += 2)   // sideburns
                        m.Box(h, P(s * 0.33f * f, 0.47f, 0.11f), P(0.01f, 0.06f, 0.026f), 0.008f * hh, hairDark, 0.02f * hh);
                    break;
                }
                case HairStyle.Swept:
                    m.Ellipsoid(h, P(0, 0.73f, -0.07f), P(0.4f * f, 0.37f, 0.45f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Grooves, 0.012f * hh, 0.07f * hh).Clip(V(0, -1, 0.9f), P(0, 0.8f, 0.34f));
                    m.Ellipsoid(h, P(0, 0.42f, -0.32f), P(0.3f * f, 0.17f, 0.1f), hairDark, 0.05f * hh);
                    for (int s = -1; s <= 1; s += 2)
                        m.Box(h, P(s * 0.33f * f, 0.47f, 0.11f), P(0.012f, 0.055f, 0.028f), 0.01f * hh, hairDark, 0.02f * hh);
                    break;
                case HairStyle.Mop:
                    // short, thick and a little tousled, parted and pushed to one side
                    m.Ellipsoid(h, P(0, 0.74f, -0.06f), P(0.41f * f, 0.38f, 0.46f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Grooves, 0.01f * hh, 0.08f * hh).Clip(V(0, -1, 0.9f), P(0, 0.88f, 0.31f));
                    m.Ellipsoid(h, P(0.05f, 0.99f, 0.13f), P(0.28f * f, 0.12f, 0.2f), hairM, 0.06f * hh, V(-25, 0, -10))
                     .With(SdfModel.Disp.Curls, 0.012f * hh, 0.18f * hh);
                    m.Ellipsoid(h, P(0.03f, 0.9f, 0.27f), P(0.31f * f, 0.085f, 0.12f), hairM, 0.07f * hh, V(-35, 0, -6))
                     .With(SdfModel.Disp.Grooves, 0.006f * hh, 0.08f * hh);
                    m.Ellipsoid(h, P(-0.1f, 0.97f, 0.24f), P(0.11f, 0.06f, 0.08f), hairLight, 0.05f * hh, V(-20, 0, 25));
                    m.Ellipsoid(h, P(0, 0.42f, -0.31f), P(0.3f * f, 0.16f, 0.1f), hairDark, 0.05f * hh);
                    for (int s = -1; s <= 1; s += 2)
                        m.Box(h, P(s * 0.33f * f, 0.49f, 0.1f), P(0.012f, 0.045f, 0.026f), 0.01f * hh, hairDark, 0.02f * hh);
                    break;
                case HairStyle.LongWavy:
                    m.Ellipsoid(h, P(0, 0.74f, -0.07f), P(0.42f * f, 0.38f, 0.46f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Strands, 0.012f * hh, strands).Clip(V(0, -1, 0.9f), P(0, 0.82f, 0.33f));
                    // waves falling down the back and sides to the shoulders
                    m.Box(h, P(0, 0.2f, -0.27f), P(0.36f * f, 0.55f, 0.13f), 0.1f * hh, hairM, 0.06f * hh, V(8, 0, 0))
                     .With(SdfModel.Disp.Curls, 0.035f * hh, 0.22f * hh);
                    for (int s = -1; s <= 1; s += 2)
                        m.Box(h, P(s * 0.37f * f, 0.25f, -0.02f), P(0.05f, 0.45f, 0.2f), 0.04f * hh, hairM, 0.05f * hh, V(0, 0, -s * 5f))
                         .With(SdfModel.Disp.Curls, 0.03f * hh, 0.2f * hh);
                    break;
                case HairStyle.Curls:
                {
                    // a soft cloud of pale curls: short and close at the back and sides, piled up in fluffy clumps on top
                    // and pushed up off the forehead in a curling forelock
                    var fluff = Mats.Textured(L.hair, 0.3f, ProcTex.Kind.Wool, 5f, 0.25f);
                    var fluffLight = Mats.Textured(Color.Lerp(L.hair, Color.white, 0.25f), 0.35f, ProcTex.Kind.Wool, 5f, 0.25f);
                    var fluffShade = Mats.Textured(L.hair * 0.9f, 0.25f, ProcTex.Kind.Wool, 5f, 0.25f);
                    m.Ellipsoid(h, P(0, 0.67f, -0.06f), P(0.385f * f, 0.37f, 0.44f), fluff, 0.03f * hh)
                     .With(SdfModel.Disp.Curls, 0.012f * hh, 0.09f * hh).Clip(V(0, -1, 0.9f), P(0, 0.8f, 0.34f));
                    m.Ellipsoid(h, P(0, 0.5f, -0.26f), P(0.32f * f, 0.2f, 0.18f), fluffShade, 0.04f * hh)
                     .With(SdfModel.Disp.Curls, 0.01f * hh, 0.08f * hh);
                    int k = 0;
                    var centre = new Vector3(0, 0.62f, -0.02f);
                    foreach (var (polar, count) in new[] { (0f, 1), (18f, 6), (34f, 10), (50f, 13), (64f, 14) })
                        for (int i = 0; i < count; i++, k++)
                        {
                            float az = i * 360f / count + polar * 0.7f + ((k * 37) % 11 - 5);
                            float p = polar * Mathf.Deg2Rad, a = az * Mathf.Deg2Rad;
                            var dir = new Vector3(Mathf.Sin(p) * Mathf.Cos(a), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(a));
                            var pos = centre + Vector3.Scale(dir, new Vector3(0.37f * f, 0.39f, 0.44f));
                            if (polar > 45f && pos.z < -0.2f) continue;           // close at the back
                            if (polar > 60f && Mathf.Abs(pos.x) > 0.2f && pos.z < 0.15f) continue;   // and over the ears
                            if (L.hat != HatStyle.None && pos.y > 0.84f) continue;  // tucked under a hat
                            float r = 0.08f + 0.035f * ((k * 7) % 5) / 4f;        // clumps of different sizes
                            if (polar > 55f) r *= 0.8f;
                            var mat = k % 5 == 0 ? fluffLight : k % 7 == 3 ? fluffShade : fluff;
                            m.Ellipsoid(h, P(pos.x, pos.y, pos.z + 0.02f), P(r, r * 0.85f, r), mat, 0.04f * hh)
                             .With(SdfModel.Disp.Curls, 0.018f * hh, 0.075f * hh);
                        }
                    if (L.hat == HatStyle.None)   // the forelock, curling up and over at the front
                        foreach (var (x, y, z, r) in new[] { (0.06f, 0.93f, 0.33f, 0.085f), (-0.08f, 0.95f, 0.31f, 0.075f), (0.17f, 0.88f, 0.31f, 0.065f), (0.0f, 1.0f, 0.24f, 0.09f) })
                            m.Ellipsoid(h, P(x * f, y, z), P(r, r * 0.8f, r * 0.9f), fluffLight, 0.04f * hh)
                             .With(SdfModel.Disp.Curls, 0.016f * hh, 0.07f * hh);
                    break;
                }
                case HairStyle.Fringe:
                    // long straight hair falling behind the shoulders, a heavy blunt fringe to the brows
                    m.Ellipsoid(h, P(0, 0.74f, -0.06f), P(0.42f * f, 0.39f, 0.47f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Strands, 0.01f * hh, strands).Clip(V(0, -1, 0.9f), P(0, 0.9f, 0.33f));
                    m.Box(h, P(0, 0.79f, 0.31f), P(0.3f * f, 0.09f, 0.075f), 0.05f * hh, hairM, 0.05f * hh, V(-14, 0, 0))
                     .With(SdfModel.Disp.Strands, 0.006f * hh, strands * 0.6f).Clip(V(0, -1, 0), P(0, 0.715f, 0));
                    m.Box(h, P(0, 0.12f, -0.27f), P(0.34f * f, 0.55f, 0.12f), 0.1f * hh, hairM, 0.06f * hh, V(6, 0, 0))
                     .With(SdfModel.Disp.Strands, 0.01f * hh, strands);
                    for (int s = -1; s <= 1; s += 2)
                        m.Box(h, P(s * 0.37f * f, 0.38f, -0.06f), P(0.05f, 0.3f, 0.16f), 0.04f * hh, hairDark, 0.05f * hh, V(0, 0, -s * 4f))
                         .With(SdfModel.Disp.Strands, 0.008f * hh, strands);
                    break;
                case HairStyle.Afro:
                    // short natural hair: tight coils close to the head, a little fuller on top
                    m.Ellipsoid(h, P(0, 0.76f, -0.04f), P(0.43f * f, 0.41f, 0.48f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Curls, 0.016f * hh, 0.055f * hh).Clip(V(0, -1, 0.9f), P(0, 0.8f, 0.35f));
                    m.Ellipsoid(h, P(0, 0.95f, 0.02f), P(0.34f * f, 0.18f, 0.36f), hairM, 0.05f * hh)
                     .With(SdfModel.Disp.Curls, 0.016f * hh, 0.055f * hh);
                    break;
                case HairStyle.Updo:
                    // 1940s: dark hair rolled back from the face, curls over the ears, a rolled chignon at the nape
                    m.Ellipsoid(h, P(0, 0.73f, -0.06f), P(0.41f * f, 0.38f, 0.46f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Grooves, 0.01f * hh, 0.08f * hh).Clip(V(0, -1, 0.9f), P(0, 0.82f, 0.34f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ellipsoid(h, P(s * 0.22f * f, 0.84f, 0.22f), P(0.13f, 0.1f, 0.12f), hairM, 0.04f * hh, V(0, 0, s * 20f))
                         .With(SdfModel.Disp.Grooves, 0.008f * hh, 0.06f * hh);
                        m.Ellipsoid(h, P(s * 0.37f * f, 0.5f, -0.02f), P(0.08f, 0.13f, 0.13f), hairM, 0.04f * hh)
                         .With(SdfModel.Disp.Curls, 0.02f * hh, 0.12f * hh);
                    }
                    m.Ellipsoid(h, P(0, 0.4f, -0.36f), P(0.27f * f, 0.14f, 0.13f), hairDark, 0.05f * hh)
                     .With(SdfModel.Disp.Curls, 0.02f * hh, 0.12f * hh);
                    break;
                case HairStyle.Shaggy:
                {
                    // thick, untidy and jagged: pointed locks make the whole outline, a fringe swept across the forehead
                    // in points, shaggy over the ears and at the nape, and tufts sticking up on top
                    m.Ellipsoid(h, P(0, 0.7f, -0.06f), P(0.39f * f, 0.37f, 0.45f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Strands, 0.01f * hh, strands * 1.4f).Clip(V(0, -1, 0.9f), P(0, 0.86f, 0.31f));
                    void Lock(Vector3 root, Vector3 tip, float r, Material mat) =>
                        m.Cone(h, P(root.x * f, root.y, root.z), P(tip.x * f, tip.y, tip.z), r * hh, 0.004f * hh, mat, 0.025f * hh).Grow(0.004f * hh);
                    // the fringe: flat locks lying over the forehead, swept across and ending in points
                    foreach (var (rx, ry, tx, ty, r) in new[] { (-0.3f, 0.92f, -0.06f, 0.71f, 0.07f), (-0.2f, 0.96f, 0.08f, 0.7f, 0.075f),
                                                                (-0.08f, 0.98f, 0.2f, 0.73f, 0.075f), (0.06f, 0.98f, 0.3f, 0.76f, 0.07f),
                                                                (0.18f, 0.96f, 0.36f, 0.8f, 0.06f) })
                    {
                        float tz = 0.36f + 0.03f * Mathf.Clamp01((0.8f - ty) / 0.1f) - Mathf.Abs(tx) * 0.14f;
                        Lock(new Vector3(rx, ry, 0.16f), new Vector3(tx, ty, tz + 0.035f), r, hairM);
                    }
                    Lock(new Vector3(-0.12f, 1.0f, 0.12f), new Vector3(0.14f, 0.76f, 0.38f), 0.055f, hairLight);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // shaggy sides, down over the tops of the ears in points
                        Lock(new Vector3(s * 0.35f, 0.84f, 0.06f), new Vector3(s * 0.42f, 0.52f, 0.12f), 0.075f, hairM);
                        Lock(new Vector3(s * 0.36f, 0.86f, -0.1f), new Vector3(s * 0.44f, 0.5f, -0.12f), 0.08f, hairM);
                        Lock(new Vector3(s * 0.32f, 0.88f, -0.26f), new Vector3(s * 0.4f, 0.52f, -0.3f), 0.075f, hairDark);
                        Lock(new Vector3(s * 0.32f, 0.86f, 0.18f), new Vector3(s * 0.37f, 0.62f, 0.27f), 0.05f, hairDark);
                    }
                    // the nape, in ragged points
                    for (int i = -2; i <= 2; i++)
                        Lock(new Vector3(i * 0.12f, 0.7f, -0.36f), new Vector3(i * 0.16f, 0.34f + (i & 1) * 0.05f, -0.38f), 0.08f, i % 2 == 0 ? hairM : hairDark);
                    // tufts sticking up and back on top
                    foreach (var (x, z, tx, ty, tz) in new[] { (0.08f, -0.02f, 0.16f, 1.13f, -0.1f), (-0.12f, -0.1f, -0.2f, 1.12f, -0.2f),
                                                               (0.02f, -0.2f, 0.04f, 1.08f, -0.38f), (0.22f, -0.14f, 0.34f, 1.02f, -0.28f),
                                                               (-0.24f, 0.04f, -0.36f, 1.0f, 0.02f) })
                        Lock(new Vector3(x, 0.96f, z), new Vector3(tx, ty, tz), 0.075f, hairM);
                    break;
                }
                case HairStyle.Braid:
                    // pulled back off the face, a side-swept fringe, and one thick braid over the left shoulder
                    m.Ellipsoid(h, P(0, 0.72f, -0.07f), P(0.405f * f, 0.38f, 0.46f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Grooves, 0.008f * hh, 0.07f * hh).Clip(V(0, -1, 0.9f), P(0, 0.84f, 0.33f));
                    m.Ellipsoid(h, P(0.07f, 0.8f, 0.3f), P(0.24f * f, 0.075f, 0.1f), hairM, 0.05f * hh, V(-15, -10, -22))
                     .With(SdfModel.Disp.Strands, 0.006f * hh, strands);
                    m.Ellipsoid(h, P(0.22f * f, 0.66f, 0.3f), P(0.07f, 0.17f, 0.06f), hairM, 0.04f * hh, V(0, 0, 12));   // a lock falling by her face
                    m.Ellipsoid(h, P(-0.12f, 0.42f, -0.3f), P(0.14f, 0.12f, 0.1f), hairDark, 0.05f * hh);
                    Plait(m, h, new[] { V(-0.16f, 0.36f, -0.3f), V(-0.33f, 0.14f, -0.12f), V(-0.42f, -0.14f, 0.1f), V(-0.45f, -0.42f, 0.3f),
                                        V(-0.43f, -0.72f, 0.44f), V(-0.4f, -1.0f, 0.5f) }, 0.085f, hairM, hairLight);
                    break;
                case HairStyle.Braids:
                    // long hair with a braid falling in front of each shoulder and another down the back
                    m.Ellipsoid(h, P(0, 0.73f, -0.07f), P(0.415f * f, 0.39f, 0.47f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Strands, 0.01f * hh, strands).Clip(V(0, -1, 0.9f), P(0, 0.84f, 0.33f));
                    m.Box(h, P(0, 0.2f, -0.27f), P(0.33f * f, 0.45f, 0.11f), 0.09f * hh, hairM, 0.06f * hh, V(8, 0, 0))
                     .With(SdfModel.Disp.Strands, 0.01f * hh, strands);
                    for (int s = -1; s <= 1; s += 2)
                        Plait(m, h, new[] { V(s * 0.34f * f, 0.4f, -0.08f), V(s * 0.42f, 0.1f, 0.0f), V(s * 0.47f, -0.2f, 0.16f),
                                            V(s * 0.47f, -0.5f, 0.32f), V(s * 0.44f, -0.8f, 0.42f) }, 0.07f, hairM, hairLight);
                    Plait(m, h, new[] { V(0, 0.3f, -0.36f), V(0, -0.1f, -0.4f), V(0, -0.5f, -0.46f), V(0, -0.9f, -0.5f) }, 0.08f, hairM, hairLight);
                    break;
                case HairStyle.Dreads:
                {
                    // dreadlocks hanging from the crown down past the shoulders at the back and sides
                    m.Ellipsoid(h, P(0, 0.72f, -0.07f), P(0.41f * f, 0.38f, 0.46f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Curls, 0.01f * hh, 0.08f * hh).Clip(V(0, -1, 0.9f), P(0, 0.84f, 0.33f));
                    float len = L.hat == HatStyle.None ? 1.35f : 0.95f;
                    int locks = fem ? 11 : 8;
                    float thick = fem ? 1f : 1.35f;   // a man's dreadlocks: fewer and much thicker
                    for (int k = 0; k < locks; k++)
                    {
                        float a = Mathf.Lerp(-120f, 120f, k / (locks - 1f)) * Mathf.Deg2Rad;   // round the back of the head
                        var dir = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a));
                        var top = new Vector3(dir.x * 0.36f * f, 0.62f + 0.06f * Mathf.Cos(a), dir.z * 0.4f - 0.04f);
                        var end = top + new Vector3(dir.x * 0.16f, -len * (0.85f + 0.15f * ((k * 7) % 3) / 2f), dir.z * 0.12f - 0.06f);
                        m.Cone(h, top * hh, end * hh, 0.052f * hh * thick, 0.04f * hh * thick, k % 3 == 0 ? hairDark : hairM, 0.02f * hh)
                         .With(fem ? SdfModel.Disp.Grooves : SdfModel.Disp.Curls, 0.008f * hh * thick, 0.05f * hh * thick);
                    }
                    break;
                }
                case HairStyle.Bald:
                    break;
                default:
                    m.Ellipsoid(h, P(0, 0.74f, -0.06f), P(0.42f * f, 0.38f, 0.46f), hairM, 0.03f * hh)
                     .With(SdfModel.Disp.Grooves, 0.01f * hh, 0.07f * hh).Clip(V(0, -1, 0.9f), P(0, 0.76f, 0.35f));
                    break;
            }
        }

        /// <summary>
        /// A braid along a path (head-local, in head heights): interlocking lobes leaning alternately left and right,
        /// tapering to a tied end.
        /// </summary>
        void Plait(SdfModel m, Transform h, Vector3[] path, float r, Material a, Material b)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += (path[i] - path[i - 1]).magnitude;
            int n = Mathf.Max(4, Mathf.RoundToInt(total / (r * 1.1f)));
            for (int k = 0; k <= n; k++)
            {
                float d = total * k / n;
                int i = 1;
                while (i < path.Length - 1 && d > (path[i] - path[i - 1]).magnitude) { d -= (path[i] - path[i - 1]).magnitude; i++; }
                var seg = path[i] - path[i - 1];
                var at = path[i - 1] + seg.normalized * Mathf.Min(d, seg.magnitude);
                var along = seg.normalized;
                var sideways = Vector3.Cross(along, Vector3.forward).normalized;
                if (sideways.sqrMagnitude < 0.01f) sideways = Vector3.right;
                float s = k % 2 == 0 ? 1f : -1f;
                float rr = r * Mathf.Lerp(1f, 0.6f, k / (float)n);
                var rot = Quaternion.LookRotation(along, Vector3.up) * Quaternion.Euler(0, s * 28f, 0);
                m.Ellipsoid(h, (at + sideways * s * rr * 0.3f) * hh, new Vector3(rr * 0.85f, rr * 0.8f, rr * 1.15f) * hh, k % 3 == 0 ? b : a, 0.02f * hh,
                            rot.eulerAngles).Keep();
            }
            var tip = path[path.Length - 1];
            var dir = (tip - path[path.Length - 2]).normalized;
            m.Ellipsoid(h, (tip + dir * r * 0.5f) * hh, new Vector3(r * 0.5f, r * 0.5f, r * 0.5f) * hh, LeatherM(C(90, 62, 40)), 0.01f * hh).Keep();   // the tie
            m.Cone(h, (tip + dir * r * 0.8f) * hh, (tip + dir * r * 2.2f) * hh, r * 0.45f * hh, r * 0.2f * hh, a, 0.01f * hh)
             .With(SdfModel.Disp.Strands, 0.01f * hh, Mathf.PI * 2f / 20f);
        }

        /// <summary>Small rigid details: eyes, lashes, mouth, earrings, glasses.</summary>
        void SculptedHeadDetails()
        {
            float f = HeadF;
            bool fem = L.female;
            var white = Mats.Lit(C(240, 236, 230), 0.85f);
            var iris = Mats.Lit(L.eyes, 0.9f);
            var pupil = Mats.Lit(C(8, 8, 8), 0.95f);
            float ex = 0.145f * hh * f, ey = 0.56f * hh, ez = 0.325f * hh;
            float gx = L.glance * 0.022f * hh;
            var liner = Mats.Lit(Color.Lerp(L.brow, C(10, 8, 8), 0.6f), 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(head, Sphere, V(s * ex, ey, ez), V(0.105f * hh, 0.1f * hh, 0.1f * hh), white, name: "Eye");
                int e = s < 0 ? 0 : 1;
                irisT[e] = Part(head, Sphere, V(s * ex + gx, ey, ez + 0.045f * hh), V(0.066f * hh, 0.066f * hh, 0.02f * hh), iris, name: "Iris").transform;
                if (L.snakeEyes)
                    pupilT[e] = Part(head, Sphere, V(s * ex + gx, ey, ez + 0.052f * hh), V(0.012f * hh, 0.05f * hh, 0.01f * hh), pupil, name: "Slit").transform;
                else
                    pupilT[e] = Part(head, Sphere, V(s * ex + gx, ey, ez + 0.052f * hh), V(0.032f * hh, 0.032f * hh, 0.01f * hh), pupil, name: "Pupil").transform;
                irisBase[e] = irisT[e].localPosition;
                pupilBase[e] = pupilT[e].localPosition;
                if (fem)   // lashes and liner along the upper lid
                    Part(head, Sphere, V(s * ex, ey + 0.02f * hh, ez + 0.041f * hh), V(0.11f * hh, 0.012f * hh, 0.036f * hh), liner, V(-10, 0, -s * 8f), "Lashes");
                if (fem && L.hairStyle != HairStyle.LongWavy && L.hairStyle != HairStyle.Braid && L.hairStyle != HairStyle.Braids)
                    Part(head, Sphere, V(s * 0.375f * hh * f, 0.41f * hh, -0.01f * hh), Vector3.one * 0.03f * hh,
                         Mats.Lit(L.hat == HatStyle.Beret ? C(150, 30, 44) : C(244, 238, 226), 0.9f, 0.2f), name: "Earring");
            }

            BuildFace(white);

            switch (L.glasses)
            {
                case GlassesStyle.Round:
                {
                    // large round black lenses in thin silver wire frames
                    var lens = Mats.Lit(C(10, 12, 20), 0.97f, 0.3f);
                    var rim = Mats.Lit(C(178, 178, 186), 0.85f, 1f);
                    float r = 0.088f * hh, lz = 0.41f * hh, ly = 0.565f * hh;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(head, Cylinder, V(s * ex, ly, lz), V(2f * r, 0.005f * hh, 2f * r), lens, V(90, 0, 0), "Lens");
                        MeshPart(head, Torus(r, 0.007f * hh, 32, 6), V(s * ex, ly, lz), Vector3.one, rim, V(90, 0, 0), "Rim");
                        Part(head, Cube, V(s * 0.355f * hh * f, 0.58f * hh, 0.22f * hh), V(0.008f * hh, 0.01f * hh, 0.38f * hh), rim, name: "GlassesArm");
                    }
                    Part(head, Cube, V(0, ly + 0.03f * hh, lz), V(2f * (ex - r) + 0.02f * hh, 0.01f * hh, 0.01f * hh), rim, name: "Bridge");
                    break;
                }
                case GlassesStyle.Shades:
                {
                    var lens = Mats.Lit(C(10, 10, 12), 0.97f, 0.3f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(head, Sphere, V(s * ex, 0.565f * hh, 0.405f * hh), V(0.17f * hh, 0.115f * hh, 0.03f * hh), lens, name: "Lens");
                        Part(head, Cube, V(s * 0.33f * hh * f, 0.58f * hh, 0.2f * hh), V(0.012f * hh, 0.015f * hh, 0.4f * hh), lens, name: "GlassesArm");
                    }
                    Part(head, Cube, V(0, 0.585f * hh, 0.415f * hh), V(0.1f * hh, 0.015f * hh, 0.015f * hh), lens, name: "Bridge");
                    break;
                }
            }
        }

        /// <summary>Bow tie, tie knot, cravat, pussy bow, ruffled collar or scarf at the neck.</summary>
        void SculptedNeckwear()
        {
            float u = H;
            var nm = NeckM;
            switch (L.neck)
            {
                case NeckWear.Tie:
                    Part(neck, Sphere, V(0.002f * u, 0.002f * u, 0.03f * u), V(0.017f * u, 0.019f * u, 0.012f * u), Mats.Lit(L.neckColor, 0.55f), name: "TieKnot");
                    break;
                case NeckWear.BowTie:
                    for (int s = -1; s <= 1; s += 2)
                        Part(neck, Sphere, V(s * 0.017f * u, 0.0f, 0.04f * u), V(0.034f * u, 0.024f * u, 0.012f * u), nm, V(0, -s * 10f, s * 10f), "BowWing");
                    Part(neck, Sphere, V(0, 0.0f, 0.045f * u), V(0.011f * u, 0.013f * u, 0.009f * u), nm, name: "BowKnot");
                    break;
                case NeckWear.Cravat:
                    // a stock wound round the throat, tied in a small knot with the ends tucked into the waistcoat
                    Part(neck, Cylinder, V(0, 0.006f * u, 0.003f * u), V(0.074f * u, 0.016f * u, 0.07f * u), nm, name: "Stock");
                    Part(neck, Sphere, V(0, -0.004f * u, 0.036f * u), V(0.034f * u, 0.024f * u, 0.016f * u), nm, name: "Cravat");
                    Part(spine, Sphere, V(0, 0.262f * u, 0.058f * u), V(0.036f * u, 0.06f * u, 0.012f * u), nm, V(-12, 0, 0), "CravatFall");
                    break;
                case NeckWear.Collar:   // a broad collar of worked gold lying round the base of the neck
                {
                    var gold = Mats.Lit(C(206, 162, 64), 0.85f, 1f);
                    MeshPart(neck, Torus(0.056f * u, 0.011f * u, 32, 8), V(0, -0.012f * u, 0.006f * u), new Vector3(1.05f, 0.5f, 1f), gold, name: "Collar");
                    for (int k = 0; k < 11; k++)
                    {
                        float a = (k - 5) * 16f * Mathf.Deg2Rad;
                        Part(neck, Sphere, V(Mathf.Sin(a) * 0.062f * u, -0.02f * u - Mathf.Cos(a * 2f) * 0.004f * u, 0.006f * u + Mathf.Cos(a) * 0.06f * u),
                             V(0.02f * u, 0.018f * u, 0.008f * u), gold, V(30, a * Mathf.Rad2Deg, 0), "CollarLeaf");
                    }
                    break;
                }
                case NeckWear.Ruffle:   // a high ruffled collar and a frilled jabot
                    for (int k = 0; k < 22; k++)
                    {
                        float a = k * Mathf.PI * 2f / 22f;
                        if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180f)) < 50f) continue;      // open at the back
                        var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                        Part(neck, Sphere, V(0, 0.02f * u, 0.004f * u) + dir * 0.031f * u, V(0.014f * u, 0.022f * u, 0.004f * u), nm,
                             V(28f, a * Mathf.Rad2Deg, (k % 2) * 16f - 8f), "Ruffle");
                    }
                    for (int k = 0; k < 7; k++)
                        for (int s = -1; s <= 1; s += 2)
                            Part(spine, Sphere, V(s * 0.009f * u, (0.28f - k * 0.011f) * u, (0.058f - k * 0.0015f) * u), V(0.02f * u, 0.009f * u, 0.0035f * u), nm,
                                 V(-25, s * 25f, s * (20f + (k % 2) * 12f)), "Jabot");
                    break;
            }
        }
    }
}
