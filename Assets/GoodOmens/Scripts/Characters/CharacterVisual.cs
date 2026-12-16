using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>
    /// The visible body of a character. Uses the model from CastConfig if one is assigned (animated with an
    /// Idle/Walk/Run blend driven by speed), otherwise the built-in procedural figure.
    /// </summary>
    public class CharacterVisual : MonoBehaviour
    {
        public string id;
        [HideInInspector] public float speed;
        [HideInInspector] public bool stunned;

        ProcRig rig;
        Animator animator;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[3];
        readonly bool[] hasClip = new bool[3];
        float walkRef = 1.6f, runRef = 5.5f, height;
        bool driveController;
        Renderer[] renderers;
        Light[] lights;
        bool visible = true;
        Transform stars;

        public float Height => height;
        public bool UsesModel => rig == null;

        /// <summary>The head bone, for framing close-ups in the story scenes.</summary>
        public Transform Head => rig != null ? rig.HeadBone : transform;
        public bool IsDragon => Allies.IsDragon(id);

        /// <summary>Acting for the story scenes: an expression, a mouth that moves while talking, a gesture, and where to look.</summary>
        public void Express(Mood m, bool talk, Gesture g, Vector3? look)
        {
            if (rig == null) return;
            rig.mood = m;
            rig.talking = talk;
            rig.gesture = g;
            rig.hasLook = look.HasValue;
            if (look.HasValue) rig.lookAt = look.Value;
        }

        public static float DefaultHeight(string id)
        {
            switch (id)
            {
                case "bentley": return 1.85f;
                case "snake": return 0.5f;
                default: return Allies.IsDragon(id) ? DragonLook.For(id).height : HumanRig.LookFor(id).height;
            }
        }

        public static CharacterVisual Create(Transform parent, string id)
        {
            var go = new GameObject("Visual " + id);
            go.transform.SetParent(parent, false);
            go.layer = parent ? parent.gameObject.layer : 0;
            var v = go.AddComponent<CharacterVisual>();
            v.id = id;
            v.Init();
            return v;
        }

        void Init()
        {
            height = DefaultHeight(id);
            var cfg = CastConfig.Load();
            var entry = cfg != null ? cfg.Get(id) : null;
            if (entry != null && entry.model != null) UseModel(entry, cfg);
            else
            {
                switch (id)
                {
                    case "bentley": rig = CarRig.Build(transform); break;
                    case "snake": rig = SnakeRig.Build(transform); break;
                    default:
                        rig = Allies.IsDragon(id) ? (ProcRig)DragonRig.Build(transform, id) : HumanRig.Build(transform, HumanRig.LookFor(id));
                        break;
                }
                height = rig.Height;
            }
            renderers = GetComponentsInChildren<Renderer>(true);
            lights = GetComponentsInChildren<Light>(true);
        }

        void UseModel(CastConfig.Entry e, CastConfig cfg)
        {
            var holder = Pivot(transform, Vector3.zero, "Model");
            holder.localRotation = Quaternion.Euler(e.rotationOffset);
            var m = Instantiate(e.model, holder);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            foreach (var col in m.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            SetLayer(m, gameObject.layer);
            if (e.height > 0f) height = e.height;
            FitHeight(m.transform, height);

            animator = m.GetComponentInChildren<Animator>();
            if (animator == null) return;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            walkRef = Mathf.Max(0.2f, cfg.walkClipSpeed);
            runRef = Mathf.Max(walkRef + 0.5f, cfg.runClipSpeed);

            var set = new[] { e.idle ? e.idle : cfg.defaultIdle, e.walk ? e.walk : cfg.defaultWalk, e.run ? e.run : cfg.defaultRun };
            if (set[0] == null && set[1] == null && set[2] == null)
            {
                driveController = animator.runtimeAnimatorController != null;   // use the model's own controller and its "Speed" float
                return;
            }
            animator.runtimeAnimatorController = null;
            graph = PlayableGraph.Create("GoodOmens " + id);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Animation", animator);
            mixer = AnimationMixerPlayable.Create(graph, 3);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < 3; i++)
            {
                if (set[i] == null) continue;
                clips[i] = AnimationClipPlayable.Create(graph, set[i]);
                clips[i].SetApplyFootIK(true);
                graph.Connect(clips[i], 0, mixer, i);
                hasClip[i] = true;
            }
            UpdateWeights();
            graph.Play();
        }

        static void FitHeight(Transform model, float h)
        {
            var rs = model.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.y < 0.01f) return;
            model.localScale *= h / b.size.y;
            b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            model.position += Vector3.up * (model.parent.position.y - b.min.y);
        }

        void UpdateWeights()
        {
            float s = speed;
            float wIdle, wWalk, wRun;
            if (s <= walkRef) { wWalk = s / walkRef; wIdle = 1f - wWalk; wRun = 0f; }
            else { wRun = Mathf.Clamp01((s - walkRef) / (runRef - walkRef)); wWalk = 1f - wRun; wIdle = 0f; }
            // fall back gracefully when a clip is missing
            if (!hasClip[2]) { wWalk += wRun; wRun = 0f; }
            if (!hasClip[1]) { if (hasClip[2]) wRun += wWalk; else wIdle += wWalk; wWalk = 0f; }
            if (!hasClip[0]) { if (hasClip[1]) wWalk += wIdle; else wRun += wIdle; wIdle = 0f; }
            float[] wts = { wIdle, wWalk, wRun };
            for (int i = 0; i < 3; i++)
            {
                if (!hasClip[i]) continue;
                mixer.SetInputWeight(i, wts[i]);
                if (i == 1) clips[i].SetSpeed(Mathf.Clamp(s / walkRef, 0.6f, 1.6f));
                if (i == 2) clips[i].SetSpeed(Mathf.Clamp(s / runRef, 0.7f, 1.4f));
                var clip = clips[i].GetAnimationClip();
                if (clip != null && clip.length > 0f && clips[i].GetTime() > clip.length)
                    clips[i].SetTime(clips[i].GetTime() % clip.length);   // loop even if "Loop Time" is off
            }
        }

        public void SetVisible(bool v)
        {
            if (v == visible) return;
            visible = v;
            foreach (var r in renderers) if (r) r.enabled = v;
            foreach (var l in lights) if (l) l.enabled = v;
        }

        void Update()
        {
            if (rig != null) { rig.speed = speed; rig.stunned = stunned; }
            else if (graph.IsValid()) UpdateWeights();
            else if (driveController && animator != null) animator.SetFloat("Speed", speed);
            UpdateStars();
        }

        void UpdateStars()
        {
            if (!stunned || !visible)
            {
                if (stars) stars.gameObject.SetActive(false);
                return;
            }
            if (stars == null)
            {
                stars = Pivot(transform, Vector3.zero, "StunStars");
                var mat = Mats.Emissive(new Color(1f, 0.88f, 0.4f), new Color(3f, 2.5f, 0.8f));
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f;
                    NoShadow(Part(stars, Sphere, V(Mathf.Cos(a) * 0.35f, 0, Mathf.Sin(a) * 0.35f), Vector3.one * 0.1f, mat, name: "Star"));
                }
            }
            stars.gameObject.SetActive(true);
            stars.localPosition = V(0, height + 0.25f, 0);
            stars.localRotation = Quaternion.Euler(0, Time.time * 240f, 0);
        }

        /// <summary>For editor previews: pose the rig as if moving at `s` m/s.</summary>
        public void PreviewPose(float s, float seconds)
        {
            if (rig == null) return;
            rig.speed = s;
            for (float t = 0; t < seconds; t += 1f / 60f) rig.Animate(1f / 60f);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
