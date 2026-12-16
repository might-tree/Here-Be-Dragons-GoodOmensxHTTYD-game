using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>
    /// Lets you swap the built-in characters for rigged models of your own. Lives at
    /// Assets/GoodOmens/Resources/GoodOmens/CastConfig.asset. Leave a model empty to keep the built-in figure.
    /// Humanoid models (e.g. from Mixamo) can share the default Idle/Walk/Run clips below.
    /// </summary>
    [CreateAssetMenu(menuName = "Good Omens/Cast Config", fileName = "CastConfig")]
    public class CastConfig : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Who this model plays, e.g. crowley, aziraphale, hiccup, toothless, stormfly, grimmel, bentley")]
            public string id;
            [Tooltip("A model or prefab. Rigged models need an Animator with an Avatar (Rig: Humanoid for people).")]
            public GameObject model;
            [Tooltip("Height in metres the model is scaled to. 0 = the character's default height.")]
            public float height;
            [Tooltip("Extra rotation if the model doesn't face +Z (forward).")]
            public Vector3 rotationOffset;
            [Tooltip("Optional clips just for this character; empty slots use the defaults below.")]
            public AnimationClip idle, walk, run;
        }

        [Header("Default humanoid animation (used by any rigged person without their own clips)")]
        public AnimationClip defaultIdle;
        public AnimationClip defaultWalk;
        public AnimationClip defaultRun;
        [Tooltip("Ground speed (m/s) at which the walk and run clips look right.")]
        public float walkClipSpeed = 1.6f, runClipSpeed = 5.5f;

        [Header("Characters")]
        public List<Entry> cast = new List<Entry>();

        public static readonly string[] Ids =
        {
            // heroes
            "aziraphale", "crowley", "hiccup", "astrid", "fishlegs", "snotlout", "ruffnut", "tuffnut", "valka",
            // dragons
            "toothless", "stormfly", "meatlug", "hookfang", "barfbelch", "cloudjumper", "terror",
            // villains and extras
            "viking", "hastur", "beelzebub", "michael", "uriel", "metatron", "shax", "eric", "grimmel", "drago", "soldier",
            "gronckle", "nadder", "raider", "thrall", "deathgripper", "reddeath", "bewilderbeast",
            // Crowley's other forms
            "snake", "bentley",
        };

        public Entry Get(string id) => cast.Find(e => e != null && e.id == id);

        public void ResetEntries()
        {
            foreach (var id in Ids)
                if (Get(id) == null) cast.Add(new Entry { id = id });
        }

        static CastConfig loaded;
        static bool tried;

        public static CastConfig Load()
        {
            if (!tried || loaded == null)
            {
                tried = true;
                loaded = Resources.Load<CastConfig>("GoodOmens/CastConfig");
            }
            return loaded;
        }
    }
}
