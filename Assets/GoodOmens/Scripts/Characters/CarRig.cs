using UnityEngine;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>Crowley's vintage black Bentley: long bonnet, separate wings, running boards, spinning wheels.</summary>
    public class CarRig : ProcRig
    {
        readonly Transform[] wheels = new Transform[4];
        ParticleSystem exhaust;
        Transform bodyT;
        float spin;

        public override float Height => 1.85f;

        public static CarRig Build(Transform parent)
        {
            var go = new GameObject("BentleyRig");
            go.transform.SetParent(parent, false);
            go.layer = parent ? parent.gameObject.layer : 0;
            var rig = go.AddComponent<CarRig>();
            rig.Construct();
            return rig;
        }

        void Construct()
        {
            var paint = Mats.Lit(C(14, 14, 16), 0.9f, 0.4f);
            var chrome = Mats.Lit(C(210, 210, 215), 0.95f, 1f);
            var tyre = Mats.Lit(C(20, 20, 20), 0.15f);
            var glass = Mats.Lit(C(30, 36, 44), 0.97f);
            var lamp = Mats.Emissive(C(255, 240, 200), new Color(3f, 2.7f, 2f));
            var tail = Mats.Emissive(C(200, 20, 20), new Color(2.5f, 0.1f, 0.1f));
            bodyT = Pivot(transform, Vector3.zero, "Body");
            var b = bodyT;

            MeshPart(b, Loft(new[] { new Ring(0.47f, 0.76f, 1.25f), new Ring(0.8f, 0.78f, 1.27f), new Ring(1.08f, 0.74f, 1.22f) }, 24, 0f, 0.8f),
                     V(0, 0, -0.55f), Vector3.one, paint, name: "Tub");
            Part(b, Cube, V(0, 0.92f, 1.25f), V(1.05f, 0.5f, 1.9f), paint, name: "Bonnet");
            Part(b, Cylinder, V(0, 1.17f, 1.25f), V(1.05f, 0.95f, 0.25f), paint, V(90, 0, 0), "BonnetTop");
            Part(b, Cube, V(0, 0.95f, 2.22f), V(0.8f, 0.62f, 0.08f), chrome, name: "Grille");
            Part(b, Cube, V(0, 0.95f, 2.27f), V(0.68f, 0.5f, 0.02f), Mats.Lit(C(40, 40, 44), 0.5f), name: "GrilleMesh");
            MeshPart(b, Loft(new[] { new Ring(1.07f, 0.71f, 0.88f), new Ring(1.5f, 0.7f, 0.86f), new Ring(1.78f, 0.66f, 0.8f), new Ring(1.82f, 0.62f, 0.76f) }, 24, 0f, 0.85f),
                     V(0, 0, -0.75f), Vector3.one, paint, name: "Cabin");
            for (int s = -1; s <= 1; s += 2)
            {
                Part(b, Cube, V(s * 0.71f, 1.47f, -0.72f), V(0.02f, 0.38f, 1.4f), glass, name: "SideWindow");
                Part(b, Sphere, V(s * 0.78f, 0.72f, 1.35f), V(0.42f, 0.55f, 1.25f), paint, name: "FrontWing");
                Part(b, Sphere, V(s * 0.8f, 0.74f, -1.4f), V(0.45f, 0.6f, 1.2f), paint, name: "RearWing");
                Part(b, Cube, V(s * 0.83f, 0.42f, 0f), V(0.32f, 0.05f, 1.6f), paint, name: "RunningBoard");
                Part(b, Cylinder, V(s * 0.62f, 1.18f, 2.05f), V(0.3f, 0.08f, 0.3f), chrome, V(90, 0, 0), "HeadlampRim");
                Part(b, Sphere, V(s * 0.62f, 1.18f, 2.1f), V(0.25f, 0.25f, 0.06f), lamp, name: "Headlamp");
                Part(b, Sphere, V(s * 0.6f, 0.95f, -1.82f), V(0.12f, 0.12f, 0.06f), tail, name: "TailLight");
            }
            Part(b, Cube, V(0, 1.47f, 0.13f), V(1.3f, 0.45f, 0.03f), glass, V(-8, 0, 0), "Windscreen");
            Part(b, Cube, V(0, 1.47f, -1.6f), V(1.15f, 0.36f, 0.03f), glass, name: "RearWindow");
            Part(b, Cube, V(0, 0.55f, 2.38f), V(1.6f, 0.08f, 0.08f), chrome, name: "FrontBumper");
            Part(b, Cube, V(0, 0.55f, -2.02f), V(1.6f, 0.08f, 0.08f), chrome, name: "RearBumper");
            Part(b, Cylinder, V(0, 0.95f, -1.95f), V(0.62f, 0.08f, 0.62f), tyre, V(90, 0, 0), "SpareWheel");
            Part(b, Sphere, V(0, 1.3f, 2.2f), V(0.08f, 0.12f, 0.08f), chrome, name: "Mascot");

            Vector2[] at = { new Vector2(-0.8f, 1.35f), new Vector2(0.8f, 1.35f), new Vector2(-0.8f, -1.4f), new Vector2(0.8f, -1.4f) };
            for (int i = 0; i < 4; i++)
            {
                float side = at[i].x < 0 ? -1f : 1f;
                var p = Pivot(transform, V(at[i].x, 0.37f, at[i].y), "Wheel");
                wheels[i] = Pivot(p, Vector3.zero, "Spin");
                Part(wheels[i], Cylinder, Vector3.zero, V(0.74f, 0.11f, 0.74f), tyre, V(0, 0, 90), "Tyre");
                Part(wheels[i], Cylinder, V(side * 0.1f, 0, 0), V(0.36f, 0.02f, 0.36f), chrome, V(0, 0, 90), "Hub");
                Part(wheels[i], Cube, V(side * 0.09f, 0, 0), V(0.02f, 0.6f, 0.05f), chrome, name: "Spoke");
                Part(wheels[i], Cube, V(side * 0.09f, 0, 0), V(0.02f, 0.05f, 0.6f), chrome, name: "Spoke");
            }
            exhaust = Fx.Exhaust(transform, V(0.5f, 0.4f, -2.1f));
        }

        public override void Animate(float dt)
        {
            t += dt;
            spin += speed * dt / 0.37f * Mathf.Rad2Deg;
            foreach (var wl in wheels) wl.localRotation = Quaternion.Euler(spin, 0, 0);
            bodyT.localPosition = V(0, Mathf.Sin(t * 31f) * 0.006f * Mathf.Clamp01(speed / 4f), 0);
            bodyT.localRotation = Quaternion.Euler(-Mathf.Clamp(speed, 0f, 12f) * 0.15f, 0, 0);
            if (Application.isPlaying) Fx.SetRate(exhaust, speed > 1f ? 45f : 0f);
        }
    }
}
