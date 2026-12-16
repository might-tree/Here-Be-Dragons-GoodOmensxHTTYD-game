using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GoodOmens
{
    /// <summary>
    /// Helpers for building things out of meshes made in code: Unity's primitives, smooth "lofts" (tubes with an
    /// elliptical cross-section that changes along their length, used for bodies, coats and robes), a sculpted head
    /// and a gable roof. No colliders are attached.
    /// </summary>
    public static class Shapes
    {
        public const PrimitiveType Cube = PrimitiveType.Cube;
        public const PrimitiveType Sphere = PrimitiveType.Sphere;
        public const PrimitiveType Capsule = PrimitiveType.Capsule;
        public const PrimitiveType Cylinder = PrimitiveType.Cylinder;

        static readonly Dictionary<PrimitiveType, Mesh> prims = new Dictionary<PrimitiveType, Mesh>();
        static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();
        static Mesh prism;

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        public static Mesh GetMesh(PrimitiveType t)
        {
            if (!prims.TryGetValue(t, out var m) || m == null)
            {
                var go = GameObject.CreatePrimitive(t);
                m = go.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(go);
                prims[t] = m;
            }
            return m;
        }

        public static GameObject Part(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Material mat,
                                      Vector3 euler = default, string name = null)
            => MeshPart(parent, GetMesh(t), pos, scale, mat, euler, name ?? t.ToString());

        public static GameObject MeshPart(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat,
                                          Vector3 euler = default, string name = "Part")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (parent != null) go.layer = parent.gameObject.layer;
            return go;
        }

        public static GameObject NoShadow(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            return go;
        }

        public static Transform Pivot(Transform parent, Vector3 pos, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            if (parent != null) t.gameObject.layer = parent.gameObject.layer;
            return t;
        }

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayer(c.gameObject, layer);
        }

        // ------------------------------------------------------------------ lofts
        /// <summary>One cross-section of a loft: height, half-width (x), half-depth (z) and a forward offset.</summary>
        public struct Ring
        {
            public float y, w, d, z;
            public Ring(float y, float w, float d, float z = 0f) { this.y = y; this.w = w; this.d = d; this.z = z; }
        }

        /// <summary>
        /// A smooth tube through the rings (bottom to top), capped at both ends. `open` leaves a gap of that many
        /// degrees at the front (+z), for coats worn open; `squareness` &gt; 0 makes the cross-section boxier.
        /// </summary>
        public static Mesh Loft(Ring[] rings, int seg = 20, float open = 0f, float squareness = 0f, bool caps = true)
        {
            var key = new System.Text.StringBuilder("L");
            foreach (var r in rings) key.Append($"{r.y:F3},{r.w:F3},{r.d:F3},{r.z:F3};");
            key.Append($"{seg}|{open:F1}|{squareness:F2}|{caps}");
            if (made.TryGetValue(key.ToString(), out var cached) && cached != null) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            int n = rings.Length;
            float gap = open * Mathf.Deg2Rad;
            int cols = seg + 1;
            for (int i = 0; i < n; i++)
            {
                var r = rings[i];
                for (int k = 0; k <= seg; k++)
                {
                    // angle 0 = front (+z); go round through the sides to the back
                    float a = gap * 0.5f + (Mathf.PI * 2f - gap) * k / seg;
                    float s = Mathf.Sin(a), c = Mathf.Cos(a);
                    if (squareness > 0f)
                    {
                        float p = 2f / (2f + squareness * 6f);
                        s = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), p);
                        c = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), p);
                    }
                    verts.Add(new Vector3(s * r.w, r.y, c * r.d + r.z));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < seg; k++)
                {
                    int a = i * cols + k, b = a + 1, c = a + cols, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            if (caps && open <= 0f)
            {
                foreach (int end in new[] { 0, n - 1 })
                {
                    var r = rings[end];
                    int centre = verts.Count;
                    verts.Add(new Vector3(0, r.y, r.z));
                    int start = verts.Count;
                    for (int k = 0; k <= seg; k++) verts.Add(verts[end * cols + k]);
                    for (int k = 0; k < seg; k++)
                    {
                        if (end == 0) { tris.Add(centre); tris.Add(start + k + 1); tris.Add(start + k); }
                        else { tris.Add(centre); tris.Add(start + k); tris.Add(start + k + 1); }
                    }
                }
            }
            // an open coat is seen from inside too, so give it a lining
            var mesh = Finish(verts, tris, open > 0f, "Loft");
            made[key.ToString()] = mesh;
            return mesh;
        }

        /// <summary>
        /// Builds the mesh with smooth normals. Two-sided meshes get a second, separate copy of the vertices with
        /// flipped normals for the back faces (sharing vertices would average the normals away to nothing).
        /// </summary>
        static Mesh Finish(List<Vector3> verts, List<int> tris, bool twoSided, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (twoSided)
            {
                var normals = new List<Vector3>();
                mesh.GetNormals(normals);
                int n = verts.Count, count = tris.Count;
                var allVerts = new List<Vector3>(verts);
                allVerts.AddRange(verts);
                var allNormals = new List<Vector3>(normals);
                foreach (var nm in normals) allNormals.Add(-nm);
                var allTris = new List<int>(tris);
                for (int i = 0; i < count; i += 3) { allTris.Add(tris[i] + n); allTris.Add(tris[i + 2] + n); allTris.Add(tris[i + 1] + n); }
                mesh.Clear();
                mesh.SetVertices(allVerts);
                mesh.SetNormals(allNormals);
                mesh.SetTriangles(allTris, 0);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A sculpted head, 1 unit tall, with its chin at y=0: rounded cranium, cheekbones, a jaw that narrows to
        /// the chin, a flatter face and a hint of brow. jaw: 0 = narrow and pointed, 1 = broad and round.
        /// </summary>
        /// <summary>GLSL-style smoothstep (Unity's Mathf.SmoothStep is an interpolation, not this).</summary>
        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>The latitude parameter v of the head at height h (0 = chin, 1 = crown).</summary>
        static float Lat(float h) => 0.5f + Mathf.Asin(Mathf.Clamp(2f * h - 1f, -1f, 1f)) / Mathf.PI;

        /// <summary>A point on the sculpted head: v = 0 (chin) .. 1 (crown), a = angle round from the front.</summary>
        static Vector3 HeadPoint(float v, float a, float jaw, float cheek, float chin)
        {
            float phi = Mathf.PI * (v - 0.5f);
            float y = Mathf.Sin(phi), ring = Mathf.Cos(phi);
            float x = Mathf.Sin(a) * ring, z = Mathf.Cos(a) * ring;
            float low = Mathf.Clamp01(-y);
            // the lower face narrows towards the chin
            float narrow = Mathf.Lerp(1f, Mathf.Lerp(0.42f, 0.8f, jaw), Mathf.SmoothStep(0f, 1f, low * 1.15f));
            x *= narrow;
            // the face is flatter than the back of the skull, and the chin sits forward
            if (z > 0f) z *= Mathf.Lerp(0.82f, 0.95f, low) + chin * 0.12f * low;
            else z *= 1.08f;
            // cheekbones and a brow ridge
            float front = Mathf.Clamp01(z * 1.4f);
            x *= 1f + cheek * 0.07f * Mathf.Exp(-Mathf.Pow((y + 0.05f) / 0.18f, 2f)) * front;
            z += 0.05f * Mathf.Exp(-Mathf.Pow((y - 0.22f) / 0.08f, 2f)) * Mathf.Exp(-x * x * 8f) * front;
            x *= 0.8f;                           // heads are narrower than they are deep
            return new Vector3(x * 0.5f, (y + 1f) * 0.5f, z * 0.52f);
        }

        public static Mesh Head(float jaw = 0.6f, float cheek = 0.5f, float chin = 0.5f)
        {
            string key = $"H{jaw:F2},{cheek:F2},{chin:F2}";
            if (made.TryGetValue(key, out var cached) && cached != null) return cached;
            int lat = 24, lon = 32;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= lat; i++)
                for (int k = 0; k <= lon; k++)
                    verts.Add(HeadPoint(i / (float)lat, Mathf.PI * 2f * k / lon, jaw, cheek, chin));
            int cols = lon + 1;
            for (int i = 0; i < lat; i++)
                for (int k = 0; k < lon; k++)
                {
                    int a = i * cols + k, b = a + 1, c = a + cols, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            var mesh = new Mesh { name = "Head" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            made[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// A shell of hair fitted over Head(jaw, cheek, chin). Its lower edge sits at height `front` over the
        /// forehead, `side` over the ears and `back` at the nape (0 = chin, 1 = crown). `thick` pushes it out from
        /// the scalp, `lift` raises and pushes forward the front of the crown (a quiff), and `part` adds a centre
        /// parting dip. Double-sided, so it can be seen from below.
        /// </summary>
        public static Mesh HeadCap(float jaw, float cheek, float chin, float front, float side, float back,
                                   float thick, float lift = 0f, float part = 0f)
        {
            string key = $"C{jaw:F2},{cheek:F2},{chin:F2},{front:F2},{side:F2},{back:F2},{thick:F3},{lift:F2},{part:F2}";
            if (made.TryGetValue(key, out var cached) && cached != null) return cached;
            int lat = 16, lon = 40;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var centre = new Vector3(0, 0.5f, 0);
            for (int i = 0; i <= lat; i++)
            {
                float t = i / (float)lat;
                for (int k = 0; k <= lon; k++)
                {
                    float a = Mathf.PI * 2f * k / lon;
                    float c = Mathf.Cos(a);
                    float start = c >= 0f ? Mathf.Lerp(side, front, c * c) : Mathf.Lerp(side, back, c * c);
                    float v = Mathf.Lerp(Lat(start), 1f, t);
                    var p = HeadPoint(v, a, jaw, cheek, chin);
                    p = centre + (p - centre) * (1f + thick * (0.6f + 0.4f * t));
                    float crownFront = Smooth(0.0f, 0.35f, t) * (1f - Smooth(0.45f, 0.95f, t)) * Mathf.Max(0f, c) * Mathf.Max(0f, c);
                    p.y += lift * crownFront;
                    p.z += lift * 0.45f * crownFront;
                    if (part > 0f) p.y -= part * Mathf.Exp(-Mathf.Pow(Mathf.Sin(a) * 6f, 2f)) * Smooth(0.6f, 1f, t) * Mathf.Max(0f, c);
                    verts.Add(p);
                }
            }
            int cols = lon + 1;
            for (int i = 0; i < lat; i++)
                for (int k = 0; k < lon; k++)
                {
                    int a = i * cols + k, b = a + 1, c = a + cols, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            var mesh = Finish(verts, tris, true, "HairCap");
            made[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// A thin shell over the lower front of Head(jaw, cheek, chin), from the chin up to height `top` at the
        /// front and `sideTop` at the sides: stubble, or a shadow of beard.
        /// </summary>
        public static Mesh FaceShell(float jaw, float cheek, float chin, float top, float sideTop, float thick)
        {
            string key = $"F{jaw:F2},{cheek:F2},{chin:F2},{top:F2},{sideTop:F2},{thick:F3}";
            if (made.TryGetValue(key, out var cached) && cached != null) return cached;
            int lat = 10, lon = 24;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var centre = new Vector3(0, 0.5f, 0);
            for (int i = 0; i <= lat; i++)
            {
                float t = i / (float)lat;
                for (int k = 0; k <= lon; k++)
                {
                    float a = Mathf.Lerp(-1.75f, 1.75f, k / (float)lon);
                    float c = Mathf.Cos(a);
                    float v = Mathf.Lerp(0.02f, Lat(Mathf.Lerp(sideTop, top, c * c)), t);
                    var p = HeadPoint(v, a, jaw, cheek, chin);
                    verts.Add(centre + (p - centre) * (1f + thick));
                }
            }
            int cols = lon + 1;
            for (int i = 0; i < lat; i++)
                for (int k = 0; k < lon; k++)
                {
                    int a = i * cols + k, b = a + 1, c = a + cols, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            var mesh = new Mesh { name = "FaceShell" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            made[key] = mesh;
            return mesh;
        }

        /// <summary>A ring doughnut lying in the XZ plane (radius R, tube radius r).</summary>
        public static Mesh Torus(float R, float r, int seg = 32, int tube = 8)
        {
            string key = $"O{R:F3},{r:F3}";
            if (made.TryGetValue(key, out var cached) && cached != null) return cached;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * 2f * i / seg;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= tube; j++)
                {
                    float b = Mathf.PI * 2f * j / tube;
                    verts.Add(dir * (R + Mathf.Cos(b) * r) + Vector3.up * Mathf.Sin(b) * r);
                }
            }
            int cols = tube + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < tube; j++)
                {
                    int a = i * cols + j, b = a + 1, c = a + cols, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            var mesh = new Mesh { name = "Torus" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            made[key] = mesh;
            return mesh;
        }

        /// <summary>A flat fan (sector) on the XZ plane pointing along +z; the caller rebuilds it each frame.</summary>
        public static void Fan(Mesh mesh, float[] lengths, float halfAngle)
        {
            int n = lengths.Length;
            var verts = new Vector3[n + 1];
            var tris = new int[(n - 1) * 3];
            var cols = new Color[n + 1];
            verts[0] = Vector3.zero;
            cols[0] = new Color(1, 1, 1, 1);
            for (int i = 0; i < n; i++)
            {
                float a = -halfAngle + 2f * halfAngle * i / (n - 1);
                verts[i + 1] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * lengths[i];
                cols[i + 1] = new Color(1, 1, 1, 0.1f);
            }
            for (int i = 0; i < n - 1; i++) { tris[i * 3] = 0; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = i + 2; }
            mesh.Clear();
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        /// <summary>A unit gable roof: ridge along X at y=1, eaves at y=0, z from -0.5 to 0.5.</summary>
        public static Mesh Prism
        {
            get
            {
                if (prism != null) return prism;
                Vector3 A = V(-.5f, 0, -.5f), B = V(.5f, 0, -.5f), C = V(.5f, 1, 0), D = V(-.5f, 1, 0);
                Vector3 E = V(-.5f, 0, .5f), F = V(.5f, 0, .5f);
                var verts = new List<Vector3>();
                var tris = new List<int>();
                void Tri(Vector3 a, Vector3 b, Vector3 c)
                {
                    int i = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c);
                    tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                }
                Tri(D, C, B); Tri(D, B, A);      // front slope
                Tri(C, D, E); Tri(C, E, F);      // back slope
                Tri(D, A, E);                    // left gable
                Tri(C, F, B);                    // right gable
                Tri(A, B, F); Tri(A, F, E);      // underside (seen under the eaves)
                prism = new Mesh { name = "Prism" };
                prism.SetVertices(verts);
                prism.SetTriangles(tris, 0);
                prism.RecalculateNormals();
                prism.RecalculateBounds();
                return prism;
            }
        }
    }
}
