using System.Collections.Generic;
using UnityEngine;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>The shape of a dragon's head, which also sets its horns, frills and eyes.</summary>
    public enum DragonHead
    {
        Fury,        // broad and rounded, a short snout, huge eyes, ear-flaps instead of horns (Night Fury)
        Nadder,      // a beaky snout with a nose horn and a crown of spikes (Deadly Nadder)
        Nightmare,   // long-jawed with two great swept-back horns (Monstrous Nightmare)
        Gronckle,    // a lumpy boulder of a head with an underbite and tiny eyes (Gronckle)
        Zippleback,  // slim and snake-like with a single horn (Hideous Zippleback)
        Stormcutter, // an owl-like face ringed by a fan of horns (Stormcutter)
        Terror,      // a small, big-eyed lizard head (Terrible Terror)
        Wild,        // a plain horned head
        Gripper,     // horned, with curved mandibles (Deathgripper)
        Alpha,       // vast tusks and a crown of horns (Bewilderbeast)
        Queen,       // a wide flat head with rows of horns and six eyes (Red Death)
    }

    /// <summary>Build, colouring and manner of a procedural dragon.</summary>
    public class DragonLook
    {
        public float size = 1f;              // 1 = a riding dragon about 2.6 m long
        public float chunk = 1f;             // body girth (and shorter legs when > 1)
        public float neck = 1f, tail = 1f, legs = 1f, wingSpan = 1f, snout = 1f, headSize = 1f, hornLen = 1f;
        public Color body = C(80, 80, 90), belly = C(150, 140, 120), wing = C(60, 60, 70), eyes = C(255, 200, 60), spikes = C(40, 40, 40);
        public Color horn = C(214, 204, 186), accent = Color.clear;   // accent: spots or stripes over the back
        public bool stripes;                 // the accent runs in bands rather than spots
        public float shine = 0.4f;
        public DragonHead head = DragonHead.Wild;
        public int legCount = 4;             // 2: walks on its hind legs, body tilted up
        public int wingPairs = 1;
        public int heads = 1;
        public bool plates;                  // a row of small blunt plates down the spine
        public bool backSpikes;              // a row of tall spikes down the spine
        public bool crest;                   // spines along the neck
        public bool tailFin, tailClub, tailSpikes, tailFan, stinger;
        public bool redFin;                  // a red prosthetic for the left tail fin
        public bool saddle;
        public bool glowEyes;
        public float length = 1f;            // body length (a Gronckle is a round boulder, a Nadder long and lean)
        public bool lumpy;                   // knobbly, warty hide over the body
        public float height;                 // filled in: head height, for labels

        public static DragonLook For(string id)
        {
            DragonLook l;
            switch (id)
            {
                case "toothless":
                    // a Night Fury: sleek and black with a faint blue sheen, huge yellow-green eyes, ear-flaps, a broad
                    // round head, big wings, a long tail with fins (the left one a red prosthetic), and Hiccup's saddle
                    l = new DragonLook
                    {
                        // (low and long like a panther, charcoal rather than pure black, with a soft sheen rather than a gloss)
                        body = C(42, 44, 52), belly = C(50, 52, 60), wing = C(34, 36, 44), eyes = C(154, 206, 84), spikes = C(30, 32, 38),
                        horn = C(38, 40, 48), shine = 0.3f, head = DragonHead.Fury, plates = true, tailFin = true, redFin = true, saddle = true,
                        wingSpan = 1.65f, snout = 0.82f, chunk = 0.9f, neck = 0.72f, tail = 1.5f, legs = 0.74f, length = 1.2f, headSize = 1.12f,
                    };
                    break;
                case "stormfly":
                    // a Deadly Nadder: bright blue with a yellow belly and spikes, a beak, a crown of spikes, a spiked tail;
                    // walks upright on two legs
                    l = new DragonLook
                    {
                        body = C(48, 106, 190), belly = C(240, 200, 76), wing = C(60, 96, 176), eyes = C(250, 206, 70), spikes = C(246, 194, 62),
                        horn = C(246, 214, 120), accent = C(110, 168, 226), head = DragonHead.Nadder, legCount = 2, crest = true,
                        tailSpikes = true, tailFan = true, snout = 1f, chunk = 0.88f, neck = 1.1f, legs = 1.15f, shine = 0.45f,
                    };
                    break;
                case "meatlug":
                    // a Gronckle: a round, knobbly boulder of a dragon, brown with a paler belly; a big blunt head with an
                    // underbite and stubby teeth, almost no neck, short legs, small fast wings and a short club tail
                    l = new DragonLook
                    {
                        body = C(142, 104, 70), belly = C(190, 156, 114), wing = C(120, 90, 62), eyes = C(250, 186, 70), spikes = C(112, 84, 56),
                        horn = C(176, 146, 108), head = DragonHead.Gronckle, chunk = 1.6f, length = 0.72f, lumpy = true, plates = true,
                        neck = 0.32f, tail = 0.55f, legs = 0.85f, wingSpan = 0.75f, tailClub = true, size = 0.92f, shine = 0.22f, headSize = 1.7f,
                    };
                    break;
                case "hookfang":
                    // a Monstrous Nightmare: lean and serpentine, red with dark bands over the back and an orange belly; a long
                    // narrow head with heavy brows, two great horns sweeping back, a frill of spines along the jaw, a long
                    // spiny neck, huge wings and a long whip of a tail
                    l = new DragonLook
                    {
                        body = C(182, 50, 26), belly = C(236, 146, 56), wing = C(196, 78, 36), eyes = C(250, 222, 80), spikes = C(40, 26, 22),
                        horn = C(48, 34, 28), accent = C(110, 28, 18), stripes = true, head = DragonHead.Nightmare, backSpikes = true, tailSpikes = true,
                        crest = true, wingSpan = 1.55f, neck = 1.5f, tail = 1.45f, chunk = 0.8f, length = 1.08f, legs = 1.12f, snout = 1.15f,
                        size = 1.12f, hornLen = 1.25f, shine = 0.42f,
                    };
                    break;
                case "barfbelch":
                    // a Hideous Zippleback: green with a pale belly, two long necks and two slim heads
                    l = new DragonLook
                    {
                        body = C(96, 140, 70), belly = C(216, 200, 116), wing = C(104, 130, 70), eyes = C(244, 204, 60), spikes = C(150, 112, 150),
                        horn = C(186, 168, 120), accent = C(70, 106, 52), stripes = true, head = DragonHead.Zippleback, heads = 2, crest = true,
                        neck = 1.65f, tail = 1.3f, chunk = 0.88f, size = 1.05f, headSize = 1.1f, shine = 0.4f,
                    };
                    break;
                case "cloudjumper":
                    // a Stormcutter: orange-brown with a cream face and belly, an owl-like head ringed with horns, four wings,
                    // walks upright
                    l = new DragonLook
                    {
                        body = C(176, 102, 50), belly = C(234, 210, 164), wing = C(160, 92, 46), eyes = C(250, 212, 90), spikes = C(232, 206, 160),
                        horn = C(232, 206, 160), accent = C(118, 64, 30), stripes = true, head = DragonHead.Stormcutter, legCount = 2, wingPairs = 2,
                        crest = true, tailFin = true, wingSpan = 1.35f, tail = 1.2f, size = 1.18f, legs = 1.15f, shine = 0.35f,
                    };
                    break;
                case "terror":
                    // a baby Terrible Terror: tiny, green, big yellow eyes
                    l = new DragonLook
                    {
                        body = C(96, 152, 66), belly = C(214, 216, 140), wing = C(80, 126, 56), eyes = C(250, 226, 70), spikes = C(62, 102, 44),
                        horn = C(200, 200, 150), head = DragonHead.Terror, plates = true, size = 0.34f, snout = 0.8f, wingSpan = 0.8f, headSize = 1.25f,
                    };
                    break;
                case "gronckle":    // a wild one: grey-brown and lumpy
                    l = new DragonLook
                    {
                        body = C(122, 108, 94), belly = C(164, 146, 118), wing = C(98, 86, 76), eyes = C(255, 130, 40), spikes = C(84, 74, 62),
                        horn = C(160, 146, 126), head = DragonHead.Gronckle, chunk = 1.55f, length = 0.74f, lumpy = true, plates = true,
                        neck = 0.32f, tail = 0.55f, legs = 0.85f, wingSpan = 0.75f, tailClub = true, size = 0.9f, shine = 0.22f, headSize = 1.65f,
                    };
                    break;
                case "nadder":      // a wild one: green-teal, spiky
                    l = new DragonLook
                    {
                        body = C(66, 126, 104), belly = C(222, 202, 120), wing = C(60, 104, 88), eyes = C(255, 160, 40), spikes = C(214, 196, 130),
                        horn = C(214, 196, 130), head = DragonHead.Nadder, legCount = 2, crest = true, tailSpikes = true, tailFan = true,
                        chunk = 0.88f, legs = 1.15f,
                    };
                    break;
                case "raider":      // a wild one: rust and soot
                    l = new DragonLook
                    {
                        body = C(124, 64, 42), belly = C(174, 124, 84), wing = C(94, 48, 36), eyes = C(255, 180, 40), spikes = C(52, 32, 26),
                        horn = C(70, 50, 40), head = DragonHead.Wild, backSpikes = true, tailSpikes = true, wingSpan = 1.1f,
                    };
                    break;
                case "thrall":      // bewitched by the alpha call: washed-out blue-grey, eyes glowing white
                    l = new DragonLook
                    {
                        body = C(130, 148, 170), belly = C(190, 200, 210), wing = C(100, 116, 140), eyes = C(220, 240, 255), spikes = C(80, 96, 120),
                        horn = C(170, 186, 200), head = DragonHead.Wild, hornLen = 0.8f, glowEyes = true, backSpikes = true, tailSpikes = true,
                    };
                    break;
                case "deathgripper": // a hunter's dragon: orange-red and black, curved mandibles, a scorpion's sting of a tail
                    l = new DragonLook
                    {
                        body = C(186, 74, 36), belly = C(70, 46, 36), wing = C(120, 40, 26), eyes = C(255, 226, 60), spikes = C(34, 26, 24),
                        horn = C(40, 30, 26), accent = C(40, 30, 28), stripes = true, head = DragonHead.Gripper, backSpikes = true, stinger = true,
                        snout = 1.1f, legs = 1.1f, glowEyes = true,
                    };
                    break;
                case "reddeath":    // the queen of the nest: vast, slate grey with rust-red, rows of horns, six eyes, a club tail
                    l = new DragonLook
                    {
                        body = C(96, 102, 114), belly = C(150, 118, 106), wing = C(116, 62, 50), eyes = C(255, 150, 40), spikes = C(72, 60, 56),
                        horn = C(130, 120, 112), accent = C(130, 60, 46), stripes = true, head = DragonHead.Queen, backSpikes = true, tailClub = true,
                        chunk = 1.35f, size = 7f, glowEyes = true, headSize = 1.2f,
                    };
                    break;
                case "bewilderbeast": // the alpha: vast, frost-white, tusked, a crown of horns, wings folded away
                    l = new DragonLook
                    {
                        body = C(214, 224, 228), belly = C(236, 240, 242), wing = C(180, 196, 204), eyes = C(160, 230, 255), spikes = C(190, 214, 226),
                        horn = C(232, 236, 236), head = DragonHead.Alpha, wingPairs = 0, backSpikes = true, chunk = 1.4f, size = 8f, glowEyes = true,
                        neck = 0.85f, headSize = 1.3f,
                    };
                    break;
                default:
                    l = new DragonLook();
                    break;
            }
            float lift = l.legCount == 2 ? 1.12f : 1f;
            l.height = (0.68f * l.legs / Mathf.Lerp(1f, l.chunk, 0.3f) + 0.45f + 0.45f * l.neck) * l.size * lift;
            return l;
        }
    }

    /// <summary>
    /// A procedural dragon, sculpted like the people: one smooth skinned body (torso, legs, neck(s) and tail melted
    /// together with SdfModel over a skeleton), a separately sculpted head with a hinged jaw, and bat wings that
    /// fold along the back and open and beat when it runs. Walks with a diagonal gait. Faces +z.
    /// </summary>
    public class DragonRig : ProcRig
    {
        DragonLook L;
        Transform bodyT, chestT;
        readonly List<List<Transform>> necks = new List<List<Transform>>();
        readonly List<Transform> heads = new List<Transform>(), jaws = new List<Transform>();
        readonly List<Transform> tailSegs = new List<Transform>();
        readonly Transform[] hip = new Transform[4], knee = new Transform[4], ankle = new Transform[4];
        readonly List<Transform> wing = new List<Transform>();
        readonly List<Mesh> membrane = new List<Mesh>();
        readonly List<WingData> wings = new List<WingData>();

        /// <summary>One wing's bones. Each bone swings between a folded direction (lying back along the flank) and an
        /// open one; the membrane is rebuilt from wherever the finger tips end up.</summary>
        class WingData
        {
            public float side, armLen;
            public Transform arm, hand;
            public Vector3 armOpen, armClosed, flank;
            public Transform[] fing;
            public Vector3[] fOpen, fClosed;
            public float[] fLen;
            public Vector3 handPos;
            public Vector3[] tips;
        }
        float hipH, phase, flap, w, wVel, basePitch, bodyY;

        // acting: pupils that narrow to slits or open wide and round, teeth that slide out in a snarl (a Night Fury's
        // are retractable), and the eased state of the jaw and head
        readonly List<Transform> pupils = new List<Transform>();
        readonly List<Vector3> pupilBase = new List<Vector3>();
        readonly List<GameObject> snarlTeeth = new List<GameObject>();
        float dJaw, dPitch, dRoll, dPupil = 1f, dYaw;

        public override float Height => L.height;
        public override Transform HeadBone => heads.Count > 0 ? heads[0] : transform;

        // sculpted meshes are shared between every dragon of the same kind
        static readonly Dictionary<string, (SdfModel.Result body, SdfModel.Result head)> meshCache =
            new Dictionary<string, (SdfModel.Result, SdfModel.Result)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => meshCache.Clear();

        static bool Alive(SdfModel.Result r)
        {
            if (r.mesh == null || r.materials == null) return false;
            foreach (var m in r.materials) if (m == null) return false;
            return true;
        }

        public static DragonRig Build(Transform parent, string id)
        {
            var go = new GameObject("DragonRig");
            go.transform.SetParent(parent, false);
            go.layer = parent ? parent.gameObject.layer : 0;
            var rig = go.AddComponent<DragonRig>();
            rig.L = DragonLook.For(id);
            rig.Construct(id);
            rig.Animate(0f);
            return rig;
        }

        // ------------------------------------------------------------------ materials
        Material HideM => Mats.Textured(L.body, L.shine, ProcTex.Kind.Hide, 2.6f / L.size, 0.06f);
        Material BellyM => Mats.Textured(L.belly, L.shine * 0.8f, ProcTex.Kind.Hide, 3.4f / L.size, 0.04f);
        Material SpikeM => Mats.Lit(L.spikes, 0.45f);
        Material HornM => Mats.Lit(L.horn, 0.5f);
        Material AccentM => Mats.Textured(L.accent, L.shine, ProcTex.Kind.Hide, 2.6f / L.size, 0.06f);
        static Material MouthM => Mats.Lit(C(120, 46, 52), 0.5f);

        // ------------------------------------------------------------------ skeleton
        float bodyLen, bw, bh, neckSeg, tailSeg;
        const int NeckN = 5, TailN = 9;

        void Construct(string id)
        {
            float u = L.size, ck = L.chunk;
            bool biped = L.legCount == 2;
            hipH = 0.6f * L.legs / Mathf.Lerp(1f, ck, 0.4f) * u;
            bodyLen = 1.25f * u * L.length; bw = 0.33f * ck * u; bh = 0.34f * Mathf.Lerp(1f, ck, 0.7f) * u;
            basePitch = biped ? -16f : 0f;
            bodyY = hipH + bh * 0.2f;
            bodyT = Pivot(transform, V(0, bodyY, 0), "Body");
            chestT = Pivot(bodyT, V(0, 0, bodyLen * 0.22f), "Chest");

            // legs: front pair under the shoulders and back pair under the haunches (a biped stands on the back pair,
            // set further forward under its weight)
            float legLen = hipH;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                if (biped && front) continue;
                float s = i % 2 == 0 ? -1f : 1f;
                var parent = front ? chestT : bodyT;
                float z = front ? bodyLen * 0.1f : biped ? -bodyLen * 0.12f : -bodyLen * 0.32f;
                hip[i] = Pivot(parent, V(s * bw * 0.72f, -bh * 0.2f, z), front ? "FrontLeg" : "BackLeg");
                knee[i] = Pivot(hip[i], V(0, -legLen * 0.5f, 0), "Knee");
                ankle[i] = Pivot(knee[i], V(0, -legLen * 0.48f, 0), "Foot");
            }

            // neck(s): chains of segments rising from the chest
            neckSeg = 0.17f * L.neck * u;
            for (int n = 0; n < L.heads; n++)
            {
                float off = L.heads == 1 ? 0f : (n == 0 ? -1f : 1f) * bw * 0.5f;
                var chain = new List<Transform>();
                Transform prev = chestT;
                Vector3 at = V(off, bh * 0.45f, bodyLen * 0.28f);
                for (int i = 0; i < NeckN; i++)
                {
                    var seg = Pivot(prev, at, "Neck");
                    chain.Add(seg);
                    prev = seg;
                    at = V(0, 0, neckSeg);
                }
                necks.Add(chain);
                var headT = Pivot(prev, V(0, 0, neckSeg * 0.9f), "Head");
                heads.Add(headT);
            }

            // tail: tapering segments from the rump
            tailSeg = 0.17f * L.tail * u;
            {
                Transform prev = bodyT;
                Vector3 at = V(0, 0, -bodyLen * 0.5f);
                for (int i = 0; i < TailN; i++)
                {
                    var seg = Pivot(prev, at, "Tail");
                    tailSegs.Add(seg);
                    prev = seg;
                    at = V(0, 0, -tailSeg);
                }
            }

            float hs = 0.2f * u * L.headSize;
            var jawAt = JawPivot(hs);
            foreach (var h in heads) jaws.Add(Pivot(h, jawAt, "Jaw"));

            var bones = new List<Transform> { bodyT, chestT };
            foreach (var c in necks) bones.AddRange(c);
            bones.AddRange(tailSegs);
            for (int i = 0; i < 4; i++) if (hip[i]) bones.AddRange(new[] { hip[i], knee[i], ankle[i] });

            // the head is always laid out (it also places the eyes); it is only meshed the first time
            var headModel = new SdfModel();
            var h0 = heads[0];
            SculptHead(headModel, h0, jaws[0], hs);
            if (!meshCache.TryGetValue(id ?? "", out var meshes) || !Alive(meshes.body) || !Alive(meshes.head))
            {
                var body = new SdfModel { blend = 1.25f, detail = 0.6f, smoothPasses = 4 };
                SculptBody(body);
                headModel.blend = 1.3f; headModel.detail = 0.6f; headModel.smoothPasses = 3;
                meshes = (body.Build(transform, bones.ToArray(), 0.013f * u, "Dragon_" + id),
                          headModel.Build(h0, new[] { h0, jaws[0] }, 0.0065f * u * L.headSize, "DragonHead_" + id));
                if (id != null) meshCache[id] = meshes;
            }

            var bodyGo = new GameObject("Body");
            bodyGo.layer = gameObject.layer;
            bodyGo.transform.SetParent(transform, false);
            var smr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = meshes.body.mesh;
            smr.sharedMaterials = meshes.body.materials;
            smr.bones = bones.ToArray();
            smr.rootBone = bodyT;
            smr.localBounds = new Bounds(V(0, 0, -0.4f * u), V(3.5f * u, 3f * u, 6f * u));
            smr.quality = SkinQuality.Bone4;

            for (int n = 0; n < heads.Count; n++)
            {
                var hg = new GameObject("HeadMesh");
                hg.layer = gameObject.layer;
                hg.transform.SetParent(heads[n], false);
                var hr = hg.AddComponent<SkinnedMeshRenderer>();
                hr.sharedMesh = meshes.head.mesh;
                hr.sharedMaterials = meshes.head.materials;
                hr.bones = new[] { heads[n], jaws[n] };
                hr.rootBone = heads[n];
                hr.localBounds = new Bounds(V(0, 0, 0.3f * hs), V(4f * hs, 4f * hs, 6f * hs));
                hr.quality = SkinQuality.Bone2;
                HeadDetails(heads[n], jaws[n], hs);
            }

            BuildTailEnd(u);
            float span = 1.1f * L.wingSpan * u;
            for (int p = 0; p < L.wingPairs; p++)
                for (int s = -1; s <= 1; s += 2)
                    BuildWing(s, p == 0 ? V(s * bw * 0.62f, bh * 0.66f, bodyLen * 0.2f) : V(s * bw * 0.6f, bh * 0.62f, -bodyLen * 0.12f),
                              p == 0 ? span : span * 0.78f, u);
        }

        // ------------------------------------------------------------------ body
        void SculptBody(SdfModel m)
        {
            float u = L.size, ck = L.chunk;
            var hide = HideM;
            var bellyM = BellyM;
            var spike = SpikeM;
            float k = 0.1f * u;

            // ---- torso: rump, ribs, chest and the base of the neck, melted together
            m.Ellipsoid(bodyT, V(0, 0, -bodyLen * 0.34f), V(bw * 0.8f, bh * 0.8f, bodyLen * 0.3f), hide, k);
            Lumps(m);
            m.Ellipsoid(bodyT, V(0, -bh * 0.04f, -bodyLen * 0.04f), V(bw, bh, bodyLen * 0.4f), hide, k);
            Lumps(m);
            m.Ellipsoid(chestT, V(0, bh * 0.06f, bodyLen * 0.08f), V(bw * 0.92f, bh * 0.94f, bodyLen * 0.3f), hide, k);
            Lumps(m);
            m.Ellipsoid(chestT, V(0, bh * 0.38f, bodyLen * 0.26f), V(bw * (L.heads > 1 ? 0.9f : 0.62f), bh * 0.6f, bodyLen * 0.18f), hide, k * 0.8f);

            // ---- legs: a muscled thigh melting into the body, a slimmer shin, a broad foot with three clawed toes
            for (int i = 0; i < 4; i++)
            {
                if (!hip[i]) continue;
                bool front = i < 2;
                float legLen = hipH;
                float tR = (front ? 0.1f : 0.13f) * u * Mathf.Lerp(1f, ck, 0.6f) * (L.legCount == 2 ? 1.15f : 1f);
                var parent = hip[i].parent;
                var hp = hip[i].localPosition;
                // the shoulder blade or haunch: a broad muscle mass on the body that the leg grows out of
                m.Ellipsoid(parent, hp + V(-Mathf.Sign(hp.x) * tR * 0.25f, bh * 0.22f, front ? 0.03f * u : -0.04f * u),
                            V(tR * 1.1f, tR * 1.8f, tR * (front ? 1.6f : 1.9f)), hide, 0.12f * u);
                m.Ellipsoid(hip[i], V(0, -0.04f * u, front ? 0.02f * u : -0.03f * u), V(tR * 1.25f, tR * 1.9f, tR * 1.6f), hide, 0.12f * u);
                m.Cone(hip[i], V(0, 0, 0), V(0, -legLen * 0.5f, 0), tR * 1.05f, tR * 0.62f, hide, 0.08f * u);
                m.Cone(knee[i], V(0, 0, 0), V(0, -legLen * 0.46f, 0), tR * 0.62f, tR * 0.44f, hide, 0.06f * u);
                var f = ankle[i];
                m.Ellipsoid(f, V(0, 0.02f * u, 0.04f * u), V(tR * 0.8f, 0.05f * u, tR * 1.15f), hide, 0.06f * u);
                for (int c = -1; c <= 1; c++)
                {
                    var toeA = V(c * tR * 0.4f, 0.01f * u, 0.05f * u);
                    var toeB = V(c * tR * 0.55f, 0f, 0.05f * u + tR * 1.2f);
                    m.Cone(f, toeA, toeB, 0.03f * u, 0.022f * u, hide, 0.03f * u);
                    m.Cone(f, toeB, toeB + V(c * 0.01f * u, -0.02f * u, 0.05f * u), 0.014f * u, 0.003f * u, HornM, 0.004f * u).Keep();
                }
            }

            // ---- neck(s)
            for (int n = 0; n < necks.Count; n++)
            {
                var chain = necks[n];
                float r0 = bw * (L.heads > 1 ? 0.44f : 0.62f), r1 = bw * (L.heads > 1 ? 0.22f : 0.38f);
                for (int i = 0; i < chain.Count; i++)
                {
                    float ra = Mathf.Lerp(r0, r1, i / (float)chain.Count), rb = Mathf.Lerp(r0, r1, (i + 1f) / chain.Count);
                    m.Cone(chain[i], V(0, 0, 0), V(0, 0, neckSeg * (i == chain.Count - 1 ? 1.1f : 1f)), ra, rb, hide, i == 0 ? 0.11f * u : 0.07f * u);
                    float r = ra;
                    float segL = neckSeg * 1.1f;
                    m.PaintWhere(chain[i], bellyM, p => p.y < -r * 0.55f && p.y > -r * 1.5f && Mathf.Abs(p.x) < r * 1.2f && p.z > -0.03f * u && p.z < segL);
                    if (L.crest)
                        m.Cone(chain[i], V(0, r * 0.7f, neckSeg * 0.4f), V(0, r * 0.7f + 0.11f * u, neckSeg * 0.1f), 0.03f * u, 0.004f * u, spike, 0.01f * u).Keep();
                    if (L.plates)
                        m.Ellipsoid(chain[i], V(0, r * 0.82f, neckSeg * 0.5f), V(0.014f * u, 0.035f * u, 0.04f * u), spike, 0.025f * u).Keep();
                }
            }

            // ---- tail
            for (int i = 0; i < tailSegs.Count; i++)
            {
                float ra = Mathf.Lerp(bw * 0.5f, bw * 0.08f, i / (float)tailSegs.Count);
                float rb = Mathf.Lerp(bw * 0.5f, bw * 0.08f, (i + 1f) / tailSegs.Count);
                m.Cone(tailSegs[i], V(0, 0, 0), V(0, 0, -tailSeg * (i == tailSegs.Count - 1 ? 1.05f : 1f)), ra, rb, hide, i == 0 ? 0.14f * u : 0.06f * u);
                float r = ra;
                float segL = tailSeg * 1.05f;
                if (i < 5) m.PaintWhere(tailSegs[i], bellyM, p => p.y < -r * 0.6f && p.y > -r * 1.5f && Mathf.Abs(p.x) < r * 1.2f && p.z < 0.03f * u && p.z > -segL);
                if (L.plates && i < 7)
                    m.Ellipsoid(tailSegs[i], V(0, r * 0.75f, -tailSeg * 0.5f), V(0.014f * u, 0.032f * u, 0.04f * u), spike, 0.02f * u).Keep();
                if ((L.backSpikes || L.tailSpikes) && i > 0 && i < 8)
                    m.Cone(tailSegs[i], V(0, r * 0.75f, -tailSeg * 0.4f), V(0, r * 0.75f + Mathf.Lerp(0.12f, 0.06f, i / 8f) * u, -tailSeg * 0.75f),
                           0.03f * u, 0.004f * u, spike, 0.008f * u).Keep();
            }
            var tip = tailSegs[tailSegs.Count - 1];
            float tipZ = -tailSeg * 1.05f;
            if (L.tailClub)   // a knobbly club
                m.Ellipsoid(tip, V(0, 0, tipZ - 0.04f * u), V(0.14f, 0.12f, 0.17f) * u, hide, 0.04f * u).With(SdfModel.Disp.Curls, 0.02f * u, 0.12f * u);
            if (L.tailFan)    // a fan of long spikes at the tip
                for (int c = -3; c <= 3; c++)
                {
                    var dir = Quaternion.Euler(-15f + Mathf.Abs(c) * 10f, c * 22f, 0) * Vector3.back;
                    m.Cone(tip, V(0, 0, tipZ), V(0, 0, tipZ) + dir * (0.3f - Mathf.Abs(c) * 0.03f) * u, 0.03f * u, 0.003f * u, spike, 0.01f * u).Keep();
                }
            if (L.stinger)    // a curled sting held up over the back
            {
                var a = V(0, 0, tipZ);
                var b = a + V(0, 0.16f, -0.06f) * u;
                var c2 = b + V(0, 0.12f, 0.1f) * u;
                m.Cone(tip, a, b, 0.05f * u, 0.04f * u, hide, 0.02f * u);
                m.Cone(tip, b, c2, 0.04f * u, 0.004f * u, spike, 0.02f * u).Keep();
            }

            // ---- along the back
            for (int i = 0; i < 6; i++)
            {
                float z = Mathf.Lerp(-bodyLen * 0.5f, bodyLen * 0.38f, i / 5f);
                var bone = z > bodyLen * 0.12f ? chestT : bodyT;
                float lz = bone == chestT ? z - bodyLen * 0.22f : z;
                float top = bh * (z < -bodyLen * 0.3f ? 0.74f : 0.9f);
                if (L.plates)
                    m.Ellipsoid(bone, V(0, top, lz), V(0.016f * u, 0.04f * u, 0.05f * u), spike, 0.03f * u).Keep();
                if (L.backSpikes)
                    m.Cone(bone, V(0, top - 0.1f * u, lz), V(0, top + 0.16f * u, lz - 0.08f * u), 0.05f * u, 0.005f * u, spike, 0.02f * u).Keep();
            }

            // ---- belly, and spots or stripes over the back
            m.PaintWhere(bodyT, bellyM, p => p.y < -bh * 0.45f && p.y > -bh * 1.5f && Mathf.Abs(p.x) < bw * 0.62f);
            m.PaintWhere(chestT, bellyM, p => p.y < -bh * 0.35f && p.y > -bh * 1.5f && Mathf.Abs(p.x) < bw * 0.62f);
            if (L.accent.a > 0f)
            {
                var acc = AccentM;
                float cell = 0.16f * u;
                bool Mark(Vector3 p, float yMin)
                {
                    if (p.y < yMin) return false;
                    if (L.stripes) return Mathf.Repeat(p.z / cell + Mathf.Abs(p.x) / cell * 0.3f, 1f) < 0.32f;
                    float a = Mathf.Repeat(p.z / cell, 1f) - 0.5f, b = Mathf.Repeat(p.x / cell + Mathf.Floor(p.z / cell) * 0.5f, 1f) - 0.5f;
                    return a * a + b * b < 0.06f;
                }
                m.PaintWhere(bodyT, acc, p => p.z > -bodyLen * 0.7f && p.z < bodyLen * 0.3f && p.y < bh * 1.3f && Mark(p, bh * 0.15f));
                m.PaintWhere(chestT, acc, p => p.z < bodyLen * 0.15f && p.y < bh * 1.2f && Mark(p, bh * 0.2f));
                foreach (var t in tailSegs) m.PaintWhere(t, acc, p => p.z < 0.03f * u && p.z > -tailSeg * 1.05f && p.y < bw * 0.7f && Mathf.Abs(p.x) < bw * 0.7f && Mark(p, 0f));
            }

            // ---- Hiccup's saddle: a leather seat over the shoulders, strapped round the chest, with an iron frame
            if (L.saddle)
            {
                var leather = Mats.Textured(C(112, 74, 44), 0.35f, ProcTex.Kind.Leather, 2f, 0.5f);
                var strap = Mats.Textured(C(70, 46, 30), 0.35f, ProcTex.Kind.Leather, 2f, 0.5f);
                m.Ellipsoid(chestT, V(0, bh * 0.94f, -bodyLen * 0.12f), V(bw * 0.62f, 0.05f * u, bodyLen * 0.17f), leather, 0.02f * u).Keep();
                m.Ellipsoid(chestT, V(0, bh * 1.0f, bodyLen * 0.02f), V(bw * 0.42f, 0.06f * u, 0.04f * u), leather, 0.02f * u).Keep();   // the pommel
                m.PaintWhere(chestT, strap, p => Mathf.Abs(p.z + bodyLen * 0.1f) < 0.03f * u && p.y < bh * 0.9f && p.y > -bh * 1.3f && Mathf.Abs(p.x) < bw * 1.2f);
                m.PaintWhere(chestT, strap, p => Mathf.Abs(p.z + bodyLen * 0.1f) < 0.03f * u && p.y >= bh * 0.9f && Mathf.Abs(p.x) > bw * 0.55f);
            }
        }

        /// <summary>Knobbly, warty hide on the last shape, for Gronckles.</summary>
        void Lumps(SdfModel m)
        {
            if (L.lumpy) m.With(SdfModel.Disp.Curls, 0.022f * L.size, 0.2f * L.size);
        }

        // ------------------------------------------------------------------ head
        Vector3 JawPivot(float hs)
        {
            switch (L.head)
            {
                case DragonHead.Nadder: return V(0, -0.25f, -0.3f) * hs;
                case DragonHead.Gronckle: return V(0, -0.25f, -0.2f) * hs;
                case DragonHead.Zippleback: return V(0, -0.22f, -0.25f) * hs;
                case DragonHead.Stormcutter: return V(0, -0.3f, -0.2f) * hs;
                case DragonHead.Alpha: return V(0, -0.35f, -0.3f) * hs;
                default: return V(0, -0.3f, -0.35f) * hs;
            }
        }

        readonly List<(Vector3 pos, float r)> eyeSpots = new List<(Vector3, float)>();
        float mouthY, mouthW;   // head-local height and half-width of the mouth line

        /// <summary>A horn grown along a path of points (head-local), tapering from r0 to r1, blended into the skull.</summary>
        static void HornPath(SdfModel m, Transform bone, Vector3[] pts, float r0, float r1, Material mat, float k)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float ra = Mathf.Lerp(r0, r1, i / (pts.Length - 1f)), rb = Mathf.Lerp(r0, r1, (i + 1f) / (pts.Length - 1f));
                m.Cone(bone, pts[i], pts[i + 1], ra, rb, mat, i == 0 ? k : k * 0.3f).Keep();
            }
        }

        /// <summary>A fan of spikes radiating back from the head, between angles a0 and a1 round the top (0 = straight up).</summary>
        static void Crown(SdfModel m, Transform h, float hs, int count, float a0, float a1, Vector3 centre, float reach, float len, float r,
                          float back, Material mat)
        {
            for (int c = 0; c < count; c++)
            {
                float a = Mathf.Lerp(a0, a1, count == 1 ? 0.5f : c / (count - 1f)) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                var dir = (radial + Vector3.back * back).normalized;
                var basePt = centre + radial * reach;
                float l = len * (1f - 0.25f * Mathf.Abs(Mathf.Sin(a)));
                m.Cone(h, basePt * hs, (basePt + dir * l) * hs, r * hs, r * 0.12f * hs, mat, 0.04f * hs).Keep();
            }
        }

        void SculptHead(SdfModel m, Transform h, Transform jaw, float hs)
        {
            var hide = HideM;
            var bellyM = BellyM;
            var horn = HornM;
            var spike = SpikeM;
            float sn = L.snout, hl = L.hornLen;
            Vector3 H(float x, float y, float z) => new Vector3(x, y, z) * hs;
            var jp = jaw.localPosition;
            Vector3 J(float x, float y, float z) => new Vector3(x, y, z) * hs - jp;    // head-space point in jaw space
            float neckR = bw * (L.heads > 1 ? 0.28f : 0.38f);
            eyeSpots.Clear();

            // the top of the neck, so the head sits on it without a seam showing
            m.Cone(h, V(0, 0, -neckSeg * 1.2f), H(0, -0.05f, -0.35f), neckR, neckR * 1.05f, hide, 0.15f * hs);
            m.PaintWhere(h, bellyM, p => p.y < -0.38f * hs && p.z < 0.3f * hs);

            float slotY, slotZ, slotW, slotL;
            switch (L.head)
            {
                case DragonHead.Fury:
                case DragonHead.Terror:
                {
                    bool terror = L.head == DragonHead.Terror;
                    if (terror) m.Ellipsoid(h, H(0, 0.1f, -0.12f), H(0.95f, 0.64f, 0.9f), hide, 0f);
                    else m.Ellipsoid(h, H(0, 0.08f, -0.12f), H(1.02f, 0.56f, 0.9f), hide, 0f);   // broad and flat-topped
                    m.Ellipsoid(h, H(0, 0.2f, 0.42f), H(0.62f, 0.32f, 0.42f), hide, 0.25f * hs);                   // forehead down to the snout
                    for (int s = -1; s <= 1; s += 2)
                        m.Ellipsoid(h, H(s * 0.52f, -0.1f, 0.12f), H(0.42f, 0.36f, 0.55f), hide, 0.25f * hs);
                    m.Ellipsoid(h, H(0, -0.08f, 0.75f * sn), H(0.72f, 0.32f, 0.62f * sn), hide, 0.3f * hs);           // broad, flat snout
                    m.Ellipsoid(h, H(0, -0.42f, -0.3f), H(0.52f, 0.3f, 0.55f), hide, 0.2f * hs);                     // throat
                    m.Ellipsoid(jaw, J(0, -0.34f, 0.62f * sn), H(0.62f, 0.18f, 0.74f * sn), hide, 0.1f * hs);
                    slotY = -0.27f; slotZ = 0.72f * sn; slotW = 0.62f; slotL = 0.74f * sn;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (terror)
                        {
                            m.Carve(h, H(s * 0.68f, 0.13f, 0.56f), H(0.2f, 0.17f, 0.2f), 0.05f * hs);
                            m.Ellipsoid(h, H(s * 0.5f, 0.36f, 0.5f), H(0.3f, 0.08f, 0.22f), hide, 0.1f * hs);   // brow
                        }
                        else
                        {
                            // big eyes set wide at the front corners of the head, under a soft brow (not a scowl)
                            m.Carve(h, H(s * 0.66f, 0.12f, 0.56f), H(0.24f, 0.2f, 0.22f), 0.05f * hs);
                            m.Ellipsoid(h, H(s * 0.5f, 0.36f, 0.46f), H(0.28f, 0.05f, 0.2f), hide, 0.12f * hs);
                        }
                        m.Carve(h, H(s * 0.17f, 0.04f, 1.3f * sn), H(0.06f, 0.035f, 0.06f), 0.02f * hs);       // nostril
                        eyeSpots.Add((terror ? H(s * 0.58f, 0.13f, 0.52f) : H(s * 0.57f, 0.12f, 0.52f), (terror ? 0.25f : 0.26f) * hs));
                        if (terror)
                            m.Cone(h, H(s * 0.35f, 0.55f, -0.45f), H(s * 0.5f, 0.8f, -0.95f), 0.09f * hs, 0.015f * hs, horn, 0.05f * hs).Keep();
                        else
                        {
                            // the Night Fury's ear-flaps: a big pair behind the eyes, a smaller pair below, little nubs behind
                            m.Ellipsoid(h, H(s * 0.5f, 0.5f, -0.72f), H(0.07f, 0.28f, 0.72f), hide, 0.07f * hs, V(26f, -s * 24f, s * 20f)).Keep();
                            m.Ellipsoid(h, H(s * 0.74f, 0.08f, -0.55f), H(0.06f, 0.18f, 0.5f), hide, 0.06f * hs, V(10f, -s * 44f, s * 50f)).Keep();
                            m.Ellipsoid(h, H(s * 0.24f, 0.62f, -0.6f), H(0.05f, 0.1f, 0.3f), hide, 0.05f * hs, V(30f, -s * 14f, 0)).Keep();
                            m.Ellipsoid(jaw, J(s * 0.5f, -0.45f, 0.05f), H(0.05f, 0.1f, 0.22f), hide, 0.04f * hs, V(-20f, -s * 35f, 0)).Keep();
                        }
                    }
                    break;
                }
                case DragonHead.Nadder:
                    m.Ellipsoid(h, H(0, 0.1f, -0.1f), H(0.66f, 0.62f, 0.78f), hide, 0f);
                    m.Cone(h, H(0, 0, 0.3f), H(0, -0.14f, 1.5f * sn), 0.46f * hs, 0.1f * hs, hide, 0.25f * hs);
                    m.Ellipsoid(h, H(0, -0.38f, -0.25f), H(0.42f, 0.28f, 0.5f), hide, 0.2f * hs);
                    m.Cone(jaw, J(0, -0.23f, 0.0f), J(0, -0.3f, 1.42f * sn), 0.36f * hs, 0.08f * hs, hide, 0.08f * hs);
                    slotY = -0.24f; slotZ = 0.8f * sn; slotW = 0.4f; slotL = 0.75f * sn;
                    m.Cone(h, H(0, 0.16f, 1.0f * sn), H(0, 0.55f, 1.16f * sn), 0.11f * hs, 0.015f * hs, horn, 0.05f * hs).Keep();   // nose horn
                    Crown(m, h, hs, 9, -115f, 115f, new Vector3(0, 0.22f, -0.35f), 0.42f, 0.9f * hl, 0.09f, 0.9f, spike);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Carve(h, H(s * 0.5f, 0.16f, 0.28f), H(0.16f, 0.15f, 0.16f), 0.05f * hs);
                        m.Ellipsoid(h, H(s * 0.38f, 0.34f, 0.26f), H(0.22f, 0.08f, 0.2f), hide, 0.1f * hs);
                        eyeSpots.Add((H(s * 0.5f, 0.15f, 0.28f), 0.15f * hs));
                        for (int c = 0; c < 3; c++)   // spines along the jaw
                        {
                            var a = J(s * 0.28f, -0.32f, 0.2f + c * 0.3f);
                            m.Cone(jaw, a, a + new Vector3(s * 0.22f, -0.12f, -0.2f) * hs, 0.05f * hs, 0.008f * hs, spike, 0.03f * hs).Keep();
                        }
                    }
                    break;
                case DragonHead.Gronckle:
                    // a big blunt boulder of a head: a domed brow, a short broad nose, and a jutting lower jaw (an underbite)
                    m.Ellipsoid(h, H(0, 0.12f, 0.0f), H(0.86f, 0.74f, 0.86f), hide, 0f).With(SdfModel.Disp.Curls, 0.03f * hs, 0.3f * hs);
                    m.Ellipsoid(h, H(0, 0.04f, 0.62f), H(0.6f, 0.4f, 0.42f), hide, 0.22f * hs).With(SdfModel.Disp.Curls, 0.022f * hs, 0.24f * hs);
                    m.Ellipsoid(h, H(0, 0.1f, 0.98f), H(0.34f, 0.2f, 0.16f), hide, 0.14f * hs);                                   // the nose
                    m.Ellipsoid(h, H(0, -0.36f, -0.3f), H(0.62f, 0.36f, 0.56f), hide, 0.2f * hs);                                  // jowls
                    m.Ellipsoid(jaw, J(0, -0.4f, 0.62f), H(0.84f, 0.34f, 0.74f), hide, 0.14f * hs).With(SdfModel.Disp.Curls, 0.024f * hs, 0.28f * hs);
                    m.Ellipsoid(jaw, J(0, -0.3f, 1.08f), H(0.5f, 0.22f, 0.22f), hide, 0.12f * hs);                                // the underbite
                    slotY = -0.22f; slotZ = 0.62f; slotW = 0.72f; slotL = 0.5f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Carve(h, H(s * 0.16f, 0.12f, 1.12f), H(0.06f, 0.05f, 0.06f), 0.02f * hs);                                   // nostril
                        m.Ellipsoid(h, H(s * 0.36f, 0.56f, 0.42f), H(0.24f, 0.11f, 0.18f), hide, 0.1f * hs);                         // heavy brow
                        eyeSpots.Add((H(s * 0.44f, 0.4f, 0.52f), 0.11f * hs));
                        for (int c = 0; c < 4; c++)   // knobbly nubs over the head and down the cheeks
                            m.Ellipsoid(h, H(s * (0.18f + c * 0.2f), 0.8f - c * 0.2f, -0.15f - c * 0.12f), H(0.11f, 0.13f, 0.11f), horn, 0.05f * hs).Keep();
                        for (int c = 0; c < 2; c++)   // stubby tusks poking up from the underbite
                            m.Cone(jaw, J(s * (0.16f + c * 0.22f), -0.16f, 1.06f - c * 0.12f), J(s * (0.17f + c * 0.23f), 0.02f, 1.04f - c * 0.12f),
                                   0.06f * hs, 0.02f * hs, horn, 0.02f * hs).Keep();
                    }
                    break;
                case DragonHead.Nightmare:
                {
                    // long, narrow and angular: a low skull, heavy brows angled into a permanent scowl, a long snout with a
                    // bony ridge, two great horns sweeping back and up, and a frill of spines along the jaw and cheeks
                    m.Ellipsoid(h, H(0, 0.06f, -0.02f), H(0.52f, 0.42f, 0.6f), hide, 0f);
                    m.Ellipsoid(h, H(0, -0.06f, 0.95f * sn), H(0.36f, 0.28f, 1.02f * sn), hide, 0.28f * hs);
                    m.Ellipsoid(h, H(0, 0.16f, 0.95f * sn), H(0.14f, 0.12f, 0.75f * sn), hide, 0.12f * hs);                   // ridge along the snout
                    m.Ellipsoid(h, H(0, -0.4f, -0.3f), H(0.44f, 0.3f, 0.54f), hide, 0.2f * hs);
                    m.Ellipsoid(jaw, J(0, -0.32f, 0.88f * sn), H(0.33f, 0.15f, 1.0f * sn), hide, 0.1f * hs);
                    slotY = -0.24f; slotZ = 0.95f * sn; slotW = 0.32f; slotL = 1.0f * sn;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Carve(h, H(s * 0.36f, 0.13f, 0.4f), H(0.14f, 0.12f, 0.15f), 0.05f * hs);
                        m.Ellipsoid(h, H(s * 0.3f, 0.32f, 0.42f), H(0.24f, 0.09f, 0.36f), hide, 0.08f * hs, V(10f, -s * 10f, -s * 16f));   // scowling brow
                        eyeSpots.Add((H(s * 0.37f, 0.14f, 0.42f), 0.12f * hs));
                        m.Carve(h, H(s * 0.12f, 0.02f, 1.9f * sn), H(0.05f, 0.04f, 0.06f), 0.02f * hs);                            // nostril
                        m.Cone(h, H(s * 0.1f, 0.2f, 1.55f * sn), H(s * 0.12f, 0.36f, 1.45f * sn), 0.05f * hs, 0.01f * hs, horn, 0.03f * hs).Keep();   // nose horns
                        var o = H(s * 0.3f, 0.4f, -0.5f);
                        HornPath(m, h, new[] { o, o + H(s * 0.14f, 0.3f, -0.4f) * hl, o + H(s * 0.24f, 0.56f, -0.95f) * hl,
                                               o + H(s * 0.22f, 0.9f, -1.45f) * hl, o + H(s * 0.12f, 1.25f, -1.7f) * hl }, 0.17f * hs, 0.02f * hs, horn, 0.06f * hs);
                        for (int c = 0; c < 5; c++)   // a frill of spines down the cheek and jaw
                        {
                            var a = H(s * 0.42f, 0.05f - c * 0.1f, 0.1f - c * 0.16f);
                            m.Cone(h, a, a + H(s * 0.32f, 0.04f - c * 0.02f, -0.36f), 0.055f * hs, 0.008f * hs, spike, 0.03f * hs).Keep();
                        }
                    }
                    break;
                }
                case DragonHead.Zippleback:
                    m.Ellipsoid(h, H(0, 0.08f, -0.1f), H(0.5f, 0.5f, 0.7f), hide, 0f);
                    m.Cone(h, H(0, 0, 0.2f), H(0, -0.08f, 1.4f * sn), 0.38f * hs, 0.14f * hs, hide, 0.2f * hs);
                    m.Ellipsoid(h, H(0, -0.32f, -0.25f), H(0.34f, 0.24f, 0.45f), hide, 0.15f * hs);
                    m.Cone(jaw, J(0, -0.22f, 0.0f), J(0, -0.26f, 1.36f * sn), 0.3f * hs, 0.1f * hs, hide, 0.08f * hs);
                    slotY = -0.2f; slotZ = 0.8f * sn; slotW = 0.34f; slotL = 0.7f * sn;
                    m.Cone(h, H(0, 0.42f, -0.2f), H(0, 0.72f, -0.95f), 0.1f * hs, 0.015f * hs, horn, 0.05f * hs).Keep();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Carve(h, H(s * 0.36f, 0.18f, 0.26f), H(0.13f, 0.12f, 0.13f), 0.04f * hs);
                        eyeSpots.Add((H(s * 0.36f, 0.18f, 0.26f), 0.12f * hs));
                        m.Cone(h, H(s * 0.35f, 0.25f, -0.45f), H(s * 0.6f, 0.35f, -0.8f), 0.06f * hs, 0.01f * hs, spike, 0.04f * hs).Keep();
                    }
                    break;
                case DragonHead.Stormcutter:
                    m.Ellipsoid(h, H(0, 0.12f, -0.05f), H(0.92f, 0.82f, 0.72f), hide, 0f);
                    m.Cone(h, H(0, 0.02f, 0.45f), H(0, -0.25f, 1.05f * sn), 0.36f * hs, 0.07f * hs, hide, 0.15f * hs);
                    m.Ellipsoid(h, H(0, -0.4f, -0.25f), H(0.45f, 0.3f, 0.5f), hide, 0.2f * hs);
                    m.Cone(jaw, J(0, -0.3f, 0.1f), J(0, -0.36f, 1.0f * sn), 0.3f * hs, 0.06f * hs, hide, 0.08f * hs);
                    slotY = -0.28f; slotZ = 0.6f * sn; slotW = 0.32f; slotL = 0.5f * sn;
                    m.PaintWhere(h, bellyM, p => p.z > 0.3f * hs && p.y < 0.55f * hs);   // the pale face
                    Crown(m, h, hs, 11, -125f, 125f, new Vector3(0, 0.2f, -0.25f), 0.62f, 0.95f * hl, 0.1f, 0.55f, horn);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Carve(h, H(s * 0.38f, 0.2f, 0.58f), H(0.16f, 0.15f, 0.14f), 0.05f * hs);
                        m.Ellipsoid(h, H(s * 0.34f, 0.4f, 0.5f), H(0.24f, 0.08f, 0.16f), hide, 0.1f * hs);
                        eyeSpots.Add((H(s * 0.38f, 0.2f, 0.56f), 0.15f * hs));
                    }
                    break;
                case DragonHead.Alpha:
                case DragonHead.Queen:
                {
                    bool alpha = L.head == DragonHead.Alpha;
                    m.Ellipsoid(h, H(0, 0.08f, -0.08f), alpha ? H(0.95f, 0.8f, 0.95f) : H(1.08f, 0.7f, 0.95f), hide, 0f);
                    m.Ellipsoid(h, H(0, -0.1f, 0.75f), alpha ? H(0.7f, 0.42f, 0.75f) : H(0.82f, 0.38f, 0.55f), hide, 0.3f * hs);
                    m.Ellipsoid(h, H(0, -0.45f, -0.25f), H(0.62f, 0.34f, 0.6f), hide, 0.2f * hs);
                    m.Ellipsoid(jaw, J(0, -0.42f, 0.55f), alpha ? H(0.66f, 0.24f, 0.8f) : H(0.78f, 0.22f, 0.66f), hide, 0.1f * hs);
                    slotY = -0.34f; slotZ = 0.7f; slotW = alpha ? 0.62f : 0.74f; slotL = 0.7f;
                    if (alpha)
                    {
                        Crown(m, h, hs, 13, -150f, 150f, new Vector3(0, 0.25f, -0.35f), 0.7f, 1.7f * hl, 0.14f, 0.7f, horn);
                        for (int s = -1; s <= 1; s += 2)   // the great tusks
                            HornPath(m, h, new[] { H(s * 0.45f, -0.3f, 0.9f), H(s * 0.78f, -0.78f, 1.5f), H(s * 0.88f, -0.95f, 2.3f), H(s * 0.76f, -0.62f, 3.0f) },
                                     0.2f * hs, 0.03f * hs, horn, 0.1f * hs);
                    }
                    else
                    {
                        Crown(m, h, hs, 9, -110f, 110f, new Vector3(0, 0.2f, -0.4f), 0.75f, 0.9f * hl, 0.12f, 1.2f, horn);
                        for (int s = -1; s <= 1; s += 2)
                            HornPath(m, h, new[] { H(s * 0.5f, 0.45f, -0.3f), H(s * 0.85f, 0.95f, -0.8f), H(s * 1.0f, 1.2f, -1.5f) }, 0.2f * hs, 0.03f * hs, horn, 0.1f * hs);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ellipsoid(h, H(s * 0.5f, 0.42f, 0.35f), H(0.34f, 0.12f, 0.28f), hide, 0.12f * hs);
                        if (alpha) eyeSpots.Add((H(s * 0.56f, 0.2f, 0.42f), 0.12f * hs));
                        else
                        {
                            eyeSpots.Add((H(s * 0.62f, 0.18f, 0.36f), 0.09f * hs));
                            eyeSpots.Add((H(s * 0.74f, 0.22f, 0.12f), 0.08f * hs));
                            eyeSpots.Add((H(s * 0.82f, 0.24f, -0.12f), 0.07f * hs));
                        }
                    }
                    break;
                }
                default:   // Wild, Gripper
                {
                    bool nightmare = false;
                    m.Ellipsoid(h, H(0, 0.1f, -0.15f), H(0.72f, 0.62f, 0.88f), hide, 0f);
                    m.Ellipsoid(h, H(0, -0.08f, 0.85f * sn), H(0.48f, 0.34f, 0.9f * sn), hide, 0.3f * hs);
                    m.Ellipsoid(h, H(0, -0.4f, -0.3f), H(0.46f, 0.3f, 0.52f), hide, 0.2f * hs);
                    m.Ellipsoid(jaw, J(0, -0.36f, 0.75f * sn), H(0.44f, 0.18f, 0.95f * sn), hide, 0.1f * hs);
                    slotY = -0.3f; slotZ = 0.85f * sn; slotW = 0.42f; slotL = 0.9f * sn;
                    float hornK = nightmare ? 1f : 0.6f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Carve(h, H(s * 0.42f, 0.18f, 0.32f), H(0.15f, 0.13f, 0.15f), 0.05f * hs);
                        m.Ellipsoid(h, H(s * 0.36f, 0.36f, 0.3f), H(0.28f, 0.12f, 0.3f), hide, 0.12f * hs);
                        eyeSpots.Add((H(s * 0.43f, 0.18f, 0.32f), 0.14f * hs));
                        var o = H(s * 0.36f, 0.45f, -0.35f);
                        HornPath(m, h, new[] { o, o + H(s * 0.2f, 0.4f, -0.6f) * hl * hornK, o + H(s * 0.32f, 0.5f, -1.25f) * hl * hornK,
                                               o + H(s * 0.36f, 0.3f, -1.85f) * hl * hornK }, 0.17f * hs, 0.02f * hs, horn, 0.06f * hs);
                        for (int c = 0; c < 3; c++)   // spines down the cheek
                        {
                            var a = H(s * 0.5f, -0.05f - c * 0.12f, -0.15f - c * 0.15f);
                            m.Cone(h, a, a + H(s * 0.25f, -0.05f, -0.3f), 0.05f * hs, 0.008f * hs, spike, 0.03f * hs).Keep();
                        }
                        if (L.head == DragonHead.Gripper)   // curved mandibles reaching forward from the jaw
                            HornPath(m, jaw, new[] { J(s * 0.38f, -0.38f, 0.3f), J(s * 0.62f, -0.42f, 0.9f), J(s * 0.48f, -0.4f, 1.45f), J(s * 0.2f, -0.36f, 1.7f) },
                                     0.1f * hs, 0.015f * hs, horn, 0.05f * hs);
                    }
                    break;
                }
            }

            // eyelids: a hooded upper lid and a soft lower one hugging each eyeball, so the eyes sit in the face
            // instead of looking like marbles pressed into it
            foreach (var (pos, r) in eyeSpots)
            {
                m.Ellipsoid(h, pos, Vector3.one * r * 1.05f, hide, 0.02f * hs).Clip(V(0, -1, 0), -(pos.y + r * 0.62f));
                m.Ellipsoid(h, pos, Vector3.one * r * 1.03f, hide, 0.02f * hs).Clip(V(0, 1, 0), pos.y - r * 0.82f);
            }

            // the mouth: a slot carved between the jaws, lined in red, which shows when the jaw drops
            mouthY = slotY * hs; mouthW = slotW * hs;
            m.Carve(h, H(0, slotY, slotZ), H(slotW, 0.04f, slotL), 0.03f * hs);
            float y0 = (slotY - 0.05f) * hs, y1 = (slotY + 0.05f) * hs, z0 = (slotZ - slotL) * hs + 0.1f * hs;
            var mouthM = L.head == DragonHead.Fury || L.head == DragonHead.Gronckle ? Mats.Lit(Color.Lerp(L.body, Color.black, 0.55f), 0.3f) : MouthM;
            m.PaintWhere(h, mouthM, p => p.y > y0 && p.y < y1 && p.z > z0 && Mathf.Abs(p.x) < slotW * hs * 0.98f);
        }

        /// <summary>Eyes and teeth: small rigid parts on the head and jaw.</summary>
        void HeadDetails(Transform h, Transform jaw, float hs)
        {
            var eyeM = L.glowEyes ? Mats.Emissive(L.eyes, (Color)L.eyes * 2.5f) : Mats.Emissive(L.eyes, (Color)L.eyes * 0.35f, 0.92f);
            var pupilM = Mats.Lit(C(8, 8, 8), 0.95f);
            foreach (var (pos, r) in eyeSpots)
            {
                float side = Mathf.Sign(pos.x);
                // the eye looks out to the side and a little forward
                var look = (new Vector3(side * 0.75f, 0.05f, L.head == DragonHead.Stormcutter ? 1.1f : L.head == DragonHead.Fury || L.head == DragonHead.Terror ? 0.85f : 0.6f)).normalized;
                Part(h, Sphere, pos, Vector3.one * r * 2f, eyeM, name: "Eye");
                float pw = L.head == DragonHead.Fury ? 0.42f : 0.22f;
                var slit = Part(h, Sphere, pos + look * r * 0.92f, V(r * pw, r * 1.4f, r * 0.12f), pupilM, name: "Pupil");
                slit.transform.localRotation = Quaternion.LookRotation(look, Vector3.up);
                pupils.Add(slit.transform);
                pupilBase.Add(slit.transform.localScale);
            }
            bool retract = L.head == DragonHead.Fury || L.head == DragonHead.Terror;   // a Night Fury's teeth are retracted until it snarls
            var tooth = Mats.Lit(C(240, 236, 220), 0.6f);
            var jp = jaw.localPosition;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                {
                    float z = (0.35f + k * 0.22f) * hs * L.snout;
                    float x = Mathf.Min(0.3f * hs, mouthW * 0.75f) * (1f - k * 0.12f);
                    var t1 = MeshPart(h, Loft(new[] { new Ring(0f, 0.035f * hs, 0.035f * hs), new Ring(0.09f * hs, 0.004f * hs, 0.004f * hs) }, 6),
                                      V(s * x, mouthY + 0.045f * hs, z), Vector3.one, tooth, V(180, 0, 0), "Tooth");
                    var t2 = MeshPart(jaw, Loft(new[] { new Ring(0f, 0.03f * hs, 0.03f * hs), new Ring(0.08f * hs, 0.004f * hs, 0.004f * hs) }, 6),
                                      V(s * x * 0.9f, mouthY - 0.045f * hs - jp.y, z + 0.1f * hs - jp.z), Vector3.one, tooth, name: "Tooth");
                    if (retract)
                    {
                        t1.SetActive(false); t2.SetActive(false);
                        snarlTeeth.Add(t1); snarlTeeth.Add(t2);
                    }
                }
        }

        // ------------------------------------------------------------------ tail fins
        void BuildTailEnd(float u)
        {
            var tip = Pivot(tailSegs[tailSegs.Count - 1], V(0, 0, -tailSeg * 0.9f), "TailTip");
            var memb = Mats.Lit(L.wing, 0.3f);
            if (L.tailFin)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    bool red = L.redFin && s < 0;
                    var m = red ? Mats.Lit(C(176, 36, 32), 0.4f) : memb;
                    var pts = new[] { V(s * 0.04f * u, 0, 0.12f * u), V(s * 0.2f * u, 0, 0.1f * u), V(s * 0.32f * u, 0, -0.02f * u), V(s * 0.3f * u, 0, -0.12f * u),
                                      V(s * 0.18f * u, 0, -0.2f * u), V(s * 0.05f * u, 0, -0.22f * u) };
                    NoShadow(MeshPart(tip, Membrane(Vector3.zero, pts), Vector3.zero, Vector3.one, m, V(0, 0, s * -8f), red ? "Prosthetic" : "TailFin"));
                    if (red)
                    {
                        // the prosthetic's frame, and a white emblem painted on it
                        var iron = Mats.Lit(C(70, 70, 76), 0.6f, 0.8f);
                        MeshPart(tip, Loft(new[] { new Ring(0f, 0.008f * u, 0.008f * u), new Ring(0.3f * u, 0.006f * u, 0.006f * u) }, 6), Vector3.zero, Vector3.one,
                                 iron, V(0, 0, 90f + 10f), "Rod");
                        Part(tip, Sphere, V(-0.19f * u, 0.004f * u, -0.04f * u), V(0.06f * u, 0.004f * u, 0.06f * u), Mats.Lit(C(236, 232, 222), 0.4f), name: "Emblem");
                    }
                }
                if (L.head == DragonHead.Fury)   // a Night Fury's smaller pair of fins further up the tail
                {
                    var mid = Pivot(tailSegs[4], V(0, 0, -tailSeg * 0.5f), "TailFins2");
                    for (int s = -1; s <= 1; s += 2)
                        NoShadow(MeshPart(mid, Membrane(Vector3.zero, new[] { V(s * 0.03f * u, 0, 0.06f * u), V(s * 0.17f * u, 0, -0.02f * u), V(s * 0.12f * u, 0, -0.1f * u),
                                                                              V(s * 0.03f * u, 0, -0.12f * u) }), Vector3.zero, Vector3.one, memb, name: "TailFin"));
                }
            }
        }

        // ------------------------------------------------------------------ wings
        static Mesh Bone(float len, float r0, float r1) =>
            Loft(new[] { new Ring(-r0 * 0.6f, r0 * 0.6f, r0 * 0.6f), new Ring(0f, r0, r0), new Ring(len, r1, r1), new Ring(len + r1 * 0.8f, r1 * 0.4f, r1 * 0.4f) }, 10);

        void BuildWing(float s, Vector3 at, float span, float u)
        {
            var root = Pivot(bodyT, at, "Wing");
            int i = wing.Count;
            wing.Add(root);
            var boneM = Mats.Textured(Color.Lerp(L.body, Color.black, 0.12f), L.shine, ProcTex.Kind.Hide, 2.6f / L.size, 0.06f);
            var d = new WingData { side = s, armLen = span * 0.4f, flank = V(s * 0.04f * u, -0.02f * u, -0.62f * u) };
            d.armOpen = new Vector3(s, 0.12f, -0.1f).normalized;
            d.armClosed = new Vector3(s * 0.32f, 0.02f, -1f).normalized;
            d.arm = Pivot(root, Vector3.zero, "Arm");
            MeshPart(d.arm, Bone(d.armLen, 0.034f * u, 0.022f * u), Vector3.zero, Vector3.one, boneM, name: "ArmBone");
            Part(root, Sphere, Vector3.zero, Vector3.one * 0.08f * u, boneM, name: "Shoulder");
            d.hand = Pivot(root, Vector3.zero, "Hand");
            Part(d.hand, Sphere, Vector3.zero, Vector3.one * 0.048f * u, boneM, name: "Wrist");
            Part(d.hand, Sphere, V(s * 0.01f * u, 0.04f * u, 0.03f * u), V(0.025f, 0.06f, 0.025f) * u, HornM, V(-30f, 0, 0), "Thumb");
            var f = new[] { V(s * span * 0.62f, 0.02f * u, -0.18f * u), V(s * span * 0.52f, 0, -0.5f * u), V(s * span * 0.32f, 0, -0.7f * u), V(s * span * 0.1f, 0, -0.68f * u) };
            d.fing = new Transform[4]; d.fOpen = new Vector3[4]; d.fClosed = new Vector3[4]; d.fLen = new float[4]; d.tips = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                d.fOpen[k] = f[k].normalized;
                d.fClosed[k] = new Vector3(s * (0.3f + 0.06f * k), -0.45f - 0.25f * k, -0.85f).normalized;
                d.fLen[k] = f[k].magnitude;
                d.fing[k] = Pivot(root, Vector3.zero, "Finger");
                MeshPart(d.fing[k], Bone(d.fLen[k], 0.018f * u, 0.006f * u), Vector3.zero, Vector3.one, boneM, name: "Bone");
            }
            wings.Add(d);
            PoseWing(d, 0f);
            // the membrane runs from the shoulder along the arm and fingers, scalloped between the finger tips, back to the flank
            var mesh = Membrane(Vector3.zero, MembranePoints(i));
            mesh.MarkDynamic();
            membrane.Add(mesh);
            NoShadow(MeshPart(root, mesh, Vector3.zero, Vector3.one, Mats.Lit(L.wing, 0.12f), name: "Membrane"));
        }

        static void PoseWing(WingData d, float o)
        {
            var armDir = Vector3.Slerp(d.armClosed, d.armOpen, o).normalized;
            d.arm.localRotation = Quaternion.FromToRotation(Vector3.up, armDir);
            d.handPos = armDir * d.armLen;
            d.hand.localPosition = d.handPos;
            for (int k = 0; k < d.fing.Length; k++)
            {
                var dir = Vector3.Slerp(d.fClosed[k], d.fOpen[k], o).normalized;
                float ls = Mathf.Lerp(0.55f, 1f, o);
                d.fing[k].localPosition = d.handPos;
                d.fing[k].localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                d.fing[k].localScale = new Vector3(1f, ls, 1f);
                d.tips[k] = d.handPos + dir * d.fLen[k] * ls;
            }
        }

        /// <summary>A double-sided fan of triangles from `root` through the points (a wing or fin membrane).</summary>
        static Mesh Membrane(Vector3 root, Vector3[] pts)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int b = verts.Count;
                verts.Add(root);
                verts.AddRange(pts);
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    if (side == 0) { tris.Add(b); tris.Add(b + 1 + i); tris.Add(b + 2 + i); }
                    else { tris.Add(b); tris.Add(b + 2 + i); tris.Add(b + 1 + i); }
                }
            }
            var m = new Mesh { name = "Membrane" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        Vector3[] MembranePoints(int i)
        {
            var d = wings[i];
            var W = d.handPos;
            Vector3 Scallop(int k) => W + ((d.tips[k] + d.tips[k + 1]) * 0.5f - W) * 0.86f;
            return new[] { W, d.tips[0], Scallop(0), d.tips[1], Scallop(1), d.tips[2], Scallop(2), d.tips[3], d.flank };
        }

        void UpdateMembrane(int i)
        {
            var pts = MembranePoints(i);
            var verts = new Vector3[(pts.Length + 1) * 2];
            for (int side = 0; side < 2; side++)
            {
                int b = side * (pts.Length + 1);
                verts[b] = Vector3.zero;
                for (int k = 0; k < pts.Length; k++) verts[b + 1 + k] = pts[k];
            }
            membrane[i].vertices = verts;
            membrane[i].RecalculateNormals();
            membrane[i].RecalculateBounds();
        }

        // ------------------------------------------------------------------ animation
        public override void Animate(float dt)
        {
            t += dt;
            float u = L.size;
            float target = Mathf.Clamp01(speed / (2.2f * Mathf.Max(0.5f, u * 0.6f)));
            w = dt > 0f ? Mathf.SmoothDamp(w, target, ref wVel, 0.12f, Mathf.Infinity, dt) : target;
            phase += dt * (1.2f + speed * 2.2f / Mathf.Max(0.35f, u));

            // a diagonal gait: front-left with back-right (a biped just alternates its two legs)
            float stride = (L.legCount == 2 ? 26f : 32f) * w;
            for (int i = 0; i < 4; i++)
            {
                if (hip[i] == null) continue;
                bool diag = i == 0 || i == 3;
                float ph = phase + (diag ? 0f : Mathf.PI);
                float swing = Mathf.Sin(ph) * stride;
                float lift = Mathf.Max(0f, Mathf.Cos(ph)) * 40f * w;
                bool front = i < 2;
                hip[i].localRotation = Quaternion.Euler(swing + (front ? -8f : 12f) - basePitch, 0, 0);
                knee[i].localRotation = Quaternion.Euler(front ? -lift - 10f : lift * 0.6f - 18f, 0, 0);
                ankle[i].localRotation = Quaternion.Euler(front ? 18f + lift * 0.5f : 6f - lift * 0.3f, 0, 0);
            }

            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * u * w + Mathf.Sin(t * 1.4f) * 0.012f * u;
            float breathe = 1f + Mathf.Sin(t * 1.8f) * 0.012f;
            bodyT.localPosition = V(0, bodyY + 0.07f * u + bob, 0);
            bodyT.localRotation = Quaternion.Euler(basePitch + Mathf.Sin(phase * 2f) * 1.5f * w, Mathf.Sin(phase) * 3f * w, Mathf.Sin(phase) * 2f * w);
            bodyT.localScale = new Vector3(breathe, breathe, 1f);
            chestT.localRotation = Quaternion.Euler(0, -Mathf.Sin(phase) * 3f * w, 0);

            // acting: a snarl drops the head and bares the teeth, a happy dragon tilts its head with its mouth open,
            // a talking one works its jaw; the pupils narrow or widen with the mood
            float ease = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 7f);
            bool snarl = mood == Mood.Snarl || mood == Mood.Angry || mood == Mood.Evil;
            float jawT = mood switch
            {
                Mood.Snarl => 20f, Mood.Angry => 14f, Mood.Evil => 10f, Mood.Happy => 13f, Mood.Grin => 16f, Mood.Surprised => 20f, _ => 0f,
            };
            if (talking) jawT = Mathf.Max(jawT, 5f + 18f * Mathf.Clamp01(Noise(t * 6.5f, 7.3f) * 1.6f - 0.3f));
            float pitchT = mood switch
            {
                Mood.Snarl => 16f, Mood.Angry => 12f, Mood.Evil => 8f, Mood.Sad => 18f, Mood.Worried => 10f, Mood.Happy => -8f, Mood.Grin => -6f,
                Mood.Surprised => -14f, Mood.Smug => -10f, _ => 0f,
            };
            float rollT = mood == Mood.Happy || mood == Mood.Grin ? 16f * Mathf.Sin(t * 0.8f + 0.6f) : mood == Mood.Smug ? 9f : 0f;
            float pupilT = mood switch { Mood.Happy => 3.6f, Mood.Grin => 3.2f, Mood.Sad => 3f, Mood.Worried => 2.4f, Mood.Surprised => 2.6f, _ => snarl ? 0.45f : 1f };
            dJaw = Mathf.Lerp(dJaw, jawT, talking ? 1f - Mathf.Exp(-dt * 20f) : ease);
            dPitch = Mathf.Lerp(dPitch, pitchT, ease);
            dRoll = Mathf.Lerp(dRoll, rollT, ease);
            dPupil = Mathf.Lerp(dPupil, pupilT, ease);
            float yawT = 0f;
            if (hasLook)
            {
                var d = transform.InverseTransformPoint(lookAt);
                yawT = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -75f, 75f);
            }
            dYaw = Mathf.Lerp(dYaw, yawT, ease);
            for (int k = 0; k < pupils.Count; k++)
            {
                var b = pupilBase[k];
                float wide = Mathf.Min(dPupil, 5f);
                pupils[k].localScale = new Vector3(b.x * wide, b.y * (wide > 1f ? Mathf.Lerp(1f, 0.72f, (wide - 1f) / 3f) : 1f), b.z);
            }
            foreach (var tooth in snarlTeeth) if (tooth) tooth.SetActive(snarl && dJaw > 6f);

            // necks rise in an S; heads look around now and then (droop when stunned); twin heads splay apart and
            // look about on their own
            for (int n = 0; n < necks.Count; n++)
            {
                var chain = necks[n];
                float own = n * 2.3f;
                float splay = necks.Count > 1 ? (n == 0 ? -1f : 1f) * 24f : 0f;
                float look = hasLook ? dYaw + Mathf.Sin(t * 0.4f + own) * 4f
                                     : Mathf.Sin(t * 0.6f + own) * 20f * (1f - w) + Mathf.Sin(t * 0.23f + own) * 10f;
                for (int i = 0; i < chain.Count; i++)
                {
                    float pitch = stunned ? 18f : (i == 0 ? -32f - basePitch : i < 3 ? -8f : 12f) * Mathf.Lerp(1f, 0.6f, w) + dPitch * (i < 2 ? 0.25f : 0.1f);
                    float yaw = look / chain.Count + (i == 0 ? splay : i == 2 ? -splay * 0.6f : 0f);
                    chain[i].localRotation = Quaternion.Euler(pitch + Mathf.Sin(t * 1.3f + i * 0.5f + own) * 2f, yaw, Mathf.Sin(phase - i * 0.6f) * 2f * w);
                }
                heads[n].localRotation = Quaternion.Euler(stunned ? 50f : 30f * Mathf.Lerp(1f, 0.8f, w) + Mathf.Sin(t * 0.9f + own) * 4f + dPitch * 0.6f,
                                                          look * 0.4f, dRoll * (n == 0 ? 1f : -1f));
                float open = stunned ? 6f : Mathf.Max(Mathf.Max(0f, Mathf.Sin(t * 0.7f + own) - 0.85f) * 120f + w * 6f, dJaw);
                jaws[n].localRotation = Quaternion.Euler(open, 0, 0);
            }

            // tail swings in a travelling wave
            for (int i = 0; i < tailSegs.Count; i++)
            {
                float k = i / (float)tailSegs.Count;
                float yaw = Mathf.Sin(t * (1.6f + w * 3f) - i * 0.55f) * (6f + 6f * w) * (0.4f + k);
                float pitch = i == 0 ? -16f - basePitch * 0.6f : i < 3 ? 2f : 3f;
                tailSegs[i].localRotation = Quaternion.Euler(pitch, yaw, 0);
            }

            // wings: folded along the back; they half-open and beat when running, and stretch now and then at rest
            flap += dt * (3f + w * 7f);
            float stretch = Mathf.Clamp01(Mathf.Sin(t * 0.31f) * 3f - 2.4f);
            float open01 = Mathf.Max(w * 0.85f, stretch);
            for (int i = 0; i < wing.Count; i++)
            {
                float s = wings[i].side;
                float beat = Mathf.Sin(flap - (i / 2) * 0.8f) * 35f * open01;
                wing[i].localRotation = Quaternion.Euler(0, 0, s * beat);
                PoseWing(wings[i], open01);
                UpdateMembrane(i);
            }
        }
    }
}
