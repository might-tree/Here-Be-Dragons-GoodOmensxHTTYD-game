using UnityEngine;

namespace GoodOmens
{
    /// <summary>A facial expression for the story scenes. Dragons read Angry/Snarl as a snarl and Happy as a gummy smile.</summary>
    public enum Mood { Neutral, Happy, Grin, Evil, Angry, Worried, Sad, Surprised, Smug, Snarl }

    /// <summary>What the arms are doing while a character talks.</summary>
    public enum Gesture { None, Talk, Point, Shrug, Welcome, Chest, Fist }

    /// <summary>Base class for the code-animated placeholder characters (people, dogs, the Bentley).</summary>
    public abstract class ProcRig : MonoBehaviour
    {
        [HideInInspector] public float speed;     // ground speed in m/s, set by CharacterVisual
        [HideInInspector] public bool stunned;

        // acting, for the story scenes
        [HideInInspector] public Mood mood;
        [HideInInspector] public bool talking;
        [HideInInspector] public Gesture gesture;
        [HideInInspector] public bool hasLook;
        [HideInInspector] public Vector3 lookAt;   // world point the eyes and head turn towards (when hasLook)

        protected float t;

        public abstract float Height { get; }

        /// <summary>The head, for framing close-ups (the root when there isn't one).</summary>
        public virtual Transform HeadBone => transform;

        void Update() => Animate(Time.deltaTime);

        /// <summary>Advances the procedural animation. Public so editor previews can pose the rig.</summary>
        public abstract void Animate(float dt);

        /// <summary>Smooth 0..1 noise for mouth flaps and fidgets.</summary>
        protected static float Noise(float x, float seed) => Mathf.PerlinNoise(x, seed);
    }
}
