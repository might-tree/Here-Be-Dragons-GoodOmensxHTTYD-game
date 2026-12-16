using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if !SMOKE_CONSOLE
using UnityEditor;
#endif
using UnityEngine;

namespace GoodOmens.EditorTools
{
    /// <summary>
    /// Headless play-through of every level in every mode, plus checks of each level's special rules.
    /// Runs the game logic only, no rendering.
    /// Menu: Good Omens > Run smoke test, or
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod GoodOmens.EditorTools.SmokeTest.Run
    /// </summary>
    public static class SmokeTest
    {
        const float DT = 1 / 60f;
        static readonly KeyCode[] MoveKeys =
        {
            KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
        };

        static readonly HashSet<KeyCode> down = new HashSet<KeyCode>();
        public static Action<string> Log = msg => Debug.Log(msg);

        static void Check(bool ok, string what)
        {
            if (!ok) throw new Exception("SMOKE TEST FAILED: " + what);
        }

        static void Frames(Game g, int n, System.Random rng = null)
        {
            for (int i = 0; i < n; i++)
            {
                if (rng != null && i % 20 == 0)
                {
                    down.Clear();
                    foreach (var k in MoveKeys.OrderBy(_ => rng.Next()).Take(2)) down.Add(k);
                    if (rng.NextDouble() < 0.2) g.Handle(new[] { KeyCode.E, KeyCode.Space, KeyCode.Return, KeyCode.F }[rng.Next(4)]);
                }
                g.Update(DT);
            }
        }

        /// <summary>Do whatever this level needs to be won, by teleporting things into place.</summary>
        static void WinLevel(Game g)
        {
            var lv = g.level;
            var p = g.players[0];
            p.hurt = 99;
            float gx = lv.goalPos.x, gy = lv.goalPos.y;
            foreach (var it in g.pickups.ToList())
            {
                p.x = it.x; p.y = it.y;
                Frames(g, 1);
            }
            if (lv.mode == "escort")
            {
                g.escort.x = gx; g.escort.y = gy + 20;
                Frames(g, 1);
            }
            else if (lv.mode == "rescue")
            {
                foreach (var f in g.followers.ToList())
                {
                    f.x = p.x + 10; f.y = p.y;
                    f.flee = 0;   // one still running from a strike won't follow anyone
                    g.strikes.Clear();
                    Frames(g, 1);
                    Check(f.leader != null, $"touching {f.name} should make it follow (flee {f.flee:0.00}, saved {f.saved})");
                    Check(!f.caged, $"touching {f.name} should open its cage");
                }
                foreach (var f in g.followers.ToList())
                {
                    f.x = gx; f.y = gy + 30;
                }
                Frames(g, 1);
            }
            else if (lv.mode == "siege")
            {
                g.siegeHp = lv.siegeHp;
                g.clockLeft = 0.02f;
                Frames(g, 2);
            }
            else
            {
                p.x = gx; p.y = gy + 10;
                Frames(g, 1);
            }
        }

        /// <summary>Starts a level in a mode, with the first ally on offer.</summary>
        static Game Fresh(Game g, int level, string mode = "coop")
        {
            g.NewGame(mode, level);
            if (g.state == "story") g.Handle(KeyCode.Return);
            Check(g.state == "intro", "the story should lead to the intro, got " + g.state);
            g.Handle(KeyCode.Return);
            Check(g.state == "play", "Begin should start the level, got " + g.state);
            return g;
        }

        static void CheckRules(Game g)
        {
            // 1. a watcher facing the escort spots him
            Fresh(g, 4);
            var angel = g.enemies.First(e => e.Watcher);
            angel.pause = 0; angel.stun = 0;
            g.escort.leader = null;
            g.escort.x = angel.x + Mathf.Cos(angel.face) * 100;
            g.escort.y = angel.y + Mathf.Sin(angel.face) * 100;
            if (g.Blocked(g.escort.x, g.escort.y, 11))
            {
                angel.x = 640; angel.y = 560; angel.face = 0;
                g.escort.x = 740; g.escort.y = 560;
            }
            int before = g.hits;
            g.UpdateContacts();
            Check(g.hits == before + 1, "Michael should have spotted Toothless");
            Log("  watchers spot the escort: OK");

            // 2. a lookout spots a player in a collect level
            Fresh(g, 0);
            var look = g.enemies.First(e => e.Watcher);
            var azi = g.players[0];
            look.pause = 0; look.stun = 0; look.x = 640; look.y = 560; look.face = 0;
            azi.x = 720; azi.y = 560; azi.hurt = 0;
            g.spotCd = 0;
            float clock = g.clockLeft;
            g.UpdateContacts();
            Check(g.clockLeft < clock - Game.Penalty + 0.1f, "a lookout seeing you should cost 8 seconds");
            Log("  lookouts spot players: OK");

            // 3. a fireball near a following Terror scares it off; the miracle clears pending strikes
            Fresh(g, 2);
            azi = g.players[0];
            var terror = g.followers[0];
            terror.x = azi.x + 10; terror.y = azi.y;
            Frames(g, 1);
            Check(terror.leader == azi, "touching a Terror should make it follow Aziraphale");
            g.strikes.Clear();
            g.strikes.Add(new Strike { x = terror.x, y = terror.y, t = 0.001f, r = 64, kind = "fire" });
            azi.hurt = 99;
            Frames(g, 1);
            Check(terror.leader == null && terror.flee > 0, "a fireball should scare the Terror away");
            g.strikes.Clear();
            g.strikes.Add(new Strike { x = azi.x + 30, y = azi.y, t = 1f, r = 64, kind = "fire" });
            azi.cd = azi.stun = 0;
            g.Handle(KeyCode.E);
            Check(g.strikes.Count(s => !s.friendly) == 0, "the miracle should wipe out incoming strikes");
            Log("  strikes, scared followers, miracle vs strikes: OK");

            // 4. the ally comes along and its power works on command
            Check(g.ally != null && g.ally.dragon == "toothless", "Toothless should be the ally in Dragon Training");
            Check(g.ally.rider != null && g.ally.rider.anim == "hiccup", "Hiccup should walk alongside Toothless");
            var gronckle = g.enemies.First(e => e.kind == "chaser");
            gronckle.stun = 0; gronckle.x = g.ally.x + 80; gronckle.y = g.ally.y;
            g.ally.cd = 0;
            g.CommandAlly();
            Check(gronckle.stun > 0, "Toothless's plasma blast should stun the Gronckle");
            Log("  dragon ally on command: OK");

            // 5. a chaser catching you costs time
            Fresh(g, 5);
            azi = g.players[0];
            var grimmel = g.enemies.First(e => e.name == "Grimmel");
            float clockBefore = g.clockLeft;
            grimmel.x = azi.x + 5; grimmel.y = azi.y; grimmel.stun = 0;
            azi.hurt = 0;
            g.UpdateContacts();
            Check(g.clockLeft < clockBefore - Game.Penalty + 0.1f, "being caught by Grimmel should cost 8 seconds");
            Log("  being caught: OK");

            // 6. siege: shoving, holy water, the spellbound ally breaking free, and losing the bookshop
            g.NewGame("coop", 7);
            g.Handle(KeyCode.Return);
            g.allyChoice = "stormfly";
            g.Handle(KeyCode.Return);
            Check(g.state == "play" && g.ally != null && g.ally.spellbound, "the ally should start spellbound in the finale");
            azi = g.players[0];
            var crowley = g.players[1];
            Check(crowley.power == "holywater", "Crowley should have holy water in the finale");
            g.SpawnDemon();
            var d = g.enemies[g.enemies.Count - 1];
            d.x = azi.x + 5; d.y = azi.y; d.stun = 0;
            Frames(g, 1);
            Check(d.stun > 0 && U.Hypot(d.x - azi.x, d.y - azi.y) > 60, "running into a minion should shove it");
            g.SpawnDemon();
            var d2 = g.enemies[g.enemies.Count - 1];
            d2.x = crowley.x + 40; d2.y = crowley.y;
            crowley.cd = 0;
            int n = g.enemies.Count;
            g.Handle(KeyCode.Return);
            Check(g.enemies.Count < n && g.demonsBanished >= 1, "holy water should banish minions");
            g.clockLeft = g.level.allyFreeAt - 0.01f;
            Frames(g, 1);
            Check(!g.ally.spellbound && g.allyFrenzy, "the ally should break free halfway through");
            g.siegeHp = 0;
            Frames(g, 1);
            Check(g.state == "over", "losing the bookshop should end the game, got " + g.state);
            Log("  siege shove, holy water, ally breaks free, bookshop lost: OK");

            // 7. Barf and Belch's gas knocks out what's inside it
            Fresh(g, 3);
            g.SpawnDemon();
            var m = g.enemies[g.enemies.Count - 1];
            m.x = 640; m.y = 500;
            n = g.enemies.Count;
            g.strikes.Add(new Strike { x = 640, y = 500, t = 0.001f, r = 120, friendly = true, kind = "gas" });
            Frames(g, 1);
            Check(!g.enemies.Contains(m), "the gas explosion should see off a minion");
            Log("  gas and spark: OK");

            // 8. Hiccup plays with the bola, and doesn't get a second Hiccup alongside Toothless
            Fresh(g, 2, "solo_hiccup");
            Check(g.players[0].power == "bola", "Hiccup has a bola on Berk");
            Check(g.ally != null && g.ally.rider == null, "with Hiccup playing, Toothless comes alone");
            var foe = g.enemies[0];
            foe.stun = 0; foe.x = g.players[0].x + 100; foe.y = g.players[0].y;
            g.players[0].cd = 0;
            g.Handle(KeyCode.Space);
            Check(foe.stun > 0, "the bola should wrap up the nearest enemy");
            Log("  Hiccup's bola: OK");
        }

#if !SMOKE_CONSOLE
        [MenuItem("Good Omens/Run smoke test")]
#endif
        public static void Run()
        {
            try { RunConsole(); }
            catch (Exception e)
            {
#if SMOKE_CONSOLE
                throw;
#else
                Debug.LogError(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
#endif
            }
        }

        public static void RunConsole()
        {
            string save = Path.Combine(Path.GetTempPath(), "good_omens_dragons_smoke_save.json");
            if (File.Exists(save)) File.Delete(save);
            try
            {
                var rng = new System.Random(1);
                U.Rng = new System.Random(7);
                var g = new Game(save) { KeyHeld = k => down.Contains(k) };
                Frames(g, 30);
                var modes = Game.Modes;
                for (int mi = 0; mi < modes.Length; mi++)
                {
                    g.ToTitle();
                    g.menuI = mi;
                    g.Handle(KeyCode.Return);
                    Check(g.state == "story" && g.mode == modes[mi], $"title menu should start {modes[mi]}, got {g.state} {g.mode}");
                    for (int level = 0; level < Levels.All.Count; level++)
                    {
                        Check(g.state == "story", $"level {level + 1} should open with its story, got {g.state}");
                        g.Handle(KeyCode.Return);
                        Check(g.state == "intro", $"level {level + 1}: story should lead to the intro");
                        // try every ally on offer across the modes
                        var opts = g.AllyOptions();
                        if (opts.Count > 1) g.allyChoice = opts[(mi + level) % opts.Count];
                        Frames(g, 5);
                        g.menuI = 0;
                        g.Handle(KeyCode.Return);
                        Check(g.state == "play", $"level {level + 1} should start");
                        Check(g.level.allies.Length == 0 || g.ally != null, $"level {level + 1} should bring an ally");
                        Frames(g, 600, rng);   // wander about, use powers
                        down.Clear();
                        Check(g.state == "play", $"{modes[mi]} level {level + 1}: ended early ({g.state}: {g.why})");
                        WinLevel(g);
                        Check(g.state == "clear", $"{modes[mi]} level {level + 1}: {g.state}");
                        g.Handle(KeyCode.Return);
                    }
                    Check(g.state == "story", "the epilogue should follow the last level, got " + g.state);
                    g.Handle(KeyCode.Return);
                    Check(g.state == "victory", "should reach the victory screen, got " + g.state);
                    Frames(g, 5);
                    Log($"{modes[mi]}: all {Levels.All.Count} levels cleared, score {g.score}");
                }

                Log("special rules:");
                CheckRules(g);

                // running out of time ends a level; retry restarts it; pause works
                Fresh(g, 0);
                g.clockLeft = 0.02f;
                Frames(g, 3);
                Check(g.state == "over", "running out of time should end the level");
                g.Handle(KeyCode.Return);
                Check(g.state == "play" && g.clockLeft == Levels.All[0].time, "retry should restart the level");
                g.Handle(KeyCode.Escape);
                Check(g.state == "paused", "Esc should pause");
                g.ToLevels();
                Frames(g, 2);
                Log("game over, retry, pause, level select: OK");
                Log("SMOKE TEST PASSED");
            }
            finally
            {
                if (File.Exists(save)) File.Delete(save);
                U.Rng = new System.Random();
            }
        }
    }
}
