using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static GoodOmens.Shapes;
using Option = GoodOmens.GameUI.Option;

namespace GoodOmens
{
    /// <summary>
    /// Runs the game in 3D. The rules live in <see cref="Game"/> (the same, tested logic as the 2D version);
    /// this class feeds it camera-relative input, then mirrors its state into the 3D world every frame:
    /// characters, pickups, strikes, effects, speech, menus and the HUD.
    /// </summary>
    public class GameView3D : MonoBehaviour
    {
        class Actor
        {
            public Transform root;
            public CharacterVisual body, car, snake;
            public Vector3 last;
            public float speed;
            public bool placed;
            public Light glow;
            public Mesh cone;
            public Renderer coneR;
            public Transform cage, spell;
        }

        class Item
        {
            public Transform root, model;
            public float seed;
        }

        Game game;
        CameraRig rig;
        GameUI ui;
        StoryStage stage;
        bool loading, loadingNow;
        Sfx sfx;
        Light sun;
        ColorAdjustments grade;
        float sunBase, flashT, lastShake;
        int lastHits;

        Transform levelRoot, actorsRoot;
        int builtLevel = -1;
        string lastState;
        List<MenuEntry> lastMenu;
        List<Player> lastPlayers;

        readonly Dictionary<Player, Actor> playerVis = new Dictionary<Player, Actor>();
        readonly Dictionary<Follower, Actor> followerVis = new Dictionary<Follower, Actor>();
        readonly Dictionary<Enemy, Actor> enemyVis = new Dictionary<Enemy, Actor>();
        readonly Dictionary<Pickup, Item> itemVis = new Dictionary<Pickup, Item>();
        readonly Dictionary<Strike, Transform> strikeVis = new Dictionary<Strike, Transform>();
        Actor allyVis, riderVis, rider2Vis;
        HashSet<Bolt2D> seenBolts = new HashSet<Bolt2D>();
        HashSet<Particle> seenFx = new HashSet<Particle>();
        HashSet<FloatText> seenText = new HashSet<FloatText>();

        Transform goalRoot, goalRing;
        GameObject goalBeam;
        Material ringIdle, ringReady;
        bool goalWasReady;

        static readonly Color AziCol = new Color(1f, 0.95f, 0.78f), CrowleyCol = new Color(1f, 0.6f, 0.52f), HiccupCol = new Color(0.7f, 0.85f, 1f);

        /// <summary>Marks which story scene is showing, so it's built once.</summary>
        class Story { public Line[] lines; }

        static Color ColFor(string who) => who == "aziraphale" ? AziCol : who == "hiccup" ? HiccupCol : CrowleyCol;

        // ------------------------------------------------------------------ boot
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<GameView3D>() == null) new GameObject("Here Be Dragons").AddComponent<GameView3D>();
        }

        void Awake()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
            foreach (var c in FindObjectsByType<Camera>()) if (c.gameObject != gameObject) c.gameObject.SetActive(false);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = true;
            rig = camGo.AddComponent<CameraRig>();
            rig.cam = cam;
            rig.TargetSpeed = () => game.players.Count > 0 && playerVis.TryGetValue(game.players[0], out var a) ? a.speed : 0f;
            camGo.transform.position = new Vector3(20, 6, -6);

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = 70f;

            grade = PostFx.Create(transform);
            sfx = gameObject.AddComponent<Sfx>();
            ui = new GameObject("UI", typeof(RectTransform)).AddComponent<GameUI>();
            ui.sfx = sfx;

            game = new Game
            {
                PlaySound = name => sfx.Play(name),
                OnQuit = Quit,
                MoveInput = MoveFor,
            };
            stage = new StoryStage(rig, ui);
            ReadAutoshot();
        }

        // ------------------------------------------------------------------ loading
        // Characters are sculpted the first time they are needed (the meshes are shared from then on), behind a
        // loading screen with a progress bar, so the game never sits on a frozen frame while it builds them.
        readonly HashSet<string> warm = new HashSet<string>();

        static readonly (string id, float x)[] TitleLineup =
        {
            ("stormfly", 470), ("astrid", 540), ("hiccup", 588), ("aziraphale", 636), ("crowley", 684), ("toothless", 750), ("fishlegs", 820),
        };

        static bool CanSculpt(string id) => id == "bentley" || id == "snake" || Allies.IsDragon(id) || HumanRig.Known(id);

        static string Pretty(string id) =>
            Allies.IsDragon(id) ? Allies.DragonName(id) : id == "bentley" ? "the Bentley" : id == "snake" ? "Crowley (snake)" : Game.Cap(id);

        /// <summary>Who the new state will put on screen.</summary>
        IEnumerable<string> CastNow()
        {
            var lv = game.level;
            switch (game.state)
            {
                case "title":
                case "levels":
                    foreach (var (id, _) in TitleLineup) yield return id;
                    break;
                case "story":
                    bool epilogue = ReferenceEquals(game.story, Levels.Epilogue);
                    foreach (var l in game.story) yield return StoryStage.IdFor(l.who);
                    foreach (var e in epilogue ? new[] { "toothless" } : lv.extras) yield return e.Split(':')[0];
                    if (!epilogue) yield return lv.boss;
                    break;
                case "intro":
                    yield return lv.boss;
                    break;
                case "play":
                    yield return lv.boss;
                    foreach (var p in game.players)
                    {
                        yield return p.anim;
                        if (p.power == "bentley" || p.power == "snake") yield return p.power;
                    }
                    foreach (var f in game.followers) yield return f.anim;
                    if (game.ally != null)
                    {
                        yield return game.ally.anim;
                        yield return game.ally.rider?.anim;
                        yield return game.ally.rider2?.anim;
                    }
                    foreach (var e in game.enemies) yield return e.anim;
                    foreach (var m in lv.minions) yield return m.anim ?? m.kind;
                    yield return lv.bigMinion?.anim;
                    break;
            }
        }

        List<string> ColdCast() =>
            CastNow().Where(id => !string.IsNullOrEmpty(id) && !warm.Contains(id) && CanSculpt(id)).Distinct().ToList();

        /// <summary>Shows the loading screen, sculpts whoever is new (with a progress bar), then builds the state.</summary>
        System.Collections.IEnumerator Load(List<string> cold, string place)
        {
            loading = true;
            ui.ShowLoading($"Loading {place}...", cold.Count > 0 ? 0f : -1f);
            yield return null;
            yield return null;   // let the loading screen actually reach the screen
            if (cold.Count > 0)
            {
                var holder = new GameObject("Sculpting").transform;
                holder.position = new Vector3(0, -500f, 0);
                for (int i = 0; i < cold.Count; i++)
                {
                    string id = cold[i];
                    ui.ShowLoading($"Sculpting the cast:  {Pretty(id)}", i / (float)cold.Count);
                    yield return null;
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    Destroy(CharacterVisual.Create(holder, id).gameObject);
                    warm.Add(id);
                    Debug.Log($"Here Be Dragons: sculpted {id} in {sw.ElapsedMilliseconds} ms");
                }
                Destroy(holder.gameObject);
                ui.ShowLoading($"Loading {place}...", 1f);
                yield return null;
            }
            loadingNow = true;
            SyncState();
            loadingNow = false;
            ui.HideLoading();
            loading = false;
        }

        /// <summary>True when showing the new state means building a level's scenery, which takes a moment.</summary>
        bool NeedsLoad(string prev)
        {
            switch (game.state)
            {
                case "title": return prev != "levels" || builtLevel != 0;
                case "levels": return builtLevel != 0 || prev == null;
                case "story": return !ReferenceEquals(game.story, Levels.Epilogue) && builtLevel != game.levelI;
                case "intro": return prev != "story" || builtLevel != game.levelI;
                default: return false;
            }
        }

        // ------------------------------------------------------------------ self-test screenshots
        // HereBeDragons.exe -autoshot shot.png [-autolevel 1..8, 0 = title] [-automode coop] [-autoframes 240]
        // HereBeDragons.exe -autoshot shot.png -autostory 6 -autolines 1,5,9: stills of a story scene's lines (shot_1.png ...)
        string autoshot, automode = "solo_azi";
        int autolevel = 1, autoframes = 240, autoframe, autostory, stageFrame;
        int[] autolines;

        void ReadAutoshot()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                switch (args[i])
                {
                    case "-autoshot": autoshot = args[i + 1]; break;
                    case "-autolevel": int.TryParse(args[i + 1], out autolevel); break;
                    case "-automode": automode = args[i + 1]; break;
                    case "-autoframes": int.TryParse(args[i + 1], out autoframes); break;
                    case "-autostory": int.TryParse(args[i + 1], out autostory); break;
                    case "-autolines": autolines = args[i + 1].Split(',').Select(x => int.TryParse(x, out var n) ? n : 1).ToArray(); break;
                }
            }
            if (autoshot == null) return;
            game.muted = true;
            Application.runInBackground = true;
            if (autostory > 0)
            {
                game.NewGame(automode, autostory - 1);
                if (autolines == null) autolines = new[] { 1 };
                return;
            }
            if (autolevel > 0)
            {
                game.NewGame(automode, autolevel - 1);
                game.StartLevel();
                game.MoveInput = AutoPilot;
            }
        }

        /// <summary>For screenshots: head for the nearest thing that still needs doing.</summary>
        Vector2 AutoPilot(Player p)
        {
            Vector2 target = game.level.goalPos;
            float best = float.MaxValue;
            foreach (var it in game.pickups)
                if (!it.got && U.Hypot(it.x - p.x, it.y - p.y) < best) { best = U.Hypot(it.x - p.x, it.y - p.y); target = new Vector2(it.x, it.y); }
            foreach (var f in game.followers)
                if (game.level.mode == "rescue" && f.leader == null && U.Hypot(f.x - p.x, f.y - p.y) < best) { best = U.Hypot(f.x - p.x, f.y - p.y); target = new Vector2(f.x, f.y); }
            var d = target - new Vector2(p.x, p.y);
            return d.magnitude < 4f ? Vector2.zero : d.normalized;
        }

        void TickAutoshot()
        {
            if (autoshot == null) return;
            if (autostory > 0)
            {
                if (!stage.Active) return;
                stageFrame++;
                int slot = stageFrame / 100, phase = stageFrame % 100;
                if (slot >= autolines.Length) { Quit(); return; }
                if (phase == 1) stage.JumpTo(autolines[slot] - 1);
                if (phase == 75) ScreenCapture.CaptureScreenshot(autoshot.Replace(".png", $"_{autolines[slot]}.png"));
                return;
            }
            autoframe++;
            if (autoframe == autoframes) ScreenCapture.CaptureScreenshot(autoshot);
            if (autoframe > autoframes + 10) Quit();
        }

        GameInput.Slot SlotFor(Player p) =>
            !game.Coop ? GameInput.Slot.Solo : p == game.players[0] ? GameInput.Slot.Azi : GameInput.Slot.Crowley;

        /// <summary>Stick or keys, turned by the camera's heading, as a screen-space vector for the game logic.</summary>
        Vector2 MoveFor(Player p)
        {
            var mv = GameInput.Move(SlotFor(p));
            var d = Quaternion.Euler(0, rig.Yaw, 0) * new Vector3(mv.x, 0, mv.y);
            return new Vector2(d.x, -d.z);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ the loop
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (loading) return;   // the loading screen is up (see Load)
            if (GameInput.Mute())
            {
                game.Handle(KeyCode.M);
                ui.Banner(game.muted ? "Sound off" : "Sound on", GameUI.Cream, 1.2f);
            }
            if (GameInput.Fullscreen()) Screen.fullScreen = !Screen.fullScreen;

            if (game.state == "play")
            {
                if (GameInput.Pause()) game.Handle(KeyCode.Escape);
                else
                    foreach (var p in game.players)
                    {
                        if (GameInput.Ability(SlotFor(p))) p.UseAbility(game);
                        if (GameInput.Command(SlotFor(p))) game.CommandAlly();
                    }
            }
            else if (game.state == "story" && stage.Active)
            {
                if (stage.Tick(dt)) game.Click(0);   // the scene is over (or skipped): Continue
            }
            else ui.TickMenu();

            game.Update(dt);
            SyncState();
            if (actorsRoot) SyncWorld(dt);
            TickAutoshot();
        }

        // ------------------------------------------------------------------ screens and states
        void SyncState()
        {
            bool newRun = !ReferenceEquals(game.players, lastPlayers) && game.state == "play";
            if (game.state == lastState && ReferenceEquals(game.menu, lastMenu) && !newRun) return;
            if (!loadingNow)
            {
                // put a loading screen up first, and build behind it (otherwise the game just looks frozen)
                var cold = ColdCast();
                if (cold.Count > 0 || NeedsLoad(lastState))
                {
                    var place = game.state == "title" || game.state == "levels" ? "Berk" : game.level.place;
                    StartCoroutine(Load(cold, place));
                    return;
                }
            }
            string prev = lastState;
            if (game.state != "story" && stage.Active) stage.End();
            lastState = game.state;
            lastMenu = game.menu;
            if (newRun) lastPlayers = game.players;

            bool frozen = game.state == "paused" || game.state == "clear" || game.state == "over";
            Time.timeScale = frozen ? 0f : 1f;
            bool locked = game.state == "play" && !game.Coop;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;

            var lv = game.level;
            switch (game.state)
            {
                case "title":
                    ShowTitleScene();
                    Menu("Here Be Dragons", GameUI.Gold, "A Good Omens and How to Train Your Dragon fan crossover", "", 0.1f, true,
                           (game.save.best > 0 ? $"Best score: {game.save.best}     " : "") + "Arrows/WASD + Enter, or the mouse     M: sound     F11: fullscreen", 0.82f);
                    break;
                case "levels":
                    if (builtLevel != 0 || prev == null) ShowTitleScene();
                    Menu("Choose a level", GameUI.Gold, "Act One: Berk (1-4)     Act Two: Soho (5-8)", "", 0.25f, true, "", 0.88f);
                    break;
                case "story":
                {
                    // acted out in the level: the speakers stand together and the camera cuts between them line by line
                    bool epilogue = ReferenceEquals(game.story, Levels.Epilogue);
                    if (!epilogue) BuildScenery(game.levelI, builtLevel != game.levelI);
                    if (actorsRoot) actorsRoot.gameObject.SetActive(false);   // the epilogue plays over the finished level
                    ui.HideScreen();
                    ui.ShowHud(false);
                    ui.SetMarkers(null);
                    string title = epilogue ? "Epilogue" : $"{game.storyTitle}      Before level {game.levelI + 1}: {lv.name}";
                    stage.Begin(epilogue ? Levels.All[Levels.All.Count - 1] : lv, game.story,
                                epilogue ? new[] { "toothless:happy" } : lv.extras, levelRoot, title);
                    break;
                }
                case "howto":
                    Menu("How to play", GameUI.Gold, "", HowTo(), 0.6f);
                    break;
                case "intro":
                {
                    BuildScenery(game.levelI, prev != "story");
                    rig.SetOrbit(World3D.Center + new Vector3(0, 1, 2), 30f, 28f);
                    Menu(lv.name, GameUI.Gold, $"Level {game.levelI + 1} of {Levels.All.Count}   ·   {lv.place}   ·   playing as {Game.ModeName(game.mode)}",
                         lv.intro + "\n\n" + HowToPass(lv) + AllyNote(lv), 0.5f);
                    break;
                }
                case "play":
                    if (newRun) StartRun();
                    ui.HideScreen();
                    ui.ShowHud(true);
                    break;
                case "paused":
                    // the rules stay readable mid-level: this level's steps, the ally's power and the controls
                    Menu("Paused", GameUI.Gold, $"Level {game.levelI + 1}: {lv.name}   ·   {lv.place}",
                         HowToPass(lv) + AllyNote(lv) + "\n\n" + Controls(), 0.6f);
                    break;
                case "clear":
                {
                    string body = string.Join("\n", game.breakdown.Select(b => $"{b.label}    +{b.pts}")) + $"\n\nScore: {game.score}";
                    Menu($"{lv.name} - cleared!", GameUI.Sky, lv.outro, body, 0.5f);
                    ui.SetMarkers(null);
                    break;
                }
                case "over":
                    Menu(lv.mode == "siege" ? $"{Game.Cap(lv.goalLabel)}: lost" : "Not this time", GameUI.Red, game.why,
                           $"Score: {game.score}" + (game.newBest ? "   - a new best!" : ""), 0.6f);
                    ui.SetMarkers(null);
                    break;
                case "victory":
                    if (actorsRoot) actorsRoot.gameObject.SetActive(true);
                    ShowVictory();
                    Menu("The Dragons Are Free", GameUI.Sky, "Heaven, Hell and Drago all went home empty-handed.",
                           $"Crepes on Greek Street, for an angel, a demon, six riders and an unreasonable number of dragons.\n\nFinal score: {game.score}" +
                           (game.newBest ? "   - a new best!" : ""), 0.15f, true, "", 0.82f);
                    break;
            }
        }

        void Menu(string head, Color col, string sub, string body, float dim, bool left = false, string foot = "", float panel = 0.9f)
        {
            var opts = new List<Option>();
            for (int i = 0; i < game.menu.Count; i++)
            {
                int k = i;
                opts.Add(new Option(game.menu[i].label, () => game.Click(k)));
            }
            System.Action back = game.state == "title" ? null : (System.Action)(() => game.Handle(KeyCode.Escape));
            ui.ShowScreen(head, col, sub, body, opts, back, dim, left, foot, panel, game.menuI);
            if (game.state != "play" && game.state != "paused") ui.ShowHud(false);
        }

        /// <summary>The level's step-by-step instructions, as shown on its intro screen.</summary>
        static string HowToPass(Level lv)
        {
            var sb = new System.Text.StringBuilder("<b><color=#F2D27A>HOW TO PASS THIS LEVEL</color></b>\n");
            for (int i = 0; i < lv.howTo.Length; i++) sb.Append($"{i + 1}.  {lv.howTo[i]}\n");
            sb.Append(lv.mode == "siege" ? $"You have {lv.time:0} seconds to hold out." : $"You have {lv.time:0} seconds. Snacks (pink diamonds) add 8 seconds.");
            return sb.ToString();
        }

        string AllyNote(Level lv)
        {
            if (game.allyChoice == null) return "";
            string d = game.allyChoice;
            string rider = Allies.RiderName(d);
            bool hiccupPlays = game.players != null && (game.mode == "solo_hiccup" || game.mode == "coop_hiccup");
            string who = hiccupPlays && d == "toothless" ? "Toothless" : $"{rider} & {Allies.DragonName(d)}";
            return $"\n\n<color=#A6E1FF>Dragon ally: {who}. {Allies.PowerName(d)}: {Allies.PowerHelp(d)}. It acts by itself, or press F (right-click, gamepad Y) to make it act now.</color>";
        }

        static string StoryText(Line[] lines)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var l in lines)
            {
                if (string.IsNullOrEmpty(l.who)) sb.Append($"<i>{l.text}</i>\n\n");
                else sb.Append($"<b><color=#F2D27A>{l.who.ToUpperInvariant()}</color></b>   {l.text}\n");
            }
            return sb.ToString().TrimEnd();
        }

        string Controls()
        {
            string dragon = game.ally != null ? (game.Coop ? " + F" : "     F / Q / right-click: your dragon") : "";
            string body = game.Coop
                ? $"<b><color=#F2D27A>CONTROLS</color></b>\n{game.players[0].name}: WASD + E{dragon}      Crowley: arrows + Enter{(game.ally != null ? " + right Ctrl" : "")}"
                : $"<b><color=#F2D27A>CONTROLS</color></b>\nWASD / arrows: move     Mouse: look     Space / E / click: {Lines.PowerName(game.players[0].power)}{dragon}";
            string cost = game.level.mode == "siege" ? $"{Game.SiegePenalty:0}%" : $"{Game.Penalty:0} seconds";
            return body + $"\nGetting caught or hit costs {cost}. Gold diamonds point to what you still need.\nEsc / P: resume      M: sound      F11: fullscreen";
        }

        static string HowTo() =>
            "Eight levels in two acts: Berk around the year 900, then Soho a thousand years later. Play as Aziraphale, Crowley " +
            "or Hiccup, or two players together on one keyboard.\n\n" +
            "Each level's intro screen tells you exactly how to pass it. Finish before the clock runs out. Getting caught, " +
            $"spotted, or hit by a fireball, boulder or ice spike costs {Game.Penalty:0} seconds (or {Game.SiegePenalty:0}% in a siege). " +
            $"Snacks give +{Game.CrepeBonus:0}s. Gold diamonds point to what you still need.\n\n" +
            "ONE PLAYER:  WASD / arrows to move,  mouse to look,  Space / E / click for your power,  F / Q / right-click for your dragon\n" +
            "TWO PLAYERS:  player one  WASD + E + F      Crowley  arrows + Enter + right Ctrl      (gamepads work too: A power, Y dragon)\n\n" +
            "Aziraphale's miracle stuns everyone nearby and clears incoming strikes. Crowley's power changes: snake form, the Bentley, holy water. " +
            "Hiccup has a bola on Berk and his flaming sword later on.\n" +
            "From level 3, a rider and their dragon can come along. Pick one on the level's intro screen.\n\n" +
            "Esc / P: pause      M: sound      F11: fullscreen      Scroll: zoom";

        // ------------------------------------------------------------------ scenery
        void BuildScenery(int level, bool force = false)
        {
            if (!force && builtLevel == level && levelRoot) return;
            if (levelRoot) DestroyImmediate(levelRoot.gameObject);
            ui.ClearWorldText();
            ClearActors();
            var L = Levels.All[level];
            levelRoot = new GameObject("Level " + L.name).transform;
            World3D.Build(L, levelRoot, level * 7 + 1);
            sunBase = World3D.ApplyAtmosphere(L, sun, grade);
            BuildGoal(L);
            builtLevel = level;
            Physics.SyncTransforms();
        }

        void ShowTitleScene()
        {
            BuildScenery(0, true);
            foreach (var (id, x) in TitleLineup)
            {
                var v = CharacterVisual.Create(levelRoot, id);
                bool dragon = Allies.IsDragon(id);
                var p = World3D.W(x, 300 + Mathf.Abs(x - 636) * 0.25f + (dragon ? 40 : 0));
                v.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 180f + (636 - x) * 0.12f + (dragon ? (x < 636 ? 40f : -40f) : 0f), 0));
            }
            var c = World3D.W(636, 300);
            rig.SetFixed(c + new Vector3(-2.2f, 1.9f, -10.5f), c + new Vector3(-2.0f, 1.25f, 0));
        }

        void ShowVictory()
        {
            if (!actorsRoot) return;
            var g = World3D.W(game.level.goalPos);
            float side = 0f;
            foreach (var kv in playerVis)
            {
                kv.Value.root.SetPositionAndRotation(g + new Vector3(-0.9f + side, 0, -2.4f), Quaternion.Euler(0, 180, 0));
                kv.Value.speed = 0f;
                kv.Value.body.speed = 0f;
                kv.Value.body.SetVisible(true);
                if (kv.Value.car) kv.Value.car.SetVisible(false);
                if (kv.Value.snake) kv.Value.snake.SetVisible(false);
                side += 1.6f;
            }
            if (goalBeam) goalBeam.SetActive(true);
            Fx.Sparkles(g + Vector3.up * 1.5f, GameUI.Gold, Color.white, 80, 8f, 0.3f, 1.6f);
            rig.SetFixed(g + new Vector3(1.2f, 1.9f, -9f), g + new Vector3(-0.3f, 1.2f, -2f));
        }

        static float GoalSize(Level L) => L.goalKind == "cave" || L.goalKind == "cove" || L.goalKind == "pen" ? 5.5f : L.mode == "siege" ? 4.4f : 3.4f;

        void BuildGoal(Level L)
        {
            var gp = World3D.W(L.goalPos);
            goalRoot = Pivot(levelRoot, gp, "Goal");
            float ring = GoalSize(L);
            ringIdle = Mats.Glow(L.mode == "siege" ? new Color(1f, 0.5f, 0.3f, 0.3f) : new Color(0.6f, 0.8f, 1f, 0.18f));
            ringReady = Mats.Glow(new Color(1f, 0.85f, 0.4f, 0.45f));
            goalRing = NoShadow(Part(goalRoot, Cylinder, new Vector3(0, 0.03f, 0), new Vector3(ring, 0.01f, ring), ringIdle, name: "GoalRing")).transform;
            goalBeam = NoShadow(Part(goalRoot, Cylinder, new Vector3(0, 9f, 0), new Vector3(1.4f, 9f, 1.4f), Mats.Glow(new Color(1f, 0.85f, 0.45f, 0.14f)), name: "GoalBeam"));
            goalBeam.SetActive(false);
            goalWasReady = false;
        }

        // ------------------------------------------------------------------ actors
        void ClearActors()
        {
            if (actorsRoot) Destroy(actorsRoot.gameObject);
            actorsRoot = null;
            playerVis.Clear(); followerVis.Clear(); enemyVis.Clear(); itemVis.Clear(); strikeVis.Clear();
            seenFx.Clear(); seenText.Clear(); seenBolts.Clear();
            allyVis = riderVis = rider2Vis = null;
        }

        void StartRun()
        {
            var lv = game.level;
            BuildScenery(game.levelI);
            ui.ClearWorldText();
            ClearActors();
            actorsRoot = Pivot(levelRoot, Vector3.zero, "Actors");
            bool dark = lv.dark > 0;
            foreach (var p in game.players)
            {
                var a = MakeActor(p.anim, p.x, p.y, p.name, ColFor(p.who));
                if (p.power == "bentley") { a.car = CharacterVisual.Create(a.root, "bentley"); a.car.SetVisible(false); }
                if (p.power == "snake") { a.snake = CharacterVisual.Create(a.root, "snake"); a.snake.SetVisible(false); }
                if (dark)
                {
                    bool azi = p.who == "aziraphale";
                    a.glow = AddLight(a.root, new Vector3(0, 2.4f, 0.4f), ColFor(p.who), azi ? 11f : 10f, azi ? 4f : 3.4f);
                }
                playerVis[p] = a;
            }
            foreach (var f in game.followers)
            {
                var a = MakeActor(f.anim, f.x, f.y, f.name, GameUI.Sky);
                if (dark) a.glow = AddLight(a.root, new Vector3(0, 1.6f, 0), new Color(0.8f, 0.9f, 1f), 3.5f, 1f);
                if (f.caged) a.cage = MakeCage(a.root, a.body.Height);
                followerVis[f] = a;
            }
            if (game.ally != null)
            {
                allyVis = MakeActor(game.ally.anim, game.ally.x, game.ally.y, game.ally.name, new Color(0.65f, 0.9f, 1f));
                if (dark) allyVis.glow = AddLight(allyVis.root, new Vector3(0, 2.2f, 0), new Color(0.75f, 0.85f, 1f), 6f, 1.6f);
                if (game.ally.rider != null) riderVis = MakeActor(game.ally.rider.anim, game.ally.rider.x, game.ally.rider.y, game.ally.rider.name, new Color(0.65f, 0.9f, 1f));
                if (game.ally.rider2 != null) rider2Vis = MakeActor(game.ally.rider2.anim, game.ally.rider2.x, game.ally.rider2.y, game.ally.rider2.name, new Color(0.65f, 0.9f, 1f));
                var spell = Pivot(allyVis.root, Vector3.zero, "Spell");
                NoShadow(Part(spell, Cylinder, new Vector3(0, 0.03f, 0), new Vector3(2.4f, 0.01f, 2.4f), Mats.Glow(new Color(0.5f, 0.7f, 1f, 0.35f)), name: "Ring"));
                NoShadow(Part(spell, Cylinder, new Vector3(0, 3f, 0), new Vector3(0.8f, 3f, 0.8f), Mats.Glow(new Color(0.5f, 0.7f, 1f, 0.1f)), name: "Beam"));
                allyVis.spell = spell;
                spell.gameObject.SetActive(game.ally.spellbound);
            }
            foreach (var e in game.enemies) enemyVis[e] = MakeEnemy(e);
            lastHits = game.hits;
            lastShake = 0f;

            string dragonKey = game.ally != null ? "     F: your dragon" : "";
            if (game.Coop)
            {
                rig.SetShared(playerVis.Values.Select(a => a.root));
                ui.ShowHint($"{game.players[0].name}: WASD + E{(game.ally != null ? " + F" : "")}      Crowley: arrows + Enter{(game.ally != null ? " + right Ctrl" : "")}      Esc: pause", 9f);
            }
            else
            {
                rig.SetFollow(playerVis[game.players[0]].root, 0f);
                ui.ShowHint($"WASD / arrows: move     Mouse: look     Space / click: {Lines.PowerName(game.players[0].power)}{dragonKey}     Esc: pause", 9f);
            }
            ui.Banner(lv.name, GameUI.Gold, 2.5f);
        }

        Actor MakeActor(string id, float x, float y, string label, Color col)
        {
            var go = new GameObject(label) { layer = CameraRig.CharacterLayer };
            go.transform.SetParent(actorsRoot, false);
            var pos = World3D.W(x, y);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 180, 0));
            var a = new Actor { root = go.transform, last = pos };
            a.body = CharacterVisual.Create(go.transform, id);
            ui.AddLabel(go.transform, label, col, a.body.Height + 0.45f);
            return a;
        }

        /// <summary>An iron cage round a captured dragon; it disappears when the dragon is freed.</summary>
        static Transform MakeCage(Transform parent, float h)
        {
            var cage = Pivot(parent, Vector3.zero, "Cage");
            var iron = Mats.Lit(new Color(0.25f, 0.25f, 0.27f), 0.55f, 0.8f);
            float r = 1.5f, top = h + 0.4f;
            for (int k = 0; k < 14; k++)
            {
                float a = k / 14f * Mathf.PI * 2f;
                Part(cage, Cylinder, new Vector3(Mathf.Cos(a) * r, top * 0.5f, Mathf.Sin(a) * r), new Vector3(0.06f, top * 0.5f, 0.06f), iron, name: "Bar");
            }
            MeshPart(cage, Torus(r, 0.07f, 28, 6), new Vector3(0, top, 0), Vector3.one, iron, name: "Hoop");
            MeshPart(cage, Torus(r, 0.07f, 28, 6), new Vector3(0, 0.1f, 0), Vector3.one, iron, name: "Hoop");
            Part(cage, Sphere, new Vector3(0, top + 0.1f, 0), new Vector3(r * 2f, 0.4f, r * 2f), iron, name: "Roof");
            return cage;
        }

        Actor MakeEnemy(Enemy e)
        {
            var a = MakeActor(e.anim, e.x, e.y, e.name, e.kind == "angel" ? new Color(1f, 0.93f, 0.7f) : new Color(1f, 0.55f, 0.5f));
            if (e.big) a.root.localScale = Vector3.one * (Allies.IsDragon(e.anim) ? 1.35f : 1.1f);
            if (e.Watcher)
            {
                var go = new GameObject("Gaze");
                go.transform.SetParent(a.root, false);
                go.transform.localPosition = new Vector3(0, 0.04f, 0);
                a.cone = new Mesh { name = "GazeCone" };
                a.cone.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = a.cone;
                a.coneR = go.AddComponent<MeshRenderer>();
                a.coneR.sharedMaterial = Mats.VertexAlpha(e.kind == "angel" ? new Color(1f, 0.95f, 0.7f, 0.55f) : new Color(1f, 0.7f, 0.35f, 0.55f));
                a.coneR.shadowCastingMode = ShadowCastingMode.Off;
                a.coneR.receiveShadows = false;
            }
            return a;
        }

        static Light AddLight(Transform parent, Vector3 local, Color c, float range, float intensity)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Moves an actor to its logical position, turns it to face where it's going and sets its walk speed.</summary>
        void Place(Actor a, float x, float y, float dt, float? faceAngle = null)
        {
            var pos = World3D.W(x, y);
            var d = pos - a.last;
            float spd = dt > 0f ? d.magnitude / dt : 0f;
            a.speed = Mathf.Lerp(a.speed, Mathf.Min(spd, 20f), 1f - Mathf.Exp(-dt * 14f));
            if (!a.placed) { a.speed = 0f; a.placed = true; }
            a.root.position = pos;
            Quaternion want = a.root.rotation;
            if (faceAngle.HasValue)
                want = Quaternion.Euler(0, Mathf.Atan2(Mathf.Cos(faceAngle.Value), -Mathf.Sin(faceAngle.Value)) * Mathf.Rad2Deg, 0);
            else if (d.sqrMagnitude > 0.0004f)
                want = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
            a.root.rotation = Quaternion.RotateTowards(a.root.rotation, want, 720f * dt);
            a.last = pos;
        }

        // ------------------------------------------------------------------ mirroring the game, every frame
        void SyncWorld(float dt)
        {
            bool running = game.state == "play";
            float tdt = running ? dt : 0f;
            bool flashOn = (int)(Time.time * 12f) % 2 == 0;

            foreach (var p in game.players)
            {
                if (!playerVis.TryGetValue(p, out var a)) continue;
                if (game.state != "victory") Place(a, p.x, p.y, tdt);
                bool inCar = p.boost > 0f && a.car, inSnake = p.boost > 0f && a.snake;
                a.body.SetVisible(!inCar && !inSnake && !(p.hurt > 0f && flashOn && running));
                a.body.speed = running ? a.speed : 0f;
                a.body.stunned = p.stun > 0f;
                if (a.car) { a.car.SetVisible(inCar); a.car.speed = a.speed; }
                if (a.snake) { a.snake.SetVisible(inSnake); a.snake.speed = a.speed; }
            }

            foreach (var f in followerVis.Keys.ToList())
                if (!game.followers.Contains(f)) { Destroy(followerVis[f].root.gameObject); followerVis.Remove(f); }
            foreach (var f in game.followers)
            {
                if (!followerVis.TryGetValue(f, out var a)) continue;
                Place(a, f.x, f.y, tdt);
                a.body.speed = running ? a.speed : 0f;
                a.body.SetVisible(!(f.ghost > 0f && flashOn));
                if (a.cage && !f.caged && a.cage.gameObject.activeSelf)
                {
                    Fx.Sparkles(a.cage.position + Vector3.up, new Color(0.6f, 0.6f, 0.65f), Color.white, 30, 6f, 0.2f, 0.8f, 2f);
                    a.cage.gameObject.SetActive(false);
                }
                if (a.cage && a.cage.gameObject.activeSelf) a.cage.rotation = Quaternion.identity;
            }
            if (game.ally != null && allyVis != null)
            {
                var al = game.ally;
                Place(allyVis, al.x, al.y, tdt);
                allyVis.body.speed = running ? allyVis.speed : 0f;
                allyVis.body.stunned = false;
                if (allyVis.spell) allyVis.spell.gameObject.SetActive(al.spellbound);
                if (riderVis != null && al.rider != null)
                {
                    Place(riderVis, al.rider.x, al.rider.y, tdt);
                    riderVis.body.speed = running ? riderVis.speed : 0f;
                }
                if (rider2Vis != null && al.rider2 != null)
                {
                    Place(rider2Vis, al.rider2.x, al.rider2.y, tdt);
                    rider2Vis.body.speed = running ? rider2Vis.speed : 0f;
                }
            }
            SyncBolts();

            foreach (var e in enemyVis.Keys.ToList())
                if (!game.enemies.Contains(e))
                {
                    Fx.Puff(enemyVis[e].root.position + Vector3.up, 14, 1.2f);
                    Destroy(enemyVis[e].root.gameObject);
                    enemyVis.Remove(e);
                }
            foreach (var e in game.enemies)
            {
                if (!enemyVis.TryGetValue(e, out var a)) { a = enemyVis[e] = MakeEnemy(e); }
                Place(a, e.x, e.y, tdt, e.kind == "angel" ? e.face : (float?)null);
                a.body.speed = running ? a.speed : 0f;
                a.body.stunned = e.stun > 0f;
                a.body.SetVisible(!(e.ghost > 0f && flashOn));
                if (a.cone != null) UpdateCone(e, a);
            }

            SyncItems(dt);
            SyncStrikes(dt);
            SyncFx();
            SyncTexts();
            UpdateGoal();
            Lightning(dt);

            if (game.shake > lastShake + 1f) rig.Shake(game.shake / 8f);
            lastShake = game.shake;
            if (game.hits > lastHits) ui.Flash(new Color(0.8f, 0.05f, 0.02f), 0.35f);
            lastHits = game.hits;
            if (running) UpdateHud();
        }

        void UpdateCone(Enemy e, Actor a)
        {
            const int rays = 25;
            var lengths = new float[rays];
            float half = Enemy.ConeHalfAngle;
            for (int i = 0; i < rays; i++)
            {
                float ang = e.face - half + 2f * half * i / (rays - 1);
                float len = Enemy.ConeRange;
                for (int k = 1; k <= 16; k++)
                {
                    float r = Enemy.ConeRange * k / 16f;
                    if (game.Blocked(e.x + Mathf.Cos(ang) * r, e.y + Mathf.Sin(ang) * r, 2)) { len = r; break; }
                }
                lengths[i] = len / World3D.PX;
            }
            Fan(a.cone, lengths, half);
            bool active = e.stun <= 0f;
            a.coneR.enabled = active && game.state != "victory";
            bool sees = game.escort != null ? e.Sees(game.escort, game) : game.players.Any(p => !p.Safe && e.Sees(p, game));
            a.coneR.sharedMaterial = Mats.VertexAlpha(sees ? new Color(1f, 0.35f, 0.25f, 0.75f) : new Color(1f, 0.95f, 0.7f, 0.5f));
        }

        void SyncItems(float dt)
        {
            var live = new HashSet<Pickup>(game.pickups.Concat(game.crepes));
            foreach (var it in itemVis.Keys.ToList())
                if (!live.Contains(it)) { Destroy(itemVis[it].root.gameObject); itemVis.Remove(it); }
            foreach (var it in live)
            {
                if (!itemVis.TryGetValue(it, out var v))
                {
                    var root = Pivot(actorsRoot, World3D.W(it.x, it.y), "Pickup " + it.kind);
                    var model = World3D.Item(it.kind, root);
                    model.localScale = Vector3.one * 1.3f;
                    bool crepe = it.kind == "crepe";
                    NoShadow(Part(root, Cylinder, new Vector3(0, 6f, 0), new Vector3(0.45f, 6f, 0.45f),
                                  Mats.Glow(crepe ? new Color(1f, 0.6f, 0.7f, 0.12f) : new Color(1f, 0.82f, 0.4f, 0.16f)), name: "Beam"));
                    NoShadow(Part(root, Cylinder, new Vector3(0, 0.03f, 0), new Vector3(1.6f, 0.01f, 1.6f),
                                  Mats.Glow(crepe ? new Color(1f, 0.6f, 0.7f, 0.3f) : new Color(1f, 0.85f, 0.45f, 0.3f)), name: "Glow"));
                    if (game.level.dark > 0) AddLight(root, new Vector3(0, 1.2f, 0), crepe ? new Color(1f, 0.7f, 0.75f) : new Color(1f, 0.85f, 0.5f), 4f, 1.6f);
                    v = itemVis[it] = new Item { root = root, model = model, seed = Random.value * 10f };
                }
                v.root.gameObject.SetActive(!it.got);
                float t = Time.time;
                v.model.localPosition = new Vector3(0, 1.1f + Mathf.Sin(t * 2f + v.seed) * 0.12f, 0);
                v.model.localRotation = Quaternion.Euler(0, t * 70f + v.seed * 40f, 0);
            }
        }

        static Color StrikeColor(Strike s) => s.friendly ? new Color(0.5f, 1f, 0.4f, 0.35f)
                                              : s.kind == "bomb" ? new Color(1f, 0.3f, 0.15f, 0.35f)
                                              : s.kind == "fire" ? new Color(1f, 0.55f, 0.1f, 0.38f)
                                              : s.kind == "ice" ? new Color(0.5f, 0.8f, 1f, 0.38f)
                                              : new Color(1f, 0.95f, 0.6f, 0.35f);

        void SyncStrikes(float dt)
        {
            foreach (var s in strikeVis.Keys.ToList())
            {
                if (game.strikes.Contains(s)) continue;
                var pos = strikeVis[s].position;
                Destroy(strikeVis[s].gameObject);
                strikeVis.Remove(s);
                bool bomb = s.kind == "bomb";
                if (s.t > 0f) { Fx.Sparkles(pos + Vector3.up * 0.5f, GameUI.Gold, Color.white, 16, 3f); continue; }   // cleared by a miracle or lava
                if (s.friendly)
                {
                    Fx.Sparkles(pos + Vector3.up * 0.5f, new Color(0.6f, 1f, 0.3f), new Color(1f, 0.8f, 0.3f), 50, 8f, 0.35f, 0.7f, 1f);
                    Fx.Flash(pos + Vector3.up * 1.5f, new Color(1f, 0.8f, 0.3f), 30f, 16f, 0.5f);
                    sfx.Play("boom", 0.6f);
                    continue;
                }
                if (s.kind == "fire")
                {
                    Fx.Sparkles(pos + Vector3.up * 0.4f, new Color(1f, 0.5f, 0.1f), new Color(1f, 0.85f, 0.3f), 40, 7f, 0.35f, 0.7f, -1f);
                    Fx.Puff(pos + Vector3.up * 0.8f, 10, 1.6f);
                    Fx.Flash(pos + Vector3.up * 1.5f, new Color(1f, 0.55f, 0.2f), 28f, 16f, 0.5f);
                    NoShadow(Part(actorsRoot, Cylinder, pos + Vector3.up * 0.012f, new Vector3(2.6f, 0.004f, 2.6f), Mats.Lit(C(30, 24, 20), 0.05f), name: "Scorch"));
                    sfx.Play("boom", 0.5f);
                    continue;
                }
                if (s.kind == "ice")
                {
                    Fx.Sparkles(pos + Vector3.up * 0.4f, new Color(0.7f, 0.9f, 1f), Color.white, 40, 6f, 0.3f, 0.9f, 1.5f);
                    var spike = Pivot(actorsRoot, pos, "IceSpike");
                    var ice = Mats.Emissive(new Color(0.75f, 0.9f, 1f), new Color(0.3f, 0.5f, 0.8f), 0.95f);
                    for (int k = 0; k < 5; k++)
                        MeshPart(spike, Loft(new[] { new Ring(0f, 0.3f, 0.3f), new Ring(1.8f + k * 0.3f, 0.02f, 0.02f) }, 6), Vector3.zero, Vector3.one, ice,
                                 new Vector3(Random.Range(-25f, 25f), k * 72f, Random.Range(-25f, 25f)), "Shard");
                    spike.gameObject.AddComponent<Melt>();
                    continue;
                }
                if (bomb)
                {
                    Fx.Sparkles(pos + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.2f), new Color(1f, 0.9f, 0.5f), 40, 9f, 0.35f, 0.8f, 1.5f);
                    Fx.Puff(pos + Vector3.up * 0.8f, 18, 2.2f);
                    Fx.Flash(pos + Vector3.up * 1.5f, new Color(1f, 0.6f, 0.25f), 30f, 18f, 0.6f);
                    NoShadow(Part(actorsRoot, Cylinder, pos + Vector3.up * 0.012f, new Vector3(3.2f, 0.004f, 3.2f), Mats.Lit(C(26, 24, 22), 0.05f), name: "Crater"));
                    sfx.Play("boom", 0.8f);
                }
                else
                {
                    Bolt.Strike(pos);
                    Fx.Flash(pos + Vector3.up * 3f, new Color(0.8f, 0.85f, 1f), 40f, 30f, 0.4f);
                    flashT = 0.45f;
                    sfx.Play("thunder", 0.7f);
                }
            }
            foreach (var s in game.strikes)
            {
                if (!strikeVis.TryGetValue(s, out var tr))
                {
                    tr = Pivot(actorsRoot, World3D.W(s.x, s.y), "Strike");
                    var col = StrikeColor(s);
                    NoShadow(Part(tr, Cylinder, new Vector3(0, 0.04f, 0), new Vector3(1, 0.01f, 1), Mats.Glow(col), name: "Warning"));
                    NoShadow(Part(tr, Cylinder, new Vector3(0, 0.05f, 0), new Vector3(1, 0.012f, 1), Mats.Glow(col * 1.6f), name: "Closing"));
                    if (s.kind == "lightning" || s.kind == null)
                        NoShadow(Part(tr, Cylinder, new Vector3(0, 15f, 0), new Vector3(0.6f, 15f, 0.6f), Mats.Glow(new Color(0.7f, 0.8f, 1f, 0.06f)), name: "Charge"));
                    else if (s.friendly)
                        NoShadow(Part(tr, Sphere, new Vector3(0, 1f, 0), new Vector3(s.r / World3D.PX * 1.8f, 2f, s.r / World3D.PX * 1.8f), Mats.Glow(new Color(0.5f, 0.9f, 0.3f, 0.18f)), name: "Gas"));
                    strikeVis[s] = tr;
                }
                float r = s.r / World3D.PX * 2f;
                float k = Mathf.Clamp01(s.t / Mathf.Max(0.01f, s.max));
                tr.GetChild(0).localScale = new Vector3(r, 0.01f, r) * (1f + Mathf.Sin(Time.time * 18f) * 0.03f);
                tr.GetChild(1).localScale = new Vector3(r * k + 0.1f, 0.012f, r * k + 0.1f);
            }
        }

        /// <summary>Draws each new plasma blast as a crackling beam from the dragon to its target.</summary>
        void SyncBolts()
        {
            var now = new HashSet<Bolt2D>(game.bolts);
            foreach (var b in game.bolts)
                if (!seenBolts.Contains(b))
                    Beam.Fire(World3D.W(b.x0, b.y0) + Vector3.up * 1.2f, World3D.W(b.x1, b.y1) + Vector3.up * 1.0f, new Color(0.5f, 0.65f, 1f));
            seenBolts = now;
        }

        void Lightning(float dt)
        {
            if (flashT <= 0f) return;
            flashT -= dt;
            float k = flashT > 0.3f ? 1f : flashT > 0.2f ? 0.2f : flashT > 0.1f ? 0.8f : 0f;
            sun.intensity = sunBase + k * 3f;
            if (flashT <= 0f) sun.intensity = sunBase;
        }

        void SyncFx()
        {
            var now = new HashSet<Particle>(game.fx);
            var bursts = new Dictionary<(string, int, int), (int n, float x, float y)>();
            foreach (var p in game.fx)
            {
                if (seenFx.Contains(p)) continue;
                if (p.kind == "smoke" && game.players.Any(pl => pl.boost > 0 && U.Hypot(pl.x - p.x, pl.y - p.y) < 70)) continue;   // exhaust: the car makes its own
                var key = (p.kind, (int)(p.x / 64), (int)(p.y / 64));
                bursts.TryGetValue(key, out var b);
                bursts[key] = (b.n + 1, p.x, p.y);
            }
            seenFx = now;
            foreach (var kv in bursts)
            {
                var (kind, _, _) = kv.Key;
                var (n, x, y) = kv.Value;
                var pos = World3D.W(x, y);
                switch (kind)
                {
                    case "sparkle": Fx.Sparkles(pos + Vector3.up * 1.2f, GameUI.Gold, Color.white, Mathf.Clamp(n * 2, 10, 80), 4.5f); break;
                    case "ring":
                        Fx.Ring(pos, new Color(1f, 0.9f, 0.55f), Game.Aura / World3D.PX, 0.7f);
                        Fx.Flash(pos + Vector3.up * 2f, new Color(1f, 0.9f, 0.6f), 14f, 18f, 0.8f);
                        break;
                    case "splash":
                        Fx.Sparkles(pos + Vector3.up * 1.2f, new Color(0.6f, 0.85f, 1f), Color.white, Mathf.Clamp(n * 2, 10, 80), 7f, 0.22f, 0.9f, 1f);
                        if (n >= 20) Fx.Ring(pos, new Color(0.6f, 0.85f, 1f), Game.Aura / World3D.PX, 0.7f);
                        break;
                    case "smoke": Fx.Puff(pos + Vector3.up * 0.9f, Mathf.Clamp(n * 3, 6, 20), 1.1f); break;
                    case "debris": Fx.Sparkles(pos + Vector3.up * 0.5f, new Color(0.45f, 0.35f, 0.3f), new Color(0.7f, 0.5f, 0.3f), n * 2, 6f, 0.2f, 0.8f, 2f); break;
                    case "fire": Fx.Sparkles(pos + Vector3.up * 0.8f, new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.3f), Mathf.Clamp(n * 3, 12, 90), 6f, 0.35f, 0.7f, -1.5f); break;
                    case "plasma":
                        Fx.Sparkles(pos + Vector3.up * 1.1f, new Color(0.4f, 0.6f, 1f), new Color(0.85f, 0.75f, 1f), Mathf.Clamp(n * 3, 20, 90), 7f, 0.3f, 0.6f);
                        Fx.Flash(pos + Vector3.up * 1.5f, new Color(0.5f, 0.6f, 1f), 22f, 14f, 0.4f);
                        break;
                    case "spines": Fx.Sparkles(pos + Vector3.up * 1.2f, new Color(1f, 0.95f, 0.8f), new Color(0.9f, 0.4f, 0.5f), Mathf.Clamp(n * 3, 20, 80), 10f, 0.15f, 0.5f); break;
                    case "lava": Fx.Sparkles(pos + Vector3.up * 0.6f, new Color(1f, 0.4f, 0.05f), new Color(1f, 0.75f, 0.2f), Mathf.Clamp(n * 3, 12, 60), 5f, 0.3f, 0.8f, 2f); break;
                    case "ice": Fx.Sparkles(pos + Vector3.up * 0.8f, new Color(0.7f, 0.9f, 1f), Color.white, Mathf.Clamp(n * 2, 10, 60), 5f, 0.25f, 0.8f, 1f); break;
                    case "net": Fx.Ring(pos, new Color(0.9f, 0.85f, 0.7f), 1.2f, 0.4f); break;
                }
            }
        }

        void SyncTexts()
        {
            var now = new HashSet<FloatText>(game.texts);
            foreach (var t in game.texts)
                if (!seenText.Contains(t))
                    ui.Float(World3D.W(t.x, t.y + 100) + Vector3.up * 2.4f, t.msg, (Color)t.color, t.life);
            seenText = now;
        }

        void UpdateGoal()
        {
            if (!goalRing) return;
            bool siege = game.level.mode == "siege";
            bool ready = !siege && game.Ready();
            if (ready != goalWasReady)
            {
                goalWasReady = ready;
                goalBeam.SetActive(ready);
                goalRing.GetComponent<Renderer>().sharedMaterial = ready ? ringReady : ringIdle;
            }
            float baseR = GoalSize(game.level);
            float r = baseR * (1f + Mathf.Sin(Time.time * (ready ? 4f : 2.5f)) * 0.06f);
            if (siege) r = baseR * (0.4f + 0.6f * Mathf.Clamp01(game.siegeHp / game.level.siegeHp));
            goalRing.localScale = new Vector3(r, 0.01f, r);
        }

        void UpdateHud()
        {
            var lv = game.level;
            int secs = Mathf.Max(0, Mathf.CeilToInt(game.clockLeft));
            string clock = (lv.mode == "siege" ? "Hold on: " : "Time left: ") + $"{secs / 60}:{secs % 60:00}";
            var (done, total) = game.Progress();
            string items;
            var got = new List<bool>();
            float siege = -1f;
            if (lv.mode == "siege")
            {
                siege = game.siegeHp / lv.siegeHp;
                items = $"{Game.Cap(lv.goalLabel)} {Mathf.Max(0, (int)game.siegeHp)}%     Seen off: {game.demonsBanished}";
            }
            else
            {
                for (int i = 0; i < total; i++) got.Add(i < done);
                items = lv.mode == "rescue" ? $"{lv.itemName}s safe  {done} / {total}" : $"{lv.itemName}s  {done} / {total}";
            }
            ui.SetHud($"Level {game.levelI + 1}: {lv.name}", clock, lv.mode != "siege" && game.clockLeft < 20f, items, got, game.score, siege);

            var bars = new List<(string, float, Color)>();
            foreach (var p in game.players)
                bars.Add(($"{p.name}: {Lines.PowerName(p.power)}", p.cd <= 0f ? 1f : 1f - p.cd / p.maxCd,
                          p.who == "aziraphale" ? new Color(0.95f, 0.83f, 0.42f) : p.who == "hiccup" ? new Color(0.45f, 0.65f, 0.95f) : new Color(0.88f, 0.33f, 0.25f)));
            if (game.ally != null)
                bars.Add((game.ally.spellbound ? $"{game.ally.name}: spellbound" : $"{game.ally.name}: {Allies.PowerName(game.ally.dragon)}",
                          game.ally.spellbound ? 0f : game.ally.cd <= 0f ? 1f : 1f - game.ally.cd / game.ally.maxCd, new Color(0.55f, 0.85f, 1f)));
            ui.SetBars(bars);

            var marks = new List<(Vector3, Color)>();
            foreach (var it in game.pickups) if (!it.got) marks.Add((World3D.W(it.x, it.y) + Vector3.up * 2.4f, GameUI.Gold));
            foreach (var c in game.crepes) if (!c.got) marks.Add((World3D.W(c.x, c.y) + Vector3.up * 1.8f, new Color(1f, 0.6f, 0.7f)));
            if (lv.mode == "rescue")
                foreach (var f in game.followers) if (f.leader == null) marks.Add((World3D.W(f.x, f.y) + Vector3.up * 2f, GameUI.Gold));
            bool showGoal = lv.mode == "siege" || game.Ready() || (lv.mode == "rescue" && game.followers.Any(f => f.leader != null));
            if (showGoal) marks.Add((World3D.W(lv.goalPos) + Vector3.up * 3f, GameUI.Sky));
            ui.SetMarkers(marks);
        }
    }

    /// <summary>Holds an object for a moment, then shrinks it away (ice spikes).</summary>
    public class Melt : MonoBehaviour
    {
        float life = 1.6f;

        void Update()
        {
            life -= Time.deltaTime;
            if (life < 0.5f) transform.localScale = Vector3.one * Mathf.Clamp01(life / 0.5f);
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>A short, bright beam from one point to another that fades out (a dragon's plasma blast).</summary>
    public class Beam : MonoBehaviour
    {
        LineRenderer lr;
        Color col;
        float life = 0.3f;

        public static void Fire(Vector3 from, Vector3 to, Color c)
        {
            var go = new GameObject("Beam");
            var b = go.AddComponent<Beam>();
            b.col = c;
            b.lr = go.AddComponent<LineRenderer>();
            b.lr.useWorldSpace = true;
            b.lr.sharedMaterial = Mats.LineAdd;
            b.lr.shadowCastingMode = ShadowCastingMode.Off;
            b.lr.widthMultiplier = 0.45f;
            const int n = 8;
            b.lr.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)(n - 1));
                if (i > 0 && i < n - 1) p += Random.insideUnitSphere * 0.15f;
                b.lr.SetPosition(i, p);
            }
            b.lr.startColor = b.lr.endColor = c;
        }

        void Update()
        {
            life -= Time.deltaTime;
            var c = new Color(col.r, col.g, col.b, Mathf.Clamp01(life / 0.3f));
            lr.startColor = lr.endColor = c;
            lr.widthMultiplier = 0.45f * Mathf.Clamp01(life / 0.3f + 0.2f);
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>A jagged lightning bolt from the sky that flickers and fades.</summary>
    public class Bolt : MonoBehaviour
    {
        LineRenderer lr;
        float life = 0.35f;

        public static void Strike(Vector3 ground)
        {
            var go = new GameObject("Bolt");
            go.transform.position = ground;
            var b = go.AddComponent<Bolt>();
            b.lr = go.AddComponent<LineRenderer>();
            b.lr.useWorldSpace = true;
            b.lr.sharedMaterial = Mats.LineAdd;
            b.lr.shadowCastingMode = ShadowCastingMode.Off;
            b.lr.widthMultiplier = 0.35f;
            const int n = 14;
            b.lr.positionCount = n;
            var top = ground + new Vector3(Random.Range(-4f, 4f), 32f, Random.Range(2f, 8f));
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)(n - 1);
                var p = Vector3.Lerp(top, ground, k);
                if (i > 0 && i < n - 1) p += new Vector3(Random.Range(-1.2f, 1.2f), 0, Random.Range(-1.2f, 1.2f));
                b.lr.SetPosition(i, p);
            }
            b.lr.startColor = b.lr.endColor = new Color(0.85f, 0.9f, 1f, 1f);
        }

        void Update()
        {
            life -= Time.deltaTime;
            float a = life > 0.2f ? 1f : (int)(life * 40f) % 2 == 0 ? 0.9f : 0.2f;
            var c = new Color(0.85f, 0.9f, 1f, a * Mathf.Clamp01(life / 0.35f + 0.3f));
            lr.startColor = lr.endColor = c;
            lr.widthMultiplier = 0.35f * Mathf.Clamp01(life / 0.35f + 0.4f);
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
