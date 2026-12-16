using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GoodOmens.EditorTools
{
    /// <summary>
    /// Renders still images of every level (with its cast standing where the level starts them) and close-ups of
    /// the characters, without entering Play mode. Handy for checking the art.
    /// Batch mode: -executeMethod GoodOmens.EditorTools.GoodOmensPreview.BatchRender -previewOut &lt;folder&gt;
    /// </summary>
    public static class GoodOmensPreview
    {
        [MenuItem("Good Omens/Developer/Render Preview Shots", priority = 100)]
        static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Previews"));
            Render(dir);
            EditorUtility.RevealInFinder(dir);
        }

        public static void BatchRender()
        {
            var args = System.Environment.GetCommandLineArgs();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Previews"));
            string only = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-previewOut") dir = args[i + 1];
                if (args[i] == "-previewOnly") only = args[i + 1];
            }
            Render(dir, only);
        }

        static void Render(string dir, string only = null)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = 70f;
            var grade = PostFx.Create(null);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 600f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            if (only == "poster") { cam.targetTexture = null; Object.DestroyImmediate(rt); Poster(dir, cam, sun); return; }
            if (only == null || only == "studio") Studio(dir, cam, rt, sun);
            if (only == "studio") { cam.targetTexture = null; Object.DestroyImmediate(rt); return; }

            for (int i = 0; i < Levels.All.Count; i++)
            {
                if (only != null && only != "cast" && only != $"level{i + 1}") continue;
                var L = Levels.All[i];
                var root = new GameObject("Level").transform;
                World3D.Build(L, root, i * 7 + 1);
                World3D.ApplyAtmosphere(L, sun, grade);

                // put the cast where the level starts them
                var game = new Game(Path.Combine(Path.GetTempPath(), "go_preview_save.json"));
                game.NewGame("coop", i);
                game.StartLevel();
                var posed = new System.Collections.Generic.List<GameObject>();
                foreach (var p in game.players) posed.Add(Pose(root, p.anim, p.x, p.y, 200f, 0.4f));
                foreach (var f in game.followers) posed.Add(Pose(root, f.anim, f.x, f.y, 180f, 0f));
                foreach (var e in game.enemies) posed.Add(Pose(root, e.anim, e.x, e.y, 160f, 1.2f));
                foreach (var it in game.pickups)
                {
                    var t = new GameObject("Pickup").transform;
                    t.SetParent(root);
                    t.position = World3D.W(it.x, it.y) + Vector3.up * 1.1f;
                    World3D.Item(it.kind, t).localScale = Vector3.one * 1.3f;
                }

                // a throwaway frame first: the first render after building a scene comes out washed-out
                Shot(cam, rt, World3D.Center + new Vector3(0, 10, -10), World3D.Center, Path.Combine(Path.GetTempPath(), "go_warmup.png"));
                if (only != "cast")
                {
                    var c = World3D.Center;
                    Shot(cam, rt, c + new Vector3(0, 22, -24), c + new Vector3(0, 0, 3), Path.Combine(dir, $"level{i + 1}_overview.png"));
                    var sp = World3D.W(game.players[0].x, game.players[0].y);
                    Shot(cam, rt, sp + new Vector3(0.8f, 2.6f, -5.2f), sp + new Vector3(0.6f, 1.3f, 4f), Path.Combine(dir, $"level{i + 1}_player.png"));
                    var g = World3D.W(L.goalPos);
                    Shot(cam, rt, g + new Vector3(2f, 3f, -11f), g + new Vector3(0, 2.5f, 2f), Path.Combine(dir, $"level{i + 1}_goal.png"));
                }

                if (i == 0 && (only == null || only == "cast"))
                {
                    foreach (var go in posed) Object.DestroyImmediate(go);
                    // the whole cast in a row: people first, then dragons
                    string[] cast =
                    {
                        "aziraphale", "crowley", "hiccup", "astrid", "fishlegs", "snotlout", "ruffnut", "tuffnut", "valka",
                        "viking", "hastur", "beelzebub", "michael", "uriel", "metatron", "shax", "eric", "grimmel", "drago", "soldier",
                    };
                    string[] dragons = { "toothless", "stormfly", "meatlug", "hookfang", "barfbelch", "cloudjumper", "terror", "gronckle", "nadder", "raider", "thrall", "deathgripper" };
                    var lineRoot = new GameObject("Lineup").transform;
                    lineRoot.SetParent(root);
                    float x = 4f;
                    foreach (var id in cast)
                    {
                        var v = CharacterVisual.Create(lineRoot, id);
                        v.transform.SetPositionAndRotation(new Vector3(x, 0, 9.5f), Quaternion.Euler(0, 180f, 0));
                        v.PreviewPose(0f, 1.3f);
                        x += 1.3f;
                    }
                    float dx = 3f;
                    foreach (var id in dragons)
                    {
                        var v = CharacterVisual.Create(lineRoot, id);
                        v.transform.SetPositionAndRotation(new Vector3(dx, 0, 4.5f), Quaternion.Euler(0, 150f, 0));
                        v.PreviewPose(0f, 1.3f);
                        dx += 3.2f;
                    }
                    Shot(cam, rt, new Vector3(9.2f, 1.4f, 3.2f), new Vector3(9.2f, 1.0f, 9.5f), Path.Combine(dir, "cast_1.png"));
                    Shot(cam, rt, new Vector3(21.3f, 1.4f, 3.2f), new Vector3(21.3f, 1.0f, 9.5f), Path.Combine(dir, "cast_2.png"));
                    Shot(cam, rt, new Vector3(10f, 2.4f, -4f), new Vector3(10f, 0.9f, 4.5f), Path.Combine(dir, "dragons_1.png"));
                    Shot(cam, rt, new Vector3(28f, 2.4f, -4f), new Vector3(28f, 0.9f, 4.5f), Path.Combine(dir, "dragons_2.png"));
                    Shot(cam, rt, new Vector3(4.6f, 1.75f, 8.2f), new Vector3(4.0f, 1.62f, 9.5f), Path.Combine(dir, "face_azi.png"), 30f);
                    Shot(cam, rt, new Vector3(5.9f, 1.85f, 8.2f), new Vector3(5.3f, 1.72f, 9.5f), Path.Combine(dir, "face_crowley.png"), 30f);
                    Shot(cam, rt, new Vector3(7.2f, 1.8f, 8.2f), new Vector3(6.6f, 1.7f, 9.5f), Path.Combine(dir, "face_hiccup.png"), 30f);

                    var walkers = new GameObject("Walkers").transform;
                    walkers.SetParent(root);
                    string[] walk = { "aziraphale", "crowley", "hiccup", "toothless", "snake", "bentley" };
                    for (int k = 0; k < walk.Length; k++)
                    {
                        var v = CharacterVisual.Create(walkers, walk[k]);
                        v.transform.SetPositionAndRotation(new Vector3(12f + k * 2.4f + (k == 5 ? 1.5f : 0), 0, 5.5f), Quaternion.Euler(0, 90, 0));
                        v.PreviewPose(walk[k] == "bentley" ? 8f : walk[k] == "toothless" ? 4f : 6f, 0.37f + k * 0.11f);
                    }
                    Shot(cam, rt, new Vector3(18f, 1.3f, 0f), new Vector3(18f, 0.9f, 5.5f), Path.Combine(dir, "walk_cycle.png"));
                }
                Object.DestroyImmediate(root.gameObject);
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Debug.Log("Good Omens: preview shots written to " + dir);
        }

        /// <summary>
        /// The cast in a plain, evenly lit studio: lineups of the people, close-ups of faces, and every dragon on its own
        /// (studio_*.png). Handy for judging the character art without a level's lighting in the way.
        /// </summary>
        static void Studio(string dir, Camera cam, RenderTexture rt, Light sun)
        {
            var root = new GameObject("Studio").transform;
            sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            sun.color = new Color(1f, 0.97f, 0.92f);
            sun.intensity = 1.5f;
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(root);
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(20f, -40f, 0f);
            fill.intensity = 0.55f;
            fill.color = new Color(0.85f, 0.9f, 1f);
            fill.shadows = LightShadows.None;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);
            RenderSettings.fog = false;
            var oldClear = cam.clearFlags;
            var oldBg = cam.backgroundColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.66f, 0.7f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(root);
            floor.transform.localScale = Vector3.one * 20f;
            floor.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.55f, 0.56f, 0.56f), 0.1f);

            string[][] groups =
            {
                new[] { "crowley", "aziraphale", "michael", "uriel", "shax" },
                new[] { "eric", "metatron", "beelzebub", "hastur" },
                new[] { "hiccup", "astrid", "fishlegs", "snotlout" },
                new[] { "ruffnut", "tuffnut", "valka", "viking" },
                new[] { "grimmel", "drago", "soldier", "gobber", "stoick" },
            };
            for (int gi = 0; gi < groups.Length; gi++)
            {
                var g = new GameObject("Group").transform;
                g.SetParent(root);
                var ids = groups[gi];
                for (int k = 0; k < ids.Length; k++)
                {
                    var v = CharacterVisual.Create(g, ids[k]);
                    v.transform.SetPositionAndRotation(new Vector3((k - (ids.Length - 1) * 0.5f) * 1.1f, 0, 0), Quaternion.Euler(0, 168f, 0));
                    v.PreviewPose(0f, 1.3f);
                }
                float half = ids.Length * 0.55f;
                if (gi == 0)   // the first render after building a scene comes out washed out: throw one away
                    Shot(cam, rt, new Vector3(0, 1.25f, -2.2f - half * 1.15f), new Vector3(0, 0.95f, 0), Path.Combine(Path.GetTempPath(), "go_warmup.png"), 40f);
                Shot(cam, rt, new Vector3(0, 1.25f, -2.2f - half * 1.15f), new Vector3(0, 0.95f, 0), Path.Combine(dir, $"studio_people{gi + 1}.png"), 40f);
                if (gi == 0 || gi == 2)
                    for (int k = 0; k < ids.Length && k < 4; k++)
                    {
                        float x = (k - (ids.Length - 1) * 0.5f) * 1.1f;
                        float hgt = CharacterVisual.DefaultHeight(ids[k]);
                        Shot(cam, rt, new Vector3(x + 0.12f, hgt * 0.93f, -0.75f), new Vector3(x, hgt * 0.9f, 0), Path.Combine(dir, $"studio_face_{ids[k]}.png"), 30f);
                    }
                if (gi == 2)   // Hiccup from behind and the side: the hair, the vest, the prosthetic
                {
                    Shot(cam, rt, new Vector3(-3.8f, 1.0f, 1.6f), new Vector3(-1.65f, 0.9f, 0), Path.Combine(dir, "studio_hiccup_side.png"), 35f);
                }
                Object.DestroyImmediate(g.gameObject);
            }

            // expressions: three moods side by side per image
            var moodSets = new[]
            {
                new[] { Mood.Neutral, Mood.Happy, Mood.Angry },
                new[] { Mood.Evil, Mood.Surprised, Mood.Smug },
                new[] { Mood.Worried, Mood.Sad, Mood.Grin },
            };
            foreach (var id in new[] { "crowley", "aziraphale", "hiccup", "grimmel" })
                for (int ms = 0; ms < moodSets.Length; ms++)
                {
                    var g = new GameObject("Moods").transform;
                    g.SetParent(root);
                    float hgt = CharacterVisual.DefaultHeight(id);
                    for (int k = 0; k < 3; k++)
                    {
                        var v = CharacterVisual.Create(g, id);
                        v.transform.SetPositionAndRotation(new Vector3((k - 1) * 0.62f, 0, 0), Quaternion.Euler(0, 180f, 0));
                        v.Express(moodSets[ms][k], ms == 1 && k == 1, Gesture.None, null);
                        v.PreviewPose(0f, 1.2f);
                    }
                    Shot(cam, rt, new Vector3(0, hgt * 0.92f, -2.3f), new Vector3(0, hgt * 0.9f, 0), Path.Combine(dir, $"studio_mood_{id}_{ms + 1}.png"), 40f);
                    Object.DestroyImmediate(g.gameObject);
                }
            {
                // Grimmel's welcome, and Crowley pointing, Aziraphale with a hand on his heart, Hiccup shrugging
                var g = new GameObject("Gestures").transform;
                g.SetParent(root);
                var acts = new (string id, Mood m, Gesture ge)[] { ("grimmel", Mood.Evil, Gesture.Welcome), ("crowley", Mood.Smug, Gesture.Point),
                                                                  ("aziraphale", Mood.Happy, Gesture.Chest), ("hiccup", Mood.Worried, Gesture.Shrug) };
                for (int k = 0; k < acts.Length; k++)
                {
                    var v = CharacterVisual.Create(g, acts[k].id);
                    v.transform.SetPositionAndRotation(new Vector3((k - 1.5f) * 1.2f, 0, 0), Quaternion.Euler(0, 172f, 0));
                    v.Express(acts[k].m, false, acts[k].ge, null);
                    v.PreviewPose(0f, 1.5f);
                }
                Shot(cam, rt, new Vector3(0, 1.2f, -4.6f), new Vector3(0, 1.0f, 0), Path.Combine(dir, "studio_gestures.png"), 40f);
                Object.DestroyImmediate(g.gameObject);
            }
            foreach (var m in new[] { Mood.Neutral, Mood.Snarl, Mood.Happy })
            {
                var g = new GameObject("ToothlessMood").transform;
                g.SetParent(root);
                var v = CharacterVisual.Create(g, "toothless");
                v.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 200f, 0));
                v.Express(m, false, Gesture.None, null);
                v.PreviewPose(0f, 1.5f);
                var hp = v.Head.position;
                var fwd = v.transform.forward;
                Shot(cam, rt, hp + fwd * 1.4f + v.transform.right * 0.35f + Vector3.up * 0.1f, hp + fwd * 0.15f, Path.Combine(dir, $"studio_toothless_{m.ToString().ToLower()}.png"), 35f);
                Object.DestroyImmediate(g.gameObject);
            }

            string[] dragons = { "toothless", "stormfly", "meatlug", "hookfang", "barfbelch", "cloudjumper", "terror", "gronckle", "nadder", "raider",
                                 "thrall", "deathgripper", "reddeath", "bewilderbeast" };
            foreach (var id in dragons)
            {
                var g = new GameObject("Dragon").transform;
                g.SetParent(root);
                var v = CharacterVisual.Create(g, id);
                v.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 215f, 0));
                v.PreviewPose(0f, 1.3f);
                float s = DragonLook.For(id).size;
                float d = 4.6f * s;
                Shot(cam, rt, new Vector3(-0.2f * d, 0.55f * d, -d), new Vector3(0, 0.75f * s, -0.2f * s), Path.Combine(dir, $"studio_dragon_{id}.png"), 40f);
                if (id == "toothless")
                {
                    // a close-up of the head, from in front and a little to one side
                    Transform headT = null;
                    foreach (var tr in v.GetComponentsInChildren<Transform>()) if (tr.name == "Head") { headT = tr; break; }
                    if (headT != null)
                    {
                        var hp = headT.position;
                        var fwd = v.transform.forward;
                        Shot(cam, rt, hp + fwd * 1.5f + v.transform.right * 0.5f + Vector3.up * 0.2f, hp + fwd * 0.15f, Path.Combine(dir, "studio_toothless_face.png"), 35f);
                    }
                    v.transform.rotation = Quaternion.Euler(0, 90f, 0);
                    v.PreviewPose(4f, 0.7f);
                    Shot(cam, rt, new Vector3(0, 1.4f, -5.2f), new Vector3(0, 0.8f, 0), Path.Combine(dir, "studio_toothless_run.png"), 45f);
                }
                Object.DestroyImmediate(g.gameObject);
            }

            cam.clearFlags = oldClear;
            cam.backgroundColor = oldBg;
            Object.DestroyImmediate(root.gameObject);
        }

        /// <summary>
        /// The whole cast in one group shot (cast_poster.png, 2400x1200): dragons at the back, two rows of people,
        /// the heroes in front with Toothless beside Hiccup. Used for the README.
        /// </summary>
        static void Poster(string dir, Camera cam, Light sun)
        {
            var root = new GameObject("Poster").transform;
            sun.transform.rotation = Quaternion.Euler(38f, 160f, 0f);
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.intensity = 1.5f;
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(root);
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(18f, -30f, 0f);
            fill.intensity = 0.6f;
            fill.color = new Color(0.82f, 0.88f, 1f);
            fill.shadows = LightShadows.None;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.44f, 0.45f, 0.5f);
            RenderSettings.fog = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(root);
            floor.transform.localScale = Vector3.one * 20f;
            floor.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.5f, 0.52f, 0.52f), 0.1f);

            // "" leaves a gap in the row (for Toothless, who stands in front beside Hiccup)
            void Row(string[] ids, float z, float spacing, float xShift, float yawSpread)
            {
                for (int k = 0; k < ids.Length; k++)
                {
                    if (ids[k] == "") continue;
                    float x = (k - (ids.Length - 1) * 0.5f) * spacing + xShift;
                    var v = CharacterVisual.Create(root, ids[k]);
                    v.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, 180f + x * yawSpread, 0));
                    v.PreviewPose(0f, 1.3f);
                }
            }
            Row(new[] { "stormfly", "meatlug", "hookfang", "cloudjumper", "barfbelch", "deathgripper" }, 5.2f, 2.2f, 0f, 2f);
            Row(new[] { "shax", "beelzebub", "hastur", "uriel", "valka", "stoick", "gobber", "viking", "grimmel", "drago", "soldier" }, 1.9f, 0.95f, 0.45f, 1.5f);
            Row(new[] { "eric", "metatron", "michael", "aziraphale", "crowley", "hiccup", "", "", "astrid", "fishlegs", "snotlout", "ruffnut", "tuffnut" }, 0f, 0.9f, 0f, 1.5f);
            var tl = CharacterVisual.Create(root, "toothless");
            tl.transform.SetPositionAndRotation(new Vector3(0.45f, 0, -0.5f), Quaternion.Euler(0, 200f, 0));
            tl.PreviewPose(0f, 1.3f);

            var rt = new RenderTexture(2400, 1200, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var pos = new Vector3(0, 3.4f, -10.5f);
            var look = new Vector3(0, 1.25f, 1.5f);
            Shot(cam, rt, pos, look, Path.Combine(Path.GetTempPath(), "go_warmup.png"), 31f);
            Shot(cam, rt, pos, look, Path.Combine(dir, "cast_poster.png"), 31f);
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root.gameObject);
            Debug.Log("Good Omens: poster written to " + dir);
        }

        static GameObject Pose(Transform root, string id, float x, float y, float yaw, float speed)
        {
            var v = CharacterVisual.Create(root, id);
            v.transform.SetPositionAndRotation(World3D.W(x, y), Quaternion.Euler(0, yaw, 0));
            v.PreviewPose(speed, 0.6f);
            return v.gameObject;
        }

        static void Shot(Camera cam, RenderTexture rt, Vector3 pos, Vector3 look, string file, float fov = 55f)
        {
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
