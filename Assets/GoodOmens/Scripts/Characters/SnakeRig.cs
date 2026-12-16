using UnityEngine;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>
    /// Crowley as the Serpent: a long black snake with a red belly, slithering in S-curves that travel down its body,
    /// head raised, tongue flickering. Faces +z.
    /// </summary>
    public class SnakeRig : ProcRig
    {
        const int N = 22;
        const float Seg = 0.13f;
        readonly Transform[] segs = new Transform[N];
        Transform headT, tongue;
        float phase;

        public override float Height => 0.5f;

        public static SnakeRig Build(Transform parent)
        {
            var go = new GameObject("SnakeRig");
            go.transform.SetParent(parent, false);
            go.layer = parent ? parent.gameObject.layer : 0;
            var rig = go.AddComponent<SnakeRig>();
            rig.Construct();
            rig.Animate(0f);
            return rig;
        }

        void Construct()
        {
            var scales = Mats.Tex(Tex.Scales, C(30, 26, 32), 0.75f, new Vector2(1.5f, 1.5f));
            var belly = Mats.Lit(C(170, 40, 34), 0.5f);
            for (int i = 0; i < N; i++)
            {
                float k = i / (float)(N - 1);                       // 0 head .. 1 tail
                float r = Mathf.Lerp(0.15f, 0.03f, k * k) * (i < 2 ? 0.85f : 1f);
                segs[i] = Pivot(transform, Vector3.zero, "Seg");
                Part(segs[i], Sphere, Vector3.zero, V(r * 1.15f, r, Seg * 1.9f), scales, name: "Body");
                Part(segs[i], Sphere, V(0, -r * 0.35f, 0), V(r * 0.95f, r * 0.55f, Seg * 1.7f), belly, name: "Belly");
            }
            headT = Pivot(transform, Vector3.zero, "Head");
            Part(headT, Sphere, V(0, 0, 0.06f), V(0.2f, 0.13f, 0.3f), scales, name: "Skull");
            var eye = Mats.Emissive(C(240, 196, 40), new Color(1.2f, 0.9f, 0.1f), 0.9f);
            var slit = Mats.Lit(C(10, 8, 6), 0.9f);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(headT, Sphere, V(s * 0.075f, 0.04f, 0.13f), V(0.06f, 0.05f, 0.06f), eye, name: "Eye");
                Part(headT, Cube, V(s * 0.1f, 0.04f, 0.14f), V(0.008f, 0.04f, 0.01f), slit, name: "Slit");
            }
            tongue = Pivot(headT, V(0, -0.02f, 0.2f), "Tongue");
            var red = Mats.Lit(C(220, 40, 40), 0.5f);
            Part(tongue, Cube, V(0, 0, 0.06f), V(0.012f, 0.006f, 0.12f), red, name: "Tongue");
            for (int s = -1; s <= 1; s += 2)
                Part(tongue, Cube, V(s * 0.012f, 0, 0.13f), V(0.01f, 0.006f, 0.04f), red, V(0, s * 25f, 0), "Fork");
        }

        public override void Animate(float dt)
        {
            t += dt;
            phase += dt * (1.5f + speed * 1.6f);
            float amp = Mathf.Lerp(0.05f, 0.22f, Mathf.Clamp01(speed / 4f));
            Vector3 prev = Vector3.zero;
            for (int i = 0; i < N; i++)
            {
                float z = 0.15f - i * Seg;
                float x = Mathf.Sin(phase - i * 0.55f) * amp * Mathf.Clamp01(i / 3f);
                var p = new Vector3(x, Mathf.Lerp(0.14f, 0.03f, i / (float)N), z);
                segs[i].localPosition = p;
                if (i > 0) segs[i].localRotation = Quaternion.LookRotation(prev - p);
                prev = p;
            }
            float rise = 0.32f + Mathf.Sin(t * 1.7f) * 0.03f;
            headT.localPosition = new Vector3(Mathf.Sin(phase + 0.6f) * amp * 0.3f, rise, 0.32f);
            headT.localRotation = Quaternion.Euler(-8f + Mathf.Sin(t * 1.3f) * 4f, Mathf.Sin(phase + 0.6f) * 8f, 0);
            segs[0].localRotation = Quaternion.LookRotation(headT.localPosition - segs[0].localPosition);
            bool flick = (t % 1.4f) < 0.35f;
            tongue.localScale = flick ? Vector3.one : new Vector3(1f, 1f, 0.05f);
        }
    }
}
