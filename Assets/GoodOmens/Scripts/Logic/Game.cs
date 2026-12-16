using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GoodOmens
{
    [Serializable]
    public class SaveData
    {
        public int best;
    }

    public class MenuEntry
    {
        public string label;
        public Action action;

        public MenuEntry(string label, Action action)
        {
            this.label = label; this.action = action;
        }
    }

    /// <summary>
    /// The whole game's rules and state, with no drawing in it. GameView draws it and feeds it input;
    /// the smoke test drives it directly.
    /// </summary>
    public class Game
    {
        public const float W = 1280, H = 720, HudH = 58, TopY = HudH + 84;   // highest a character's feet can go
        public const float Scale = 0.62f, PlayerSpeed = 200, BoostSpeed = 420, Penalty = 8, CrepeBonus = 8, Aura = 220;

        // ---------------- hooks set by whoever runs the game
        public Func<KeyCode, bool> KeyHeld = _ => false;
        /// <summary>Optional: a movement vector per player in screen space (x right, y down), overriding KeyHeld.</summary>
        public Func<Player, Vector2> MoveInput;
        public Action<string> PlaySound = _ => { };
        public Action OnQuit = () => { };
        public string savePath;

        // ---------------- state
        public string state, mode = "solo_azi", why = "";
        public Line[] story = new Line[0];
        public string storyTitle = "";
        public List<MenuEntry> menu = new List<MenuEntry>();
        public int menuI, levelI, score, hits, saved, spawned, demonsBanished;
        public Level level = Levels.All[0];
        public bool running = true, newBest, muted;
        public float t, dt = 1 / 60f, levelT, clockLeft, siegeHp, spawnTimer, strikeTimer, crepeTimer, spotCd, shake, nag;
        public SaveData save;
        public List<(string label, int pts)> breakdown = new List<(string, int)>();

        public List<Obstacle> obstacles = new List<Obstacle>();
        public List<Box> solid = new List<Box>();
        public List<Obstacle> lamps = new List<Obstacle>();
        public List<Particle> fx = new List<Particle>();
        public List<FloatText> texts = new List<FloatText>();
        public List<Strike> strikes = new List<Strike>();
        public List<Pickup> crepes = new List<Pickup>();
        public List<Pickup> pickups = new List<Pickup>();
        public List<Player> players = new List<Player>();
        public List<Enemy> enemies = new List<Enemy>();
        public List<Follower> followers = new List<Follower>();
        public List<Bolt2D> bolts = new List<Bolt2D>();
        public Follower escort;
        public Ally ally;
        public bool allyFrenzy;
        public string allyChoice;
        public Dictionary<Player, List<Follower>> chains = new Dictionary<Player, List<Follower>>();

        public Game(string savePath = null)
        {
            this.savePath = savePath ?? Path.Combine(Application.persistentDataPath, "save.json");
            save = LoadSave();
            ToTitle();
        }

        public static readonly string[] Modes = { "solo_azi", "solo_crowley", "solo_hiccup", "coop", "coop_hiccup" };

        public static string ModeName(string m) => m switch
        {
            "solo_azi" => "Aziraphale", "solo_crowley" => "Crowley", "solo_hiccup" => "Hiccup",
            "coop" => "Aziraphale & Crowley (two players)", _ => "Hiccup & Crowley (two players)",
        };

        public bool Coop => mode == "coop" || mode == "coop_hiccup";

        /// <summary>The snack that turns up for a time bonus: roast fish on Berk, crepes in Soho.</summary>
        public string SnackKind => level.era == "berk" ? "fishsnack" : "crepe";

        public void Play(string name)
        {
            if (!muted) PlaySound(name);
        }

        // ---------------- save file
        SaveData LoadSave()
        {
            try
            {
                if (File.Exists(savePath)) return JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath)) ?? new SaveData();
            }
            catch (Exception) { }
            return new SaveData();
        }

        void WriteSave()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath));
                File.WriteAllText(savePath, JsonUtility.ToJson(save));
            }
            catch (Exception) { }
        }

        // ---------------- states
        void SetMenu(string newState, params MenuEntry[] items)
        {
            state = newState;
            menu = items.ToList();
            menuI = 0;
        }

        public void ToTitle() => SetMenu("title",
            new MenuEntry("Play as Aziraphale", () => NewGame("solo_azi")),
            new MenuEntry("Play as Crowley", () => NewGame("solo_crowley")),
            new MenuEntry("Play as Hiccup", () => NewGame("solo_hiccup")),
            new MenuEntry("Two players: Aziraphale & Crowley", () => NewGame("coop")),
            new MenuEntry("Two players: Hiccup & Crowley", () => NewGame("coop_hiccup")),
            new MenuEntry("Choose level", ToLevels),
            new MenuEntry("How to play", ToHowTo),
            new MenuEntry("Quit", Quit));

        public void ToLevels()
        {
            var items = new List<MenuEntry>();
            for (int i = 0; i < Levels.All.Count; i++)
            {
                int li = i;
                items.Add(new MenuEntry($"{i + 1}. {Levels.All[i].name}", () => NewGame(mode, li)));
            }
            items.Add(new MenuEntry("Playing as: " + ModeName(mode) + "   (change)", CycleMode));
            items.Add(new MenuEntry("Back", ToTitle));
            SetMenu("levels", items.ToArray());
        }

        void CycleMode()
        {
            mode = Modes[(System.Array.IndexOf(Modes, mode) + 1) % Modes.Length];
            int i = menuI;
            ToLevels();
            menuI = i;
        }

        void ToHowTo() => SetMenu("howto", new MenuEntry("Back", ToTitle));

        void Quit()
        {
            running = false;
            OnQuit();
        }

        public void NewGame(string newMode, int lvl = 0)
        {
            mode = newMode;
            score = 0;
            levelI = lvl;
            ToStory();
        }

        /// <summary>The story scene before a level (the banter), then its intro.</summary>
        void ToStory()
        {
            level = Levels.All[levelI];
            allyChoice = null;
            if (level.banter.Length == 0) { ToIntro(); return; }
            story = level.banter;
            storyTitle = levelI == 0 ? "Act One: Berk" : levelI == 4 ? "Act Two: Soho" : "Meanwhile...";
            SetMenu("story", new MenuEntry("Continue", ToIntro));
        }

        /// <summary>Dragon allies on offer this level. (If you play Hiccup, Toothless comes without a second Hiccup.)</summary>
        public List<string> AllyOptions()
        {
            return level.allies.ToList();
        }

        void ToIntro()
        {
            level = Levels.All[levelI];
            var opts = AllyOptions();
            if (allyChoice == null || !opts.Contains(allyChoice)) allyChoice = opts.FirstOrDefault();
            var items = new List<MenuEntry> { new MenuEntry("Begin", StartLevel) };
            if (opts.Count > 1)
                items.Add(new MenuEntry($"Dragon ally: {Allies.RiderName(allyChoice)} & {Allies.DragonName(allyChoice)}   (change)", CycleAlly));
            items.Add(new MenuEntry("Back to title", ToTitle));
            SetMenu("intro", items.ToArray());
        }

        void CycleAlly()
        {
            var opts = AllyOptions();
            allyChoice = opts[(opts.IndexOf(allyChoice) + 1) % opts.Count];
            ToIntro();
            menuI = 1;
        }

        public void StartLevel()
        {
            var lv = level = Levels.All[levelI];
            obstacles = lv.obstacles;
            solid = obstacles.Where(o => o.rect.HasValue).Select(o => o.rect.Value).ToList();
            lamps = obstacles.Where(o => o.light > 0).ToList();
            fx = new List<Particle>();
            texts = new List<FloatText>();
            strikes = new List<Strike>();
            crepes = new List<Pickup>();
            pickups = new List<Pickup>();
            followers = new List<Follower>();
            bolts = new List<Bolt2D>();
            var sp = lv.spawn;
            switch (mode)
            {
                case "coop":
                    players = new List<Player> { new Player("aziraphale", sp[0], Controls.P1, this), new Player("crowley", sp[1], Controls.P2, this) };
                    break;
                case "coop_hiccup":
                    players = new List<Player> { new Player("hiccup", sp[0], Controls.P1, this), new Player("crowley", sp[1], Controls.P2, this) };
                    break;
                default:
                    string who = mode == "solo_azi" ? "aziraphale" : mode == "solo_hiccup" ? "hiccup" : "crowley";
                    players = new List<Player> { new Player(who, sp[0], Controls.Solo, this) };
                    break;
            }
            enemies = lv.enemies.Select(e => new Enemy(e)).ToList();
            escort = null;
            if (lv.mode == "escort")
            {
                escort = new Follower(lv.escortName, lv.escortId, lv.escortPos) { leader = players[0] };
                followers.Add(escort);
            }
            foreach (var kind in lv.items)
            {
                var p = FreeSpot();
                pickups.Add(new Pickup { kind = kind, x = p.x, y = p.y });
            }
            for (int i = 0; i < lv.rescue.Length; i++)
            {
                var f = new Follower(lv.rescueNames[i], lv.rescue[i], FreeSpot(), !lv.caged) { caged = lv.caged };
                followers.Add(f);
            }
            ally = null;
            allyFrenzy = false;
            if (allyChoice != null && lv.allies.Contains(allyChoice))
            {
                var at = new Vector2(players[0].x + 60, players[0].y - 30);
                ally = new Ally(allyChoice, at) { leader = players[0], spellbound = lv.allyFreeAt > 0 };
                bool hiccupPlays = players.Any(p => p.who == "hiccup");
                string rider = Allies.Rider(allyChoice);
                if (allyChoice == "barfbelch")
                {
                    // two heads, two riders: Tuffnut and Ruffnut both come along
                    ally.rider = new Follower("Tuffnut", "tuffnut", at + new Vector2(-40, 20)) { leader = ally, gap = 46 };
                    ally.rider2 = new Follower("Ruffnut", "ruffnut", at + new Vector2(-70, 30)) { leader = ally.rider, gap = 40 };
                }
                else if (!(hiccupPlays && rider == "hiccup"))
                    ally.rider = new Follower(Allies.RiderName(allyChoice), rider, at + new Vector2(-40, 20)) { leader = ally, gap = 46 };
            }
            chains = players.ToDictionary(p => p, p => new List<Follower>());
            saved = 0;
            if (lv.mode == "rescue" && lv.caged) foreach (var f in followers) f.home = new Vector2(f.x, f.y);
            siegeHp = lv.siegeHp;
            spawnTimer = 1.5f;
            spawned = 0;
            demonsBanished = 0;
            strikeTimer = 2f;
            crepeTimer = 9f;
            clockLeft = lv.time;
            hits = 0;
            spotCd = shake = nag = levelT = 0;
            state = "play";
            menu = new List<MenuEntry>();
        }

        public Vector2 FreeSpot()
        {
            var avoid = players.Select(p => new Vector2(p.x, p.y)).ToList();
            avoid.Add(level.goalPos);
            avoid.AddRange(pickups.Concat(crepes).Select(c => new Vector2(c.x, c.y)));
            avoid.AddRange(followers.Select(f => new Vector2(f.x, f.y)));
            for (int i = 0; i < 500; i++)
            {
                float x = U.Uniform(60, W - 60), y = U.Uniform(TopY + 10, H - 40);
                if (Blocked(x, y, 34) || Hidden(x, y)) continue;
                if (avoid.All(a => U.Hypot(x - a.x, y - a.y) > 130)) return new Vector2(x, y);
            }
            return new Vector2(W / 2, H - 80);
        }

        /// <summary>True if a building would hide something standing at (x, y).</summary>
        bool Hidden(float x, float y) =>
            obstacles.Any(o => o.IsBuilding && o.x - 30 < x && x < o.x + o.w + 30 && y < o.y + 10);

        public (int done, int total) Progress()
        {
            if (level.mode == "rescue") return (saved, level.rescue.Length);
            if (level.mode == "siege") return (0, 0);
            return (pickups.Count(p => p.got), pickups.Count);
        }

        public bool Ready()
        {
            var (done, total) = Progress();
            return done == total;
        }

        public float Rage() => 1 + (1 - clockLeft / level.time) * 0.45f;

        void LevelClear()
        {
            Play("clear");
            var lv = level;
            int secs = Mathf.Max(0, (int)clockLeft);
            breakdown = new List<(string, int)>();
            if (lv.mode == "siege")
            {
                int hp = Mathf.Max(0, (int)siegeHp);
                breakdown.Add(($"{Cap(lv.goalLabel)} standing at {hp}% x15", hp * 15));
                breakdown.Add(($"Attackers seen off: {demonsBanished} x50", demonsBanished * 50));
            }
            else
            {
                int done = Progress().done;
                breakdown.Add(($"{lv.itemName}s x{done}", done * 100));
                breakdown.Add(($"Time left {secs}s x10", secs * 10));
            }
            breakdown.Add(hits == 0 ? ("Not a scratch!", 500) : ($"Times caught: {hits}", 0));
            score += breakdown.Sum(b => b.pts);
            if (levelI == Levels.All.Count - 1)
            {
                RecordBest();
                SetMenu("clear", new MenuEntry("Continue", ToEpilogue));
            }
            else
            {
                SetMenu("clear", new MenuEntry("Next level", NextLevel), new MenuEntry("Back to title", ToTitle));
            }
        }

        void ToEpilogue()
        {
            story = Levels.Epilogue;
            storyTitle = "Epilogue";
            SetMenu("story", new MenuEntry("Continue", ToVictory));
        }

        void ToVictory() => SetMenu("victory", new MenuEntry("Back to title", ToTitle));

        public static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        void NextLevel()
        {
            levelI++;
            ToStory();
        }

        void GameOver(string reason)
        {
            Play("lose");
            why = reason;
            SetMenu("over", new MenuEntry("Try this level again", StartLevel), new MenuEntry("Back to title", ToTitle));
            RecordBest();
        }

        void RecordBest()
        {
            newBest = score > save.best;
            if (newBest)
            {
                save.best = score;
                WriteSave();
            }
        }

        void Pause() => SetMenu("paused", new MenuEntry("Resume", Resume), new MenuEntry("Restart level", StartLevel),
                                new MenuEntry("Quit to title", ToTitle));

        void Resume()
        {
            state = "play";
            menu = new List<MenuEntry>();
        }

        // ---------------- helpers used by characters
        public bool Blocked(float x, float y, float r)
        {
            foreach (var b in solid)
                if (U.CircleHitsRect(x, y, r, b)) return true;
            return false;
        }

        public void Move(Mob e, float dx, float dy, bool ghost = false)
        {
            float nx = U.Clamp(e.x + dx, e.r + 4, W - e.r - 4);
            if (ghost || !Blocked(nx, e.y, e.r)) e.x = nx;
            float ny = U.Clamp(e.y + dy, TopY, H - e.r - 4);
            if (ghost || !Blocked(e.x, ny, e.r)) e.y = ny;
        }

        public void Say(Mob who, string msg, Color32 color) =>
            texts.Add(new FloatText { x = who.x, y = who.y - 100, msg = msg, color = color, life = 1.8f });

        public void Banner(string msg, Vector2 pos, Color32 color, float life = 2f) =>
            texts.Add(new FloatText { x = pos.x, y = pos.y, msg = msg, color = color, life = life });

        public void Burst(float x, float y, string kind, int n)
        {
            for (int i = 0; i < n; i++) fx.Add(new Particle(kind, x, y));
        }

        void Penalise(Player p, string reason)
        {
            p.stun = 1.2f;
            p.hurt = 2.5f;
            hits++;
            shake = 8;
            Play("hit");
            if (level.mode == "siege")
            {
                siegeHp -= SiegePenalty;
                Say(p, $"-{SiegePenalty:0}%  {reason}", U.C(255, 120, 110));
            }
            else
            {
                clockLeft -= Penalty;
                Say(p, $"-{Penalty}s  {reason}", U.C(255, 120, 110));
            }
        }

        public const float SiegePenalty = 6f;
        public const int MaxMinions = 6;

        /// <summary>Sends an enemy packing for good (holy water, Hookfang's fire, Toothless's plasma on a minion).</summary>
        public void Banish(Enemy e)
        {
            if (!enemies.Contains(e)) return;
            Burst(e.x, e.y - 30, "smoke", 6);
            enemies.Remove(e);
            demonsBanished++;
        }

        /// <summary>Shoves an enemy straight away from something.</summary>
        public void Knock(Enemy e, Mob from, float dist)
        {
            float a = Mathf.Atan2(e.y - from.y, e.x - from.x);
            for (int i = 0; i < 10; i++)
                Move(e, Mathf.Cos(a) * dist / 10 / e.heft, Mathf.Sin(a) * dist / 10 / e.heft, true);
        }

        /// <summary>The command key: the ally uses its power now, if it can.</summary>
        public void CommandAlly()
        {
            if (state != "play") return;
            if (ally == null)
            {
                Play("nope");
                return;
            }
            if (ally.spellbound)
            {
                Play("nope");
                Say(ally, "(won't listen: the alpha call has him)", U.C(170, 200, 255));
                return;
            }
            if (!ally.Ready)
            {
                Play("nope");
                return;
            }
            ally.Act(this, true);
        }

        public void Unlink(Follower f)
        {
            foreach (var kv in chains)
            {
                var chain = kv.Value;
                int i = chain.IndexOf(f);
                if (i < 0) continue;
                chain.RemoveAt(i);
                if (i < chain.Count)   // close the gap in the line
                    chain[i].leader = i > 0 ? chain[i - 1] : (Mob)kv.Key;
            }
            f.leader = null;
        }

        // ---------------- input
        static readonly KeyCode[] MenuUp = { KeyCode.UpArrow, KeyCode.W };
        static readonly KeyCode[] MenuDown = { KeyCode.DownArrow, KeyCode.S };
        static readonly KeyCode[] MenuGo = { KeyCode.Return, KeyCode.Space, KeyCode.KeypadEnter };

        /// <summary>A key was pressed this frame.</summary>
        public void Handle(KeyCode key)
        {
            if (key == KeyCode.M)
            {
                muted = !muted;
            }
            else if (state == "play")
            {
                if (key == KeyCode.Escape || key == KeyCode.P) Pause();
                foreach (var p in players)
                {
                    if (p.controls.ability.Contains(key)) p.UseAbility(this);
                    if (p.controls.command.Contains(key)) CommandAlly();
                }
            }
            else if (menu.Count > 0)
            {
                if (MenuUp.Contains(key))
                {
                    menuI = (menuI - 1 + menu.Count) % menu.Count;
                    Play("select");
                }
                else if (MenuDown.Contains(key))
                {
                    menuI = (menuI + 1) % menu.Count;
                    Play("select");
                }
                else if (MenuGo.Contains(key))
                {
                    menu[menuI].action();
                }
                else if (key == KeyCode.Escape)
                {
                    if (state == "paused") Resume();
                    else if (state != "title") ToTitle();
                }
            }
        }

        public void Click(int index)
        {
            if (index >= 0 && index < menu.Count) menu[index].action();
        }

        // ---------------- the loop
        public void Update(float frameDt)
        {
            t += frameDt;
            dt = frameDt;
            if (state != "play") return;
            var lv = level;
            levelT += dt;
            float before = clockLeft;
            clockLeft -= dt;
            if (clockLeft <= 10 && (int)before != (int)clockLeft && lv.mode != "siege") Play("tick");
            if (clockLeft <= 0)
            {
                clockLeft = 0;
                if (lv.mode == "siege") LevelClear();
                else GameOver("Out of time. " + lv.lose);
                return;
            }
            if (lv.mode == "siege" && siegeHp <= 0)
            {
                GameOver(lv.lose);
                return;
            }
            if (ally != null && ally.spellbound && lv.allyFreeAt > 0 && clockLeft <= lv.allyFreeAt)
            {
                ally.spellbound = false;
                allyFrenzy = true;
                ally.cd = 0;
                Play("roar");
                shake = 10;
                Burst(ally.x, ally.y - 30, "ring", 1);
                Burst(ally.x, ally.y - 30, "plasma", 30);
                Banner($"{ally.name} breaks free! Faster than ever!", new Vector2(ally.x, ally.y - 140), U.C(160, 220, 255), 3f);
            }
            shake = Mathf.Max(0, shake - dt * 20);
            nag -= dt;
            spotCd -= dt;

            foreach (var p in players) p.Update(dt, this);
            foreach (var f in followers) f.Update(dt, this);
            if (ally != null)
            {
                ally.leader = players[0];
                ally.Update(dt, this);
                ally.rider?.Update(dt, this);
                ally.rider2?.Update(dt, this);
            }
            foreach (var b in bolts) b.life -= dt;
            bolts.RemoveAll(b => b.life <= 0);
            foreach (var e in enemies.ToList()) e.Update(dt, this);
            UpdateContacts();
            if (state != "play") return;
            UpdateMode(dt);
            if (state != "play") return;
            UpdateStrikes(dt);
            UpdateCrepes(dt);
            foreach (var f in fx) f.Update(dt);
            fx.RemoveAll(f => f.life <= 0);
            foreach (var tx in texts)
            {
                tx.life -= dt;
                tx.y -= 26 * dt;
            }
            texts.RemoveAll(tx => tx.life <= 0);
        }

        public void UpdateContacts()
        {
            var lv = level;
            foreach (var e in enemies.ToList())
            {
                if (e.stun > 0) continue;
                if (e.Watcher)
                {
                    if (spotCd > 0) continue;
                    if (lv.mode == "escort")
                    {
                        if (e.Sees(escort, this) || U.Dist(e, escort) < 30)
                        {
                            spotCd = 3f;
                            clockLeft -= Penalty;
                            hits++;
                            Play("spotted");
                            Banner($"-{Penalty}s  {e.name} spotted {escort.name}!", new Vector2(escort.x, escort.y - 110), U.C(255, 230, 150));
                        }
                    }
                    else
                    {
                        var seen = players.FirstOrDefault(p => !p.Safe && (e.Sees(p, this) || U.Dist(e, p) < 28));
                        if (seen != null)
                        {
                            spotCd = 2.5f;
                            Play("spotted");
                            Penalise(seen, $"Spotted by {e.name}!");
                        }
                    }
                    continue;
                }
                foreach (var p in players)
                {
                    if (U.Dist(p, e) > p.r + e.r + 8) continue;
                    if (e.kind == "demon")   // defenders shove demons back
                    {
                        if (e.stun <= 0)
                        {
                            float a = Mathf.Atan2(e.y - p.y, e.x - p.x);
                            for (int i = 0; i < 12; i++)
                                Move(e, Mathf.Cos(a) * 12 / e.heft, Mathf.Sin(a) * 12 / e.heft, true);
                            e.stun = 0.8f;
                            Play("shove");
                        }
                        continue;
                    }
                    if (p.Safe) continue;
                    Penalise(p, U.Choice(Lines.Hit(p.who)));
                    float ang = Mathf.Atan2(p.y - e.y, p.x - e.x);
                    for (int i = 0; i < 10; i++) Move(p, Mathf.Cos(ang) * 5, Mathf.Sin(ang) * 5);
                }
            }
        }

        void UpdateMode(float dt)
        {
            var lv = level;
            float gx = lv.goalPos.x, gy = lv.goalPos.y;
            foreach (var p in players)
                foreach (var it in pickups)
                {
                    if (it.got || U.Hypot(p.x - it.x, p.y - it.y) >= 34) continue;
                    it.got = true;
                    Play("pickup");
                    Say(p, U.Choice(Lines.Pickup(p.who)), U.C(255, 220, 120));
                    Burst(it.x, it.y - 10, "sparkle", 14);
                    if (Ready()) Banner($"Now get to {lv.goalLabel}!", new Vector2(gx, gy - 130), U.C(160, 220, 255), 3);
                }
            if (lv.mode == "escort")
            {
                var g = escort;
                g.leader = players.OrderBy(p => U.Dist(p, g)).First();
                if (U.Hypot(g.x - gx, g.y - gy) < 60)
                {
                    if (Ready())
                    {
                        Burst(gx, gy - 40, "ring", 1);
                        Burst(gx, gy - 40, "sparkle", 40);
                        LevelClear();
                        return;
                    }
                    if (nag <= 0) NagLeft();
                }
            }
            else if (lv.mode == "rescue")
            {
                foreach (var p in players)
                {
                    var chain = chains[p];
                    foreach (var f in followers)
                    {
                        if (f.saved || f.leader != null || f.flee > 0 || U.Dist(p, f) >= (f.caged ? 46 : 36)) continue;
                        f.leader = chain.Count > 0 ? chain[chain.Count - 1] : (Mob)p;
                        chain.Add(f);
                        Play("pickup");
                        if (f.caged)
                        {
                            f.caged = false;
                            Play("break");
                            Burst(f.x, f.y - 30, "debris", 14);
                            Say(p, $"{f.name}, you're free! This way!", U.C(200, 230, 255));
                        }
                        else Say(p, "Come with me, quickly!", U.C(200, 230, 255));
                    }
                }
                foreach (var f in followers)
                {
                    if (f.saved || f.leader == null || U.Hypot(f.x - gx, f.y - gy) >= 90) continue;
                    Unlink(f);
                    f.saved = true;
                    saved++;
                    Play("saved");
                    Burst(f.x, f.y - 30, "sparkle", 20);
                    Banner("Safe!", new Vector2(f.x, f.y - 90), U.C(200, 240, 200), 1.5f);
                }
                followers.RemoveAll(f => f.saved);
                if (Ready())
                {
                    LevelClear();
                    return;
                }
            }
            else if (lv.mode == "siege")
            {
                spawnTimer -= dt;
                float every = lv.siegeEvery * (1 - 0.2f * levelT / lv.time);
                // never more than a handful on the field at once, so the defence can keep up
                if (spawnTimer <= 0 && enemies.Count(e => e.kind == "demon") >= MaxMinions) spawnTimer = 0.5f;
                if (spawnTimer <= 0)
                {
                    spawnTimer = every;
                    SpawnDemon();
                }
            }
            else
            {
                foreach (var p in players)
                {
                    if (U.Hypot(p.x - gx, p.y - gy) >= 46) continue;
                    if (Ready())
                    {
                        LevelClear();
                        return;
                    }
                    if (nag <= 0) NagLeft();
                }
            }
        }

        void NagLeft()
        {
            var (done, total) = Progress();
            Play("nope");
            Banner($"Not yet - {total - done} still to find", level.goalPos + new Vector2(0, -110), U.C(255, 170, 160), 1.6f);
            nag = 2f;
        }

        public void SpawnDemon()
        {
            spawned++;
            string side = U.Choice(new[] { "left", "right", "bottom" });
            Vector2 pos = side == "left" ? new Vector2(24, U.Uniform(TopY + 160, H - 40))
                        : side == "right" ? new Vector2(W - 24, U.Uniform(TopY + 160, H - 40))
                        : new Vector2(U.Uniform(80, W - 80), H - 20);
            var tpl = spawned % 8 == 0 && level.bigMinion != null ? level.bigMinion : U.Choice(level.minions);
            var spec = new EnemySpec
            {
                kind = "demon", name = tpl.name, anim = tpl.anim, pos = pos, speed = tpl.speed * U.Uniform(0.85f, 1.15f),
                big = tpl.big, heft = tpl.heft,
            };
            enemies.Add(new Enemy(spec));
        }

        static string StrikeName(string kind) => kind switch
        {
            "bomb" => "Catapult!", "fire" => "Fireball!", "ice" => "Ice spike!", _ => "Lightning!",
        };

        void UpdateStrikes(float dt)
        {
            if (level.strikeKind != null)
            {
                strikeTimer -= dt;
                if (strikeTimer <= 0)
                {
                    strikeTimer = level.strikeEvery * U.Uniform(0.7f, 1.2f);
                    var p = U.Choice(players);
                    strikes.Add(new Strike
                    {
                        x = U.Clamp(p.x + U.Gauss(0, 90), 60, W - 60),
                        y = U.Clamp(p.y + U.Gauss(0, 70), TopY, H - 30),
                        t = 1.3f, max = 1.3f, r = 64, kind = level.strikeKind,
                    });
                }
            }
            foreach (var s in strikes.ToList())
            {
                s.t -= dt;
                if (s.t > 0) continue;
                strikes.Remove(s);
                if (s.friendly)
                {
                    // Barf's gas, lit by Belch: everything inside is knocked flat, minions run for it
                    Play("boom");
                    shake = 5;
                    Burst(s.x, s.y - 10, "flash", 1);
                    Burst(s.x, s.y - 20, "fire", 22);
                    foreach (var e in enemies.ToList())
                    {
                        if (U.Hypot(e.x - s.x, e.y - s.y) >= s.r) continue;
                        if (e.kind == "demon") Banish(e);
                        else e.stun = 4f;
                    }
                    continue;
                }
                string k = s.kind ?? "lightning";
                Play(k == "ice" ? "ice" : "strike");
                shake = 6;
                Burst(s.x, s.y - 10, "flash", 1);
                Burst(s.x, s.y - 10, k == "bomb" ? "debris" : k == "fire" ? "fire" : k == "ice" ? "ice" : "sparkle", 16);
                if (k == "bomb" || k == "fire") Burst(s.x, s.y - 20, "smoke", 5);
                foreach (var p in players)
                    if (!p.Safe && U.Hypot(p.x - s.x, p.y - s.y) < s.r) Penalise(p, StrikeName(k));
                foreach (var f in followers.ToList())
                    if (f.leader != null && U.Hypot(f.x - s.x, f.y - s.y) < s.r)
                    {
                        f.Scare(this);
                        Banner("Eek!", new Vector2(f.x, f.y - 80), U.C(255, 230, 150), 1.2f);
                    }
            }
        }

        void UpdateCrepes(float dt)
        {
            var lv = level;
            foreach (var p in players)
                foreach (var c in crepes)
                {
                    if (c.got || U.Hypot(p.x - c.x, p.y - c.y) >= 34) continue;
                    c.got = true;
                    Play("crepe");
                    string snack = c.kind == "crepe" ? "Crepes!" : "Roast fish!";
                    if (lv.mode == "siege")
                    {
                        siegeHp = Mathf.Min(lv.siegeHp, siegeHp + 12);
                        Say(p, $"{snack} {Cap(lv.goalLabel)} +12%", U.C(255, 236, 200));
                    }
                    else
                    {
                        clockLeft += CrepeBonus;
                        Say(p, $"+{CrepeBonus}s  {snack}", U.C(255, 236, 200));
                    }
                }
            crepes.RemoveAll(c => c.got);
            crepeTimer -= dt;
            if (crepeTimer <= 0)
            {
                crepeTimer = 12f;
                if (crepes.Count < 2)
                {
                    var p = FreeSpot();
                    crepes.Add(new Pickup { kind = SnackKind, x = p.x, y = p.y });
                }
            }
        }
    }
}
