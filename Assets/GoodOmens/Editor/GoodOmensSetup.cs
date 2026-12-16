using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GoodOmens.EditorTools
{
    /// <summary>
    /// Creates everything the game needs: base materials (so shaders ship in builds), the CastConfig asset,
    /// and the GoodOmens scene (added first in Build Settings). Runs once automatically, or from the menu.
    /// </summary>
    [InitializeOnLoad]
    public static class GoodOmensSetup
    {
        public const string Root = "Assets/GoodOmens";
        public const string Res = Root + "/Resources/GoodOmens";
        public const string ScenePath = Root + "/Scenes/GoodOmens.unity";
        const string CastPath = Res + "/CastConfig.asset";

        static GoodOmensSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(ScenePath) && File.Exists(Res + "/BaseLit.mat") && File.Exists(CastPath)) return;
                Run(true);
            };
        }

        [MenuItem("Good Omens/Set Up Project", priority = 0)]
        static void Menu() => Run(true);

        [MenuItem("Good Omens/Open Game Scene", priority = 1)]
        static void OpenScene()
        {
            if (!File.Exists(ScenePath)) Run(false);
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Good Omens/Edit Cast (swap in your own models)", priority = 20)]
        static void SelectCast()
        {
            if (!File.Exists(CastPath)) Run(false);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<CastConfig>(CastPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        /// <summary>Entry point for -executeMethod in batch mode.</summary>
        public static void BatchSetup() => Run(false);

        static void Run(bool openScene)
        {
            Folder(Root);
            Folder(Root + "/Resources");
            Folder(Res);
            Folder(Root + "/Scenes");
            Folder(Root + "/Models");
            Folder(Root + "/Animations");

            Mat("BaseLit", Mats.LitShader, m => { });
            Mat("BaseLitEmissive", Mats.LitShader, m =>
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            Mat("Glow", Mats.UnlitShader, m => Mats.MakeTransparent(m, true));
            Mat("ParticleAdd", Mats.ParticleShader, m => Mats.MakeTransparent(m, true));
            Mat("ParticleAlpha", Mats.ParticleShader, m => Mats.MakeTransparent(m, false));
            Mat("LineAdd", Mats.ParticleShader, m => Mats.MakeTransparent(m, true));
            Mat("Sky", Mats.SkyShader, m => { });
            Mat("WorldText", Mats.TextShader, m => { });

            var cast = AssetDatabase.LoadAssetAtPath<CastConfig>(CastPath);
            if (cast == null)
            {
                cast = ScriptableObject.CreateInstance<CastConfig>();
                cast.ResetEntries();
                AssetDatabase.CreateAsset(cast, CastPath);
            }
            else
            {
                cast.ResetEntries();   // add slots for any characters added since
                EditorUtility.SetDirty(cast);
            }
            AssetDatabase.SaveAssets();
            PlayerSettings.productName = "Here Be Dragons";
            PlayerSettings.companyName = "GoodOmensDragonsFanGame";
            MakeScene(openScene);
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void Mat(string name, string shader, System.Action<Material> setup)
        {
            string p = Res + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(p) != null) return;
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogWarning($"Good Omens: shader '{shader}' not found; skipping {name}.mat"); return; }
            var m = new Material(sh) { name = name };
            setup(m);
            AssetDatabase.CreateAsset(m, p);
        }

        static void MakeScene(bool open)
        {
            if (!File.Exists(ScenePath))
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.Log("Good Omens: scene not created (you cancelled saving). Run Good Omens > Set Up Project to try again.");
                    return;
                }
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Here Be Dragons").AddComponent<GameView3D>();
                // fog and a sky here so builds keep the fog shader variants and skybox shader
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 60;
                RenderSettings.fogEndDistance = 250;
                var sky = AssetDatabase.LoadAssetAtPath<Material>(Res + "/Sky.mat");
                if (sky) RenderSettings.skybox = sky;
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("Good Omens: created " + ScenePath + ". Press Play!");
            }
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();

            if (open && SceneManager.GetActiveScene().path != ScenePath && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Good Omens/Build Windows exe", priority = 40)]
        public static void BuildWindows()
        {
            Run(false);
            string exe = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "dist", "HereBeDragons", "HereBeDragons.exe"));
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-buildOut") exe = Path.GetFullPath(Path.Combine(args[i + 1], "HereBeDragons.exe"));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Debug.Log($"Good Omens: build {report.summary.result} -> {exe}");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
