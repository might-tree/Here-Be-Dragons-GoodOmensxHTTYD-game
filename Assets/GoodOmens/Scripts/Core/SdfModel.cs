using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace GoodOmens
{
    /// <summary>
    /// Sculpts one seamless mesh out of soft shapes (ellipsoids, tapered capsules, rounded boxes) that melt into
    /// each other, like clay. Shapes are placed relative to bones; the result is meshed with surface nets,
    /// smoothed onto the true surface, coloured by region (nearest shape, or "paint" volumes for details such as
    /// lapels, stripes and buttons), and optionally skinned to the bones so it bends smoothly at the joints.
    /// </summary>
    public class SdfModel
    {
        public enum Disp { None, Curls, Strands, Grooves }

        class Prim
        {
            public int shape;          // 0 ellipsoid, 1 round cone, 2 round box
            public bool subtract;
            public Transform bone;
            public Vector3 c, r, a, b; // bone-local
            public Quaternion inv = Quaternion.identity;
            public float r1, r2, round, k, amp, freq, grow;
            public Disp disp;
            public int mat = -1;
            public bool clip, keep, growSet;
            public Vector3 clipN;
            public float clipO;
            // resolved at build time
            public Matrix4x4 toLocal;
            public Vector3 bmin, bmax;
            public int boneIdx;
            public int x0, x1, y0, y1, z0, z1;   // the grid cells its box covers
        }

        class Paint
        {
            public Transform bone;
            public Func<Vector3, bool> inside;
            public int mat;
            public Matrix4x4 toLocal;
        }

        /// <summary>Scales every shape's blend radius: above 1 the shapes melt into each other with wider fillets,
        /// so the result reads as one sculpted form rather than pieces pressed together.</summary>
        public float blend = 1f;
        /// <summary>Scales the surface texture (curls, strands, grooves): below 1 it is softer and broader.</summary>
        public float detail = 1f;
        /// <summary>Passes of (shrink-free) mesh smoothing after meshing, and of normal smoothing; 0 leaves the
        /// surface exactly on the field.</summary>
        public int smoothPasses = 0;
        /// <summary>Grows the whole surface outwards by this much (a shell laid over another mesh, such as hair over
        /// a scalp, so the two never cut through each other).</summary>
        public float inflate = 0f;

        readonly List<Prim> prims = new List<Prim>();
        readonly List<Paint> paints = new List<Paint>();
        readonly List<Material> mats = new List<Material>();
        Prim last;

        int M(Material m)
        {
            if (m == null) return -1;
            int i = mats.IndexOf(m);
            if (i < 0) { mats.Add(m); i = mats.Count - 1; }
            return i;
        }

        // ------------------------------------------------------------------ authoring (all in bone-local space)
        public SdfModel Ellipsoid(Transform bone, Vector3 c, Vector3 radii, Material m, float k, Vector3 euler = default)
            => Add(new Prim { shape = 0, bone = bone, c = c, r = radii, inv = Quaternion.Inverse(Quaternion.Euler(euler)), k = k, mat = M(m) });

        /// <summary>Capsule from a (radius r1) to b (radius r2).</summary>
        public SdfModel Cone(Transform bone, Vector3 a, Vector3 b, float r1, float r2, Material m, float k)
            => Add(new Prim { shape = 1, bone = bone, a = a, b = b, r1 = r1, r2 = r2, k = k, mat = M(m) });

        public SdfModel Box(Transform bone, Vector3 c, Vector3 half, float round, Material m, float k, Vector3 euler = default)
            => Add(new Prim { shape = 2, bone = bone, c = c, r = half, round = round, inv = Quaternion.Inverse(Quaternion.Euler(euler)), k = k, mat = M(m) });

        /// <summary>Carves an ellipsoid out of what has been added so far (eye sockets).</summary>
        public SdfModel Carve(Transform bone, Vector3 c, Vector3 radii, float k)
            => Add(new Prim { shape = 0, subtract = true, bone = bone, c = c, r = radii, k = k });

        /// <summary>Adds surface texture to the last shape: curls, hanging strands, or combed grooves.</summary>
        public SdfModel With(Disp d, float amp, float wavelength)
        {
            last.disp = d; last.amp = amp; last.freq = Mathf.PI * 2f / wavelength;
            return this;
        }

        /// <summary>Cuts the last shape off where dot(n, p) > o (bone-local), e.g. a hairline or a coat hem.</summary>
        public SdfModel Clip(Vector3 n, float o)
        {
            last.clip = true; last.clipN = n.normalized; last.clipO = o;
            return this;
        }

        /// <summary>Cuts the last shape off on the side of the plane through `point` that `n` points to.</summary>
        public SdfModel Clip(Vector3 n, Vector3 point) => Clip(n, Vector3.Dot(n.normalized, point));

        /// <summary>Recolours the surface wherever inside(boneLocalPoint) is true. Later paints win.</summary>
        public SdfModel PaintWhere(Transform bone, Material m, Func<Vector3, bool> inside)
        {
            paints.Add(new Paint { bone = bone, inside = inside, mat = M(m) });
            return this;
        }

        /// <summary>Grows the last shape outwards by g, in place of the model's <see cref="inflate"/>.</summary>
        public SdfModel Grow(float g) { if (last != null) { last.grow = g; last.growSet = true; } return this; }

        /// <summary>Keeps the last shape's own material where it is the nearest surface, whatever is painted there.</summary>
        public SdfModel Keep() { if (last != null) last.keep = true; return this; }

        /// <summary>True when nothing has been added (there is no surface to build).</summary>
        public bool Empty => prims.Count == 0;

        SdfModel Add(Prim p) { prims.Add(p); last = p; return this; }

        // ------------------------------------------------------------------ distance functions
        static float Smin(float a, float b, float k)
        {
            if (k <= 0f) return Mathf.Min(a, b);
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static float D(Prim p, Vector3 x)
        {
            var q = p.toLocal.MultiplyPoint3x4(x);
            float d;
            switch (p.shape)
            {
                case 0:
                {
                    var e = p.inv * (q - p.c);
                    float k0 = new Vector3(e.x / p.r.x, e.y / p.r.y, e.z / p.r.z).magnitude;
                    float k1 = new Vector3(e.x / (p.r.x * p.r.x), e.y / (p.r.y * p.r.y), e.z / (p.r.z * p.r.z)).magnitude;
                    d = k1 > 1e-6f ? k0 * (k0 - 1f) / k1 : -Mathf.Min(p.r.x, Mathf.Min(p.r.y, p.r.z));
                    break;
                }
                case 1: d = RoundCone(q, p.a, p.b, p.r1, p.r2); break;
                default:
                {
                    var e = p.inv * (q - p.c);
                    var w = new Vector3(Mathf.Abs(e.x) - p.r.x + p.round, Mathf.Abs(e.y) - p.r.y + p.round, Mathf.Abs(e.z) - p.r.z + p.round);
                    d = Vector3.Max(w, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(w.x, Mathf.Max(w.y, w.z)), 0f) - p.round;
                    break;
                }
            }
            switch (p.disp)
            {
                case Disp.Curls:
                    d -= p.amp * (Mathf.Sin(q.x * p.freq) * Mathf.Sin(q.y * p.freq * 1.13f + 0.7f) * Mathf.Sin(q.z * p.freq * 0.91f + 1.3f) * 0.7f
                                  + Mathf.Sin((q.x + q.y + q.z) * p.freq * 1.7f) * 0.3f);
                    break;
                case Disp.Strands:
                    d -= p.amp * Mathf.Sin(Mathf.Atan2(q.x - p.c.x, q.z - p.c.z) * p.freq) * Mathf.Clamp01((p.c.y + 0.5f * p.r.y - q.y) / Mathf.Max(p.r.y, 1e-4f) + 0.2f);
                    break;
                case Disp.Grooves:
                    d -= p.amp * Mathf.Sin(q.x * p.freq + Mathf.Sin(q.z * p.freq * 0.3f));
                    break;
            }
            if (p.clip) d = Mathf.Max(d, Vector3.Dot(p.clipN, q) - p.clipO);
            return d - p.grow;
        }

        static float RoundCone(Vector3 p, Vector3 a, Vector3 b, float r1, float r2)
        {
            var ba = b - a;
            float l2 = Vector3.Dot(ba, ba);
            if (l2 < 1e-10f) return (p - a).magnitude - r1;
            float rr = r1 - r2, a2 = l2 - rr * rr, il2 = 1f / l2;
            var pa = p - a;
            float y = Vector3.Dot(pa, ba), z = y - l2;
            var xv = pa * l2 - ba * y;
            float x2 = Vector3.Dot(xv, xv), y2 = y * y * l2, z2 = z * z * l2;
            float k = Mathf.Sign(rr) * rr * rr * x2;
            if (Mathf.Sign(z) * a2 * z2 > k) return Mathf.Sqrt(x2 + z2) * il2 - r2;
            if (Mathf.Sign(y) * a2 * y2 < k) return Mathf.Sqrt(x2 + y2) * il2 - r1;
            return (Mathf.Sqrt(x2 * a2 * il2) + y * rr) * il2 - r1;
        }

        const float Far = 1e3f;

        static bool InBox(Prim p, Vector3 x) =>
            x.x >= p.bmin.x && x.y >= p.bmin.y && x.z >= p.bmin.z && x.x <= p.bmax.x && x.y <= p.bmax.y && x.z <= p.bmax.z;

        // ---- spatial bins: each block of the grid lists the shapes whose boxes reach it (in order), so a lookup only
        // tests the few shapes nearby instead of all of them
        const int BinCells = 6;
        int[][] bins;
        int bnx, bny, bnz;
        Vector3 gridLo;
        float binSize;

        int[] BinAt(Vector3 x)
        {
            int bx = Mathf.Clamp((int)((x.x - gridLo.x) / binSize), 0, bnx - 1);
            int by = Mathf.Clamp((int)((x.y - gridLo.y) / binSize), 0, bny - 1);
            int bz = Mathf.Clamp((int)((x.z - gridLo.z) / binSize), 0, bnz - 1);
            return bins[(bz * bny + by) * bnx + bx];
        }

        void MakeBins(Vector3 lo, float voxel, int nx, int ny, int nz)
        {
            gridLo = lo;
            binSize = voxel * BinCells;
            bnx = (nx + BinCells - 1) / BinCells; bny = (ny + BinCells - 1) / BinCells; bnz = (nz + BinCells - 1) / BinCells;
            var lists = new List<int>[bnx * bny * bnz];
            for (int i = 0; i < prims.Count; i++)
            {
                var p = prims[i];
                int bx0 = Mathf.Clamp(Mathf.FloorToInt((p.bmin.x - lo.x) / binSize), 0, bnx - 1), bx1 = Mathf.Clamp(Mathf.FloorToInt((p.bmax.x - lo.x) / binSize), 0, bnx - 1);
                int by0 = Mathf.Clamp(Mathf.FloorToInt((p.bmin.y - lo.y) / binSize), 0, bny - 1), by1 = Mathf.Clamp(Mathf.FloorToInt((p.bmax.y - lo.y) / binSize), 0, bny - 1);
                int bz0 = Mathf.Clamp(Mathf.FloorToInt((p.bmin.z - lo.z) / binSize), 0, bnz - 1), bz1 = Mathf.Clamp(Mathf.FloorToInt((p.bmax.z - lo.z) / binSize), 0, bnz - 1);
                for (int z = bz0; z <= bz1; z++)
                for (int y = by0; y <= by1; y++)
                for (int x = bx0; x <= bx1; x++)
                {
                    int b = (z * bny + y) * bnx + x;
                    (lists[b] ??= new List<int>()).Add(i);
                }
            }
            bins = new int[lists.Length][];
            for (int b = 0; b < lists.Length; b++) bins[b] = lists[b] != null ? lists[b].ToArray() : Array.Empty<int>();
        }

        float Eval(Vector3 x)
        {
            float acc = Far;
            var near = BinAt(x);
            for (int j = 0; j < near.Length; j++)
            {
                var p = prims[near[j]];
                if (!InBox(p, x)) continue;
                float d = D(p, x);
                acc = p.subtract ? -Smin(-acc, d, p.k) : Smin(acc, d, p.k);
            }
            return acc;
        }

        Vector3 Grad(Vector3 x, float e)
        {
            return new Vector3(Eval(x + new Vector3(e, 0, 0)) - Eval(x - new Vector3(e, 0, 0)),
                               Eval(x + new Vector3(0, e, 0)) - Eval(x - new Vector3(0, e, 0)),
                               Eval(x + new Vector3(0, 0, e)) - Eval(x - new Vector3(0, 0, e)));
        }

        // ------------------------------------------------------------------ meshing
        public struct Result
        {
            public Mesh mesh;
            public Material[] materials;
        }

        /// <summary>
        /// Builds the mesh in `space`'s local coordinates, with the bones in their current (bind) pose.
        /// Pass bones to skin it (SkinnedMeshRenderer), or null for a rigid mesh.
        /// </summary>
        /// <summary>Set to log how long each stage of a build takes.</summary>
        public static bool Profile;

        public Result Build(Transform space, Transform[] bones, float voxel, string name)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var log = Profile ? new System.Text.StringBuilder(name + ":") : null;
            void Lap(string what) { if (log != null) { log.Append($" {what} {clock.ElapsedMilliseconds}ms"); clock.Restart(); } }
            var w2s = space.worldToLocalMatrix;
            var s2w = space.localToWorldMatrix;
            var lo = Vector3.one * float.MaxValue;
            var hi = Vector3.one * float.MinValue;
            foreach (var p in prims)
            {
                if (!p.subtract) { p.k *= blend; if (!p.growSet) p.grow = inflate; }
                p.amp *= detail;
            }
            blend = 1f; detail = 1f; inflate = 0f;   // applied once, even if the model is built again
            foreach (var p in prims)
            {
                p.toLocal = p.bone.worldToLocalMatrix * s2w;
                var toSpace = w2s * p.bone.localToWorldMatrix;
                Vector3 lmin, lmax;
                if (p.shape == 1)
                {
                    float r = Mathf.Max(p.r1, p.r2);
                    lmin = Vector3.Min(p.a, p.b) - Vector3.one * r;
                    lmax = Vector3.Max(p.a, p.b) + Vector3.one * r;
                }
                else
                {
                    float r = p.shape == 0 ? Mathf.Max(p.r.x, Mathf.Max(p.r.y, p.r.z)) : p.r.magnitude;
                    lmin = p.c - Vector3.one * r;
                    lmax = p.c + Vector3.one * r;
                }
                float pad = p.k + p.amp + voxel * 3f;
                lmin -= Vector3.one * pad;
                lmax += Vector3.one * pad;
                p.bmin = Vector3.one * float.MaxValue;
                p.bmax = Vector3.one * float.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? lmin.x : lmax.x, (c & 2) == 0 ? lmin.y : lmax.y, (c & 4) == 0 ? lmin.z : lmax.z);
                    var sp = toSpace.MultiplyPoint3x4(corner);
                    p.bmin = Vector3.Min(p.bmin, sp);
                    p.bmax = Vector3.Max(p.bmax, sp);
                }
                if (!p.subtract) { lo = Vector3.Min(lo, p.bmin); hi = Vector3.Max(hi, p.bmax); }
                p.boneIdx = bones == null ? -1 : Array.IndexOf(bones, p.bone);
            }
            foreach (var pt in paints) pt.toLocal = pt.bone.worldToLocalMatrix * s2w;

            // ---- sample the field on a grid, shape by shape (each only touches its own box)
            int nx = Mathf.CeilToInt((hi.x - lo.x) / voxel) + 1;
            int ny = Mathf.CeilToInt((hi.y - lo.y) / voxel) + 1;
            int nz = Mathf.CeilToInt((hi.z - lo.z) / voxel) + 1;
            var g = new float[nx * ny * nz];
            for (int i = 0; i < g.Length; i++) g[i] = Far;
            int Idx(int x, int y, int z) => (z * ny + y) * nx + x;
            Vector3 Pos(int x, int y, int z) => new Vector3(lo.x + x * voxel, lo.y + y * voxel, lo.z + z * voxel);

            foreach (var p in prims)
            {
                p.x0 = Mathf.Max(0, Mathf.FloorToInt((p.bmin.x - lo.x) / voxel)); p.x1 = Mathf.Min(nx - 1, Mathf.CeilToInt((p.bmax.x - lo.x) / voxel));
                p.y0 = Mathf.Max(0, Mathf.FloorToInt((p.bmin.y - lo.y) / voxel)); p.y1 = Mathf.Min(ny - 1, Mathf.CeilToInt((p.bmax.y - lo.y) / voxel));
                p.z0 = Mathf.Max(0, Mathf.FloorToInt((p.bmin.z - lo.z) / voxel)); p.z1 = Mathf.Min(nz - 1, Mathf.CeilToInt((p.bmax.z - lo.z) / voxel));
            }
            Lap($"setup({nx}x{ny}x{nz}, {prims.Count} shapes)");
            MakeBins(lo, voxel, nx, ny, nz);
            // each slice of the grid on its own thread; within a slice the shapes are applied in order
            Parallel.For(0, nz, z =>
            {
                foreach (var p in prims)
                {
                    if (z < p.z0 || z > p.z1) continue;
                    for (int y = p.y0; y <= p.y1; y++)
                    for (int x = p.x0; x <= p.x1; x++)
                    {
                        var pos = Pos(x, y, z);
                        if (!InBox(p, pos)) continue;
                        int i = Idx(x, y, z);
                        float d = D(p, pos);
                        g[i] = p.subtract ? -Smin(-g[i], d, p.k) : Smin(g[i], d, p.k);
                    }
                }
            });

            Lap("field");
            // ---- surface nets: one vertex per cell the surface passes through (z slices in parallel, joined in order)
            var cell = new int[nx * ny * nz];
            var sliceVerts = new List<Vector3>[Math.Max(0, nz - 1)];
            var sliceCells = new List<int>[sliceVerts.Length];
            Parallel.For(0, sliceVerts.Length, z =>
            {
                var vl = new List<Vector3>();
                var cl = new List<int>();
                for (int y = 0; y < ny - 1; y++)
                for (int x = 0; x < nx - 1; x++)
                {
                    int ci = Idx(x, y, z);
                    cell[ci] = -1;
                    int inside = 0;
                    for (int c = 0; c < 8; c++)
                        if (g[Idx(x + (c & 1), y + ((c >> 1) & 1), z + ((c >> 2) & 1))] < 0f) inside++;
                    if (inside == 0 || inside == 8) continue;
                    var sum = Vector3.zero;
                    int n = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        int axis = e >> 2, u = e & 1, v = (e >> 1) & 1;
                        int ax = 0, ay = 0, az = 0;
                        if (axis == 0) { ay = u; az = v; } else if (axis == 1) { ax = u; az = v; } else { ax = u; ay = v; }
                        int bx = ax + (axis == 0 ? 1 : 0), by = ay + (axis == 1 ? 1 : 0), bz = az + (axis == 2 ? 1 : 0);
                        float da = g[Idx(x + ax, y + ay, z + az)], db = g[Idx(x + bx, y + by, z + bz)];
                        if ((da < 0f) == (db < 0f)) continue;
                        float t = da / (da - db);
                        sum += Vector3.Lerp(new Vector3(ax, ay, az), new Vector3(bx, by, bz), t);
                        n++;
                    }
                    cl.Add(ci);
                    vl.Add(Pos(x, y, z) + sum / n * voxel);
                }
                sliceVerts[z] = vl;
                sliceCells[z] = cl;
            });
            int nv = 0;
            foreach (var vl in sliceVerts) nv += vl.Count;
            var verts = new List<Vector3>(nv);
            for (int z = 0; z < sliceVerts.Length; z++)
            {
                var cl = sliceCells[z];
                for (int k = 0; k < cl.Count; k++) cell[cl[k]] = verts.Count + k;
                verts.AddRange(sliceVerts[z]);
            }

            var sliceQuads = new List<int>[Math.Max(0, nz - 1)];
            Parallel.For(1, sliceQuads.Length, z =>
            {
                var ql = new List<int>();
                for (int y = 1; y < ny - 1; y++)
                for (int x = 1; x < nx - 1; x++)
                {
                    bool inA = g[Idx(x, y, z)] < 0f;
                    for (int axis = 0; axis < 3; axis++)
                    {
                        int bx = x + (axis == 0 ? 1 : 0), by = y + (axis == 1 ? 1 : 0), bz = z + (axis == 2 ? 1 : 0);
                        if (bx >= nx || by >= ny || bz >= nz) continue;
                        if (inA == (g[Idx(bx, by, bz)] < 0f)) continue;
                        int c0, c1, c2, c3;
                        if (axis == 0) { c0 = cell[Idx(x, y - 1, z - 1)]; c1 = cell[Idx(x, y, z - 1)]; c2 = cell[Idx(x, y, z)]; c3 = cell[Idx(x, y - 1, z)]; }
                        else if (axis == 1) { c0 = cell[Idx(x - 1, y, z - 1)]; c1 = cell[Idx(x - 1, y, z)]; c2 = cell[Idx(x, y, z)]; c3 = cell[Idx(x, y, z - 1)]; }
                        else { c0 = cell[Idx(x - 1, y - 1, z)]; c1 = cell[Idx(x, y - 1, z)]; c2 = cell[Idx(x, y, z)]; c3 = cell[Idx(x - 1, y, z)]; }
                        if (c0 < 0 || c1 < 0 || c2 < 0 || c3 < 0) continue;
                        // face the quad outwards: from inside to outside along this axis
                        var nrm = Vector3.Cross(verts[c2] - verts[c0], verts[c3] - verts[c1]);
                        float want = inA ? 1f : -1f;
                        if (nrm[axis] * want < 0f) { int tmp = c1; c1 = c3; c3 = tmp; }
                        ql.Add(c0); ql.Add(c1); ql.Add(c2); ql.Add(c3);
                    }
                }
                sliceQuads[z] = ql;
            });
            var quads = new List<int>();
            for (int z = 1; z < sliceQuads.Length; z++) quads.AddRange(sliceQuads[z]);

            Lap($"nets({verts.Count} verts)");
            // ---- relax vertices onto the true surface, take normals from the field
            float eps = voxel * 0.5f;
            var normals = new Vector3[verts.Count];
            var va = verts.ToArray();
            Parallel.For(0, va.Length, i =>
            {
                var v = va[i];
                for (int it = 0; it < 2; it++)
                {
                    var gr = Grad(v, eps);
                    float len = gr.magnitude;
                    if (len < 1e-8f) break;
                    var step = gr / len * Eval(v);
                    if (step.sqrMagnitude > voxel * voxel) step = step.normalized * voxel;
                    v -= step;
                }
                va[i] = v;
                var n = Grad(v, eps);
                normals[i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
            });
            verts = new List<Vector3>(va);

            Lap("relax");
            if (smoothPasses > 0) Smooth(verts, normals, quads, smoothPasses);
            Lap("smooth");

            // ---- triangles, sorted into materials by region
            var subs = new List<int>[mats.Count];
            for (int m = 0; m < subs.Length; m++) subs[m] = new List<int>();
            var tris = new int[quads.Count / 4 * 6];
            for (int q = 0, t = 0; q < quads.Count; q += 4, t += 6)
            {
                int a = quads[q], b = quads[q + 1], c = quads[q + 2], d = quads[q + 3];
                // split along the shorter diagonal
                bool ac = (verts[a] - verts[c]).sqrMagnitude <= (verts[b] - verts[d]).sqrMagnitude;
                if (ac) { tris[t] = a; tris[t + 1] = b; tris[t + 2] = c; tris[t + 3] = a; tris[t + 4] = c; tris[t + 5] = d; }
                else { tris[t] = a; tris[t + 1] = b; tris[t + 2] = d; tris[t + 3] = b; tris[t + 4] = c; tris[t + 5] = d; }
            }
            var triMat = new int[tris.Length / 3];
            Parallel.For(0, triMat.Length, k =>
                triMat[k] = MatFor((verts[tris[k * 3]] + verts[tris[k * 3 + 1]] + verts[tris[k * 3 + 2]]) / 3f));
            for (int k = 0; k < triMat.Length; k++)
            {
                var sub = subs[triMat[k]];
                sub.Add(tris[k * 3]); sub.Add(tris[k * 3 + 1]); sub.Add(tris[k * 3 + 2]);
            }

            Lap("materials");
            // ---- make sure faces point outwards (Unity: front face normal = cross(b-a, c-a))
            double facing = 0;
            foreach (var s in subs)
                for (int i = 0; i < s.Count; i += 3)
                {
                    var n = Vector3.Cross(verts[s[i + 1]] - verts[s[i]], verts[s[i + 2]] - verts[s[i]]);
                    facing += Vector3.Dot(n, normals[s[i]] + normals[s[i + 1]] + normals[s[i + 2]]);
                }
            if (facing < 0)
                foreach (var s in subs)
                    for (int i = 0; i < s.Count; i += 3) { int tmp = s[i + 1]; s[i + 1] = s[i + 2]; s[i + 2] = tmp; }

            // ---- UVs (box projection, metres x3) and skin weights
            var uvs = new Vector2[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i] * 3f;
                var an = new Vector3(Mathf.Abs(normals[i].x), Mathf.Abs(normals[i].y), Mathf.Abs(normals[i].z));
                uvs[i] = an.y >= an.x && an.y >= an.z ? new Vector2(v.x, v.z) : an.x >= an.z ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y);
            }

            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            var used = new List<Material>();
            int sm = 0;
            for (int m = 0; m < subs.Length; m++) if (subs[m].Count > 0) sm++;
            mesh.subMeshCount = Mathf.Max(1, sm);
            sm = 0;
            for (int m = 0; m < subs.Length; m++)
            {
                if (subs[m].Count == 0) continue;
                mesh.SetTriangles(subs[m], sm++, false);
                used.Add(mats[m]);
            }

            if (bones != null)
            {
                float sigma = voxel * 2.2f;
                var weights = new BoneWeight[verts.Count];
                int nBones = bones.Length;
                Parallel.For(0, verts.Count, () => (new float[nBones], new List<(int bone, float d)>()), (i, state, buf) =>
                {
                    var (score, dist) = buf;
                    Array.Clear(score, 0, score.Length);
                    dist.Clear();
                    float dmin = float.MaxValue;
                    var v = verts[i];
                    var near = BinAt(v);
                    for (int j = 0; j < near.Length; j++)
                    {
                        var p = prims[near[j]];
                        if (p.subtract || p.boneIdx < 0 || !InBox(p, v)) continue;
                        float d = Mathf.Max(0f, D(p, v));
                        dist.Add((p.boneIdx, d));
                        dmin = Mathf.Min(dmin, d);
                    }
                    foreach (var (bone, d) in dist)
                        score[bone] = Mathf.Max(score[bone], Mathf.Exp(-(d - dmin) / sigma));
                    weights[i] = Top4(score);
                    return buf;
                }, _ => { });
                Lap("weights");
                mesh.boneWeights = weights;
                var bind = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * s2w;
                mesh.bindposes = bind;
            }

            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(false);
            Lap("upload");
            if (log != null) Debug.Log(log.ToString());
            return new Result { mesh = mesh, materials = used.ToArray() };
        }

        /// <summary>
        /// Taubin smoothing (alternating shrink and inflate steps, so the form keeps its volume) to iron out the
        /// voxel ripple and soften creases where shapes meet, then a few passes of normal averaging so the
        /// shading flows across the joins the way a sculpted, animated character's does.
        /// </summary>
        static void Smooth(List<Vector3> verts, Vector3[] normals, List<int> quads, int passes)
        {
            int n = verts.Count;
            var nb = new List<int>[n];
            for (int i = 0; i < n; i++) nb[i] = new List<int>(6);
            void Link(int a, int b) { if (!nb[a].Contains(b)) { nb[a].Add(b); nb[b].Add(a); } }
            for (int q = 0; q < quads.Count; q += 4)
                for (int e = 0; e < 4; e++) Link(quads[q + e], quads[q + (e + 1) % 4]);

            var tmp = new Vector3[n];
            for (int it = 0; it < passes * 2; it++)
            {
                float f = it % 2 == 0 ? 0.5f : -0.53f;
                Parallel.For(0, n, i =>
                {
                    var l = nb[i];
                    if (l.Count == 0) { tmp[i] = verts[i]; return; }
                    var avg = Vector3.zero;
                    foreach (int j in l) avg += verts[j];
                    avg /= l.Count;
                    tmp[i] = verts[i] + (avg - verts[i]) * f;
                });
                for (int i = 0; i < n; i++) verts[i] = tmp[i];
            }

            var nt = new Vector3[n];
            for (int it = 0; it < passes; it++)
            {
                Parallel.For(0, n, i =>
                {
                    var sum = normals[i] * 2f;
                    foreach (int j in nb[i]) sum += normals[j];
                    nt[i] = sum.sqrMagnitude > 1e-12f ? sum.normalized : normals[i];
                });
                Array.Copy(nt, normals, n);
            }
        }

        /// <summary>The material for a triangle centred here: a kept shape's own, else the topmost paint, else the nearest shape's.</summary>
        int MatFor(Vector3 centre)
        {
            int mat = -1, own = -1;
            bool kept = false;
            float best = float.MaxValue;
            var near = BinAt(centre);
            for (int j = 0; j < near.Length; j++)
            {
                var p = prims[near[j]];
                if (p.subtract || p.mat < 0 || !InBox(p, centre)) continue;
                float d = D(p, centre);
                if (d < best) { best = d; own = p.mat; kept = p.keep; }
            }
            if (kept) mat = own;
            for (int i = paints.Count - 1; i >= 0 && mat < 0; i--)
                if (paints[i].mat >= 0 && paints[i].inside(paints[i].toLocal.MultiplyPoint3x4(centre))) mat = paints[i].mat;
            if (mat < 0) mat = own;
            if (mat < 0) mat = 0;
            return mat;
        }

        static BoneWeight Top4(float[] s)
        {
            int i0 = -1, i1 = -1, i2 = -1, i3 = -1;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] <= 0f) continue;
                if (i0 < 0 || s[i] > s[i0]) { i3 = i2; i2 = i1; i1 = i0; i0 = i; }
                else if (i1 < 0 || s[i] > s[i1]) { i3 = i2; i2 = i1; i1 = i; }
                else if (i2 < 0 || s[i] > s[i2]) { i3 = i2; i2 = i; }
                else if (i3 < 0 || s[i] > s[i3]) i3 = i;
            }
            float w0 = i0 >= 0 ? s[i0] : 0f, w1 = i1 >= 0 ? s[i1] : 0f, w2 = i2 >= 0 ? s[i2] : 0f, w3 = i3 >= 0 ? s[i3] : 0f;
            // drop negligible influences so joints stay crisp
            if (w1 < 0.05f * w0) w1 = 0f;
            if (w2 < 0.05f * w0) w2 = 0f;
            if (w3 < 0.05f * w0) w3 = 0f;
            float sum = w0 + w1 + w2 + w3;
            if (sum <= 0f) return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            return new BoneWeight
            {
                boneIndex0 = Mathf.Max(i0, 0), weight0 = w0 / sum,
                boneIndex1 = Mathf.Max(i1, 0), weight1 = w1 / sum,
                boneIndex2 = Mathf.Max(i2, 0), weight2 = w2 / sum,
                boneIndex3 = Mathf.Max(i3, 0), weight3 = w3 / sum,
            };
        }
    }
}
