using UnityEngine;
using UnityEngine.Rendering;
using MinMax = UnityEngine.ParticleSystem.MinMaxCurve;

namespace GoodOmens
{
    /// <summary>Particle effects, rings and light flashes, all built in code.</summary>
    public static class Fx
    {
        static ParticleSystem New(string name, Vector3 worldPos, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var m = ps.main;
            m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return ps;
        }

        static void ColourOverLife(ParticleSystem ps, Gradient g)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = g;
        }

        static Gradient Fade(Color a, Color b, float fadeStart = 0.6f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, fadeStart), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static void Shrink(ParticleSystem ps, float end = 0.2f)
        {
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new MinMax(1f, AnimationCurve.Linear(0f, 1f, 1f, end));
        }

        static void Drag(ParticleSystem ps, float drag)
        {
            var lv = ps.limitVelocityOverLifetime;
            lv.enabled = true;
            lv.limit = new MinMax(1000f);
            lv.drag = new MinMax(drag);
        }

        /// <summary>A one-off burst of glowing sparks.</summary>
        public static void Sparkles(Vector3 pos, Color a, Color b, int count = 24, float speed = 5f, float size = 0.25f, float life = 0.9f, float gravity = 0f)
        {
            var ps = New("Sparkles", pos, null, Mats.ParticleAdd);
            var m = ps.main;
            m.loop = false;
            m.duration = 0.2f;
            m.startLifetime = new MinMax(life * 0.6f, life);
            m.startSpeed = new MinMax(speed * 0.3f, speed);
            m.startSize = new MinMax(size * 0.5f, size);
            m.startColor = new ParticleSystem.MinMaxGradient(a, b);
            m.gravityModifier = gravity;
            m.maxParticles = count + 8;
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f;
            ColourOverLife(ps, Fade(Color.white, Color.white));
            Shrink(ps);
            Drag(ps, 2.5f);
            ps.Play();
            Object.Destroy(ps.gameObject, life + 0.6f);
        }

        /// <summary>A one-off puff of grey smoke.</summary>
        public static void Puff(Vector3 pos, int count = 12, float size = 1.2f)
        {
            var ps = New("Puff", pos, null, Mats.ParticleAlpha);
            var m = ps.main;
            m.loop = false;
            m.duration = 0.2f;
            m.startLifetime = new MinMax(0.8f, 1.4f);
            m.startSpeed = new MinMax(0.5f, 2.5f);
            m.startSize = new MinMax(size * 0.6f, size);
            m.startColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.5f;
            ColourOverLife(ps, Fade(Color.white, Color.white, 0.3f));
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new MinMax(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            Drag(ps, 1.5f);
            ps.Play();
            Object.Destroy(ps.gameObject, 2f);
        }

        static void UpwardBox(ParticleSystem ps, Vector3 size)
        {
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.rotation = new Vector3(-90f, 0f, 0f);             // emit along +Y
            sh.scale = new Vector3(size.x, size.z, size.y);
        }

        /// <summary>Continuous flames over a box (e.g. a burning roof).</summary>
        public static ParticleSystem Fire(Transform parent, Vector3 worldCenter, Vector3 size, float rate)
        {
            var ps = New("Fire", worldCenter, parent, Mats.ParticleAdd);
            var m = ps.main;
            m.loop = true;
            m.duration = 5f;
            m.startLifetime = new MinMax(0.6f, 1.3f);
            m.startSpeed = new MinMax(1.5f, 3.5f);
            m.startSize = new MinMax(0.9f, 2.0f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.5f, 0.15f));
            m.maxParticles = 600;
            m.gravityModifier = -0.15f;
            var e = ps.emission;
            e.rateOverTime = rate;
            UpwardBox(ps, size);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.4f),
                              new GradientColorKey(new Color(0.6f, 0.1f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            ColourOverLife(ps, g);
            Shrink(ps, 0.3f);
            var n = ps.noise;
            n.enabled = true;
            n.strength = 0.8f;
            n.frequency = 0.6f;
            ps.Play();
            return ps;
        }

        /// <summary>Continuous dark smoke rising from a box.</summary>
        public static ParticleSystem Smoke(Transform parent, Vector3 worldCenter, Vector3 size, float rate)
        {
            var ps = New("Smoke", worldCenter, parent, Mats.ParticleAlpha);
            var m = ps.main;
            m.loop = true;
            m.duration = 5f;
            m.startLifetime = new MinMax(4f, 6.5f);
            m.startSpeed = new MinMax(1.5f, 3f);
            m.startSize = new MinMax(2f, 3.5f);
            m.startColor = new Color(0.14f, 0.12f, 0.12f, 0.55f);
            m.maxParticles = 300;
            var e = ps.emission;
            e.rateOverTime = rate;
            UpwardBox(ps, size);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            ColourOverLife(ps, g);
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new MinMax(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new MinMax(0.6f, 1.4f);
            vel.y = new MinMax(0f, 0f);
            vel.z = new MinMax(0.2f, 0.6f);
            ps.Play();
            return ps;
        }

        /// <summary>Exhaust smoke attached to a car. Drive it with SetRate.</summary>
        public static ParticleSystem Exhaust(Transform parent, Vector3 localPos)
        {
            var ps = New("Exhaust", Vector3.zero, parent, Mats.ParticleAlpha);
            ps.transform.localPosition = localPos;
            var m = ps.main;
            m.loop = true;
            m.duration = 5f;
            m.startLifetime = new MinMax(0.6f, 1.1f);
            m.startSpeed = new MinMax(0.3f, 1f);
            m.startSize = new MinMax(0.4f, 0.8f);
            m.startColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            m.maxParticles = 200;
            var e = ps.emission;
            e.rateOverTime = 0f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.1f;
            ColourOverLife(ps, Fade(Color.white, Color.white, 0.2f));
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new MinMax(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.5f));
            ps.Play();
            return ps;
        }

        public static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var e = ps.emission;
            e.rateOverTime = rate;
        }

        /// <summary>A glowing ring on the ground that expands to `radius` and fades.</summary>
        public static void Ring(Vector3 pos, Color c, float radius, float time)
        {
            var go = new GameObject("Ring");
            go.transform.position = pos;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 72;
            lr.sharedMaterial = Mats.LineAdd;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 0;
            var fx = go.AddComponent<TimedFx>();
            fx.InitRing(lr, c, radius, time);
        }

        /// <summary>A point light that flashes and fades out.</summary>
        public static void Flash(Vector3 pos, Color c, float intensity, float range, float time)
        {
            var go = new GameObject("Flash");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            go.AddComponent<TimedFx>().InitLight(l, time);
        }
    }
}
