using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GoodOmens
{
    public class Controls
    {
        public KeyCode[] up, down, left, right, ability, command;

        public static readonly Controls Solo = new Controls
        {
            up = new[] { KeyCode.W, KeyCode.UpArrow }, down = new[] { KeyCode.S, KeyCode.DownArrow },
            left = new[] { KeyCode.A, KeyCode.LeftArrow }, right = new[] { KeyCode.D, KeyCode.RightArrow },
            ability = new[] { KeyCode.Space, KeyCode.E, KeyCode.Return, KeyCode.RightShift },
            command = new[] { KeyCode.F, KeyCode.Q },
        };

        /// <summary>Player one in co-op (Aziraphale or Hiccup): WASD + E, F for the dragon.</summary>
        public static readonly Controls P1 = new Controls
        {
            up = new[] { KeyCode.W }, down = new[] { KeyCode.S }, left = new[] { KeyCode.A }, right = new[] { KeyCode.D },
            ability = new[] { KeyCode.E, KeyCode.Space }, command = new[] { KeyCode.F, KeyCode.Q },
        };

        /// <summary>Player two in co-op (Crowley): arrows + Enter, right Ctrl for the dragon.</summary>
        public static readonly Controls P2 = new Controls
        {
            up = new[] { KeyCode.UpArrow }, down = new[] { KeyCode.DownArrow },
            left = new[] { KeyCode.LeftArrow }, right = new[] { KeyCode.RightArrow },
            ability = new[] { KeyCode.Return, KeyCode.RightShift }, command = new[] { KeyCode.RightControl, KeyCode.Slash },
        };
    }

    public static class Lines
    {
        public static readonly string[] AziPickup = { "Oh, how marvellous!", "Tickety-boo!", "Splendid!", "Oh, well done me." };
        public static readonly string[] AziHit = { "Oh, fiddlesticks!", "How rude!", "Ow! Manners!" };
        public static readonly string[] CrowleyPickup = { "Nice.", "Sorted.", "Easy.", "Got it, angel." };
        public static readonly string[] CrowleyHit = { "Ngk!", "Oi!", "Hell's teeth!" };
        public static readonly string[] HiccupPickup = { "Got it!", "Okay, that worked!", "Yes! Nobody saw that, but yes!" };
        public static readonly string[] HiccupHit = { "Ow! Okay. Ow.", "Not the face!", "That's fine. I'm fine." };

        public static string[] Pickup(string who) => who == "aziraphale" ? AziPickup : who == "hiccup" ? HiccupPickup : CrowleyPickup;
        public static string[] Hit(string who) => who == "aziraphale" ? AziHit : who == "hiccup" ? HiccupHit : CrowleyHit;

        public static string Power(string power) => power switch
        {
            "miracle" => "A small miracle!",
            "bentley" => "Get in, angel!",
            "snake" => "Ssssorted.",
            "bola" => "Got one!",
            "inferno" => "Inferno! Stand back!",
            _ => "Back off. It's holy water.",
        };

        public static string Miss(string who) => who == "aziraphale" ? "Oh dear, nobody there." :
                                                who == "hiccup" ? "Missed. Classic." : "Waste of good holy water.";

        public static string PowerName(string power) => power switch
        {
            "miracle" => "Miracle", "bentley" => "Bentley", "snake" => "Snake form", "bola" => "Bola", "inferno" => "Inferno sword",
            _ => "Holy water",
        };

        public static float Cooldown(string power) => power switch
        {
            "miracle" => 9f, "bentley" => 10f, "snake" => 9f, "bola" => 6f, "inferno" => 9f, _ => 12f,
        };

        public static string AllyLine(string power) => power switch
        {
            "plasma" => "Toothless: plasma blast!",
            "spines" => "Stormfly, spine shot!",
            "lava" => "Meatlug, lava shield!",
            "flame" => "Hookfang, light 'em up!",
            "gas" => "Barf, gas! Belch, spark!",
            _ => "Easy... easy now.",
        };

        public static string Name(string who) => who switch
        {
            "aziraphale" => "Aziraphale", "crowley" => "Crowley", "hiccup" => "Hiccup", _ => who,
        };
    }

    // ---------------------------------------------------------------- characters
    public class Player : Mob
    {
        public string who, name, power, anim;
        public Controls controls;
        public float maxCd, stun, hurt, cd, boost, t;
        public bool moving, flip;

        public Player(string who, Vector2 pos, Controls controls, Game game)
        {
            var lv = game.level;
            this.who = who;
            name = Lines.Name(who);
            x = pos.x; y = pos.y; r = 12;
            this.controls = controls;
            anim = who;
            power = who == "aziraphale" ? "miracle" : who == "hiccup" ? (lv.hiccupPower ?? "inferno") : lv.crowleyPower;
            maxCd = Lines.Cooldown(power);
            t = U.Random() * 3;
        }

        bool Held(Game game, KeyCode[] keys) => keys.Any(game.KeyHeld);

        public void Update(float dt, Game game)
        {
            t += dt; stun -= dt; hurt -= dt; cd -= dt; boost -= dt;
            float dx, dy;
            if (game.MoveInput != null)
            {
                var v = game.MoveInput(this);   // analogue, camera-relative input from the 3D view
                dx = v.x; dy = v.y;
                if (U.Hypot(dx, dy) < 0.15f) dx = dy = 0;
            }
            else
            {
                dx = (Held(game, controls.right) ? 1 : 0) - (Held(game, controls.left) ? 1 : 0);
                dy = (Held(game, controls.down) ? 1 : 0) - (Held(game, controls.up) ? 1 : 0);
            }
            if (stun > 0) dx = dy = 0;
            moving = dx != 0 || dy != 0;
            if (!moving) return;
            float n = U.Hypot(dx, dy);
            float sp = (boost > 0 ? Game.BoostSpeed : Game.PlayerSpeed) * dt * Mathf.Min(1f, n);
            game.Move(this, dx / n * sp, dy / n * sp);
            if (dx != 0) flip = dx < 0;
            if (boost > 0 && power == "bentley" && U.Random() < 0.6f)
                game.fx.Add(new Particle("smoke", x + (flip ? 40 : -40), y - 10));
        }

        public bool Safe => hurt > 0 || boost > 0;

        public void UseAbility(Game game)
        {
            if (cd > 0 || stun > 0)
            {
                game.Play("nope");
                return;
            }
            cd = maxCd;
            if (power == "miracle")
            {
                game.Play("miracle");
                game.Burst(x, y - 30, "ring", 1);
                game.Burst(x, y - 30, "sparkle", 24);
                var hit = game.enemies.Where(e => U.Dist(e, this) < Game.Aura).ToList();
                foreach (var e in hit) e.stun = 3f;
                int cleared = game.strikes.RemoveAll(s => !s.friendly && U.Hypot(s.x - x, s.y - y) < Game.Aura);
                game.Say(this, hit.Count > 0 || cleared > 0 ? Lines.Power(power) : Lines.Miss(who), U.C(255, 233, 160));
            }
            else if (power == "holywater")
            {
                game.Play("holywater");
                game.Burst(x, y - 30, "splash", 30);
                var banished = game.enemies.Where(e => U.Dist(e, this) < Game.Aura && e.kind != "angel").ToList();
                foreach (var e in banished) game.Banish(e);
                foreach (var e in game.enemies.Where(e => e.kind == "angel" && U.Dist(e, this) < Game.Aura)) e.stun = 3f;
                game.Say(this, banished.Count > 0 ? Lines.Power(power) : Lines.Miss(who), U.C(170, 220, 255));
            }
            else if (power == "bola")
            {
                // a weighted net at the nearest enemy in range: wraps it up for a few seconds
                game.Play("bola");
                var target = game.enemies.Where(e => e.stun <= 0 && U.Dist(e, this) < 340).OrderBy(e => U.Dist(e, this)).FirstOrDefault();
                if (target == null)
                {
                    game.Say(this, Lines.Miss(who), U.C(200, 230, 255));
                    return;
                }
                target.stun = 4.5f;
                game.Burst(target.x, target.y - 30, "net", 1);
                game.Say(this, Lines.Power(power), U.C(200, 230, 255));
            }
            else if (power == "inferno")
            {
                // a flaming sword: everything close by is driven off; minions flee for good
                game.Play("flame");
                game.Burst(x, y - 30, "fire", 26);
                game.Burst(x, y - 30, "ring", 1);
                var near = game.enemies.Where(e => U.Dist(e, this) < 190).ToList();
                foreach (var e in near)
                {
                    if (e.kind == "demon") game.Banish(e);
                    else { e.stun = 3f; game.Knock(e, this, 90); }
                }
                game.Say(this, near.Count > 0 ? Lines.Power(power) : Lines.Miss(who), U.C(255, 190, 120));
            }
            else
            {
                game.Play(power == "bentley" ? "bentley" : "hiss");
                boost = 3.2f;
                game.Say(this, Lines.Power(power), U.C(255, 160, 140));
            }
        }
    }

    /// <summary>Someone tagging along: the dragon you're escorting, a rescued dragon, a rider.</summary>
    public class Follower : Mob
    {
        public string name, anim;
        public Vector2 home, target;
        public Mob leader;
        public bool wanders, moving, flip, saved, caged;
        public float flee, retarget, t, stuck, ghost, gap = 42, speed = 240;

        public Follower(string name, string anim, Vector2 pos, bool wanders = false)
        {
            this.name = name; this.anim = anim;
            x = pos.x; y = pos.y; r = 11;
            home = target = pos;
            this.wanders = wanders;
            t = U.Random() * 3;
            if (Allies.IsDragon(anim) && anim != "terror") { gap = 62; r = 14; }
        }

        public virtual void Update(float dt, Game game)
        {
            t += dt; flee -= dt; ghost -= dt; retarget -= dt;
            float gap = this.gap, speed = this.speed, tx, ty;
            if (flee > 0)
            {
                tx = target.x; ty = target.y;
                speed = 150; gap = 4;
            }
            else if (leader != null)
            {
                tx = leader.x; ty = leader.y;
            }
            else if (wanders)
            {
                if (retarget <= 0)
                {
                    retarget = U.Uniform(1.5f, 3f);
                    target = new Vector2(U.Clamp(home.x + U.Uniform(-120, 120), 60, Game.W - 60),
                                         U.Clamp(home.y + U.Uniform(-90, 90), Game.TopY, Game.H - 40));
                }
                tx = target.x; ty = target.y;
                speed = 45; gap = 6;
            }
            else
            {
                moving = false;
                return;
            }
            StepTo(tx, ty, gap, speed, dt, game);
        }

        protected void StepTo(float tx, float ty, float gap, float speed, float dt, Game game)
        {
            float dx = tx - x, dy = ty - y, d = U.Hypot(dx, dy);
            moving = d > gap;
            if (!moving) return;
            float want = Mathf.Min(d - gap, speed * dt);
            float ox = x, oy = y;
            game.Move(this, dx / d * want, dy / d * want, ghost > 0);
            if (Mathf.Abs(dx) > 2) flip = dx < 0;
            float moved = U.Hypot(x - ox, y - oy);
            stuck = moved < want * 0.3f ? stuck + dt : Mathf.Max(0, stuck - dt);
            if (stuck > 0.5f) { ghost = 0.8f; stuck = 0; }
        }

        /// <summary>Nearly hit by a strike: let go of the line and run off for a bit.</summary>
        public void Scare(Game game)
        {
            game.Unlink(this);
            caged = false;
            flee = 2.5f;
            float ang = U.Uniform(0, U.Tau);
            target = new Vector2(U.Clamp(x + Mathf.Cos(ang) * 260, 60, Game.W - 60),
                                 U.Clamp(y + Mathf.Sin(ang) * 200, Game.TopY, Game.H - 40));
            home = target;
        }
    }

    /// <summary>
    /// A rider's dragon fighting on your side. It follows the first player and uses its power by itself when there's
    /// something worth hitting, or straight away when you press the command key. Its rider walks alongside.
    /// </summary>
    public class Ally : Follower
    {
        public string dragon, power;
        public Follower rider, rider2;   // rider2: the second twin, for Barf & Belch
        public float cd, maxCd;
        public bool spellbound;

        public Ally(string dragon, Vector2 pos) : base(Allies.DragonName(dragon), dragon, pos)
        {
            this.dragon = dragon;
            power = Allies.Power(dragon);
            maxCd = Allies.Cooldown(dragon);
            cd = 2.5f;
            gap = 70;
        }

        public override void Update(float dt, Game game)
        {
            cd -= dt;
            if (spellbound)
            {
                // stands rigid, staring at the Bewilderbeast, until the spell breaks
                moving = false;
                t += dt;
                return;
            }
            base.Update(dt, game);
            if (cd <= 0 && Worthwhile(game)) Act(game, false);
        }

        /// <summary>Is there anything for the power to do right now?</summary>
        bool Worthwhile(Game game)
        {
            var foes = game.enemies.Where(e => e.stun <= 0).ToList();
            switch (power)
            {
                case "plasma": return foes.Any(e => U.Dist(e, this) < 300);
                case "spines": return foes.Count(e => U.Dist(e, this) < 230) >= 1;
                case "lava":
                    return game.strikes.Any(s => !s.friendly && game.players.Any(p => U.Hypot(p.x - s.x, p.y - s.y) < 120)) ||
                           (game.level.mode == "siege" && game.siegeHp < game.level.siegeHp - 12);
                case "flame": return foes.Any(e => U.Dist(e, this) < 170);
                case "gas": return foes.Any(e => U.Dist(e, this) < 300);
                default: return foes.Any(e => Allies.IsDragon(e.anim) && U.Dist(e, this) < 420);
            }
        }

        public bool Ready => cd <= 0 && !spellbound;

        /// <summary>Uses the dragon's power. Returns false if it isn't ready.</summary>
        public bool Act(Game game, bool commanded)
        {
            if (!Ready) return false;
            var foes = game.enemies.Where(e => e.stun <= 0).ToList();
            bool did = true;
            switch (power)
            {
                case "plasma":
                {
                    var target = foes.Where(e => U.Dist(e, this) < 360).OrderBy(e => U.Dist(e, this)).FirstOrDefault();
                    if (target == null) { did = false; break; }
                    game.Play("plasma");
                    game.bolts.Add(new Bolt2D { x0 = x, y0 = y, x1 = target.x, y1 = target.y, life = 0.35f, kind = "plasma" });
                    game.Burst(target.x, target.y - 30, "plasma", 18);
                    if (target.kind == "demon") game.Banish(target);
                    else { target.stun = 3.5f; game.Knock(target, this, 120); }
                    break;
                }
                case "spines":
                {
                    var hit = game.enemies.Where(e => U.Dist(e, this) < 260).ToList();
                    if (hit.Count == 0) { did = false; break; }
                    game.Play("spines");
                    game.Burst(x, y - 30, "spines", 20);
                    foreach (var e in hit) e.stun = 2.8f;
                    break;
                }
                case "lava":
                {
                    game.Play("lava");
                    int cleared = game.strikes.RemoveAll(s => !s.friendly && game.players.Any(p => U.Hypot(p.x - s.x, p.y - s.y) < 200));
                    foreach (var p in game.players) p.hurt = Mathf.Max(p.hurt, 2f);   // a crust of cooling lava: briefly untouchable
                    foreach (var p in game.players) game.Burst(p.x, p.y - 20, "lava", 12);
                    if (game.level.mode == "siege")
                    {
                        game.siegeHp = Mathf.Min(game.level.siegeHp, game.siegeHp + 10);
                        game.Burst(game.level.goalPos.x, game.level.goalPos.y - 30, "lava", 16);
                    }
                    did = cleared > 0 || game.level.mode == "siege" || commanded;
                    break;
                }
                case "flame":
                {
                    var near = game.enemies.Where(e => U.Dist(e, this) < 200).ToList();
                    if (near.Count == 0) { did = false; break; }
                    game.Play("flame");
                    game.Burst(x, y - 30, "fire", 30);
                    foreach (var e in near)
                    {
                        if (e.kind == "demon") game.Banish(e);
                        else { e.stun = 3f; game.Knock(e, this, 100); }
                    }
                    break;
                }
                case "gas":
                {
                    var target = foes.Where(e => U.Dist(e, this) < 340).OrderBy(e => U.Dist(e, this)).FirstOrDefault();
                    if (target == null) { did = false; break; }
                    game.Play("gas");
                    game.strikes.Add(new Strike { x = target.x, y = target.y, t = 0.9f, max = 0.9f, r = 120, friendly = true, kind = "gas" });
                    break;
                }
                default:
                {
                    var dragons = game.enemies.Where(e => Allies.IsDragon(e.anim) && U.Dist(e, this) < 460).ToList();
                    var close = game.enemies.Where(e => U.Dist(e, this) < 170).ToList();
                    if (dragons.Count + close.Count == 0) { did = false; break; }
                    game.Play("calm");
                    game.Burst(x, y - 30, "ring", 1);
                    foreach (var e in dragons) e.stun = 6f;
                    foreach (var e in close) e.stun = Mathf.Max(e.stun, 2.5f);
                    break;
                }
            }
            if (!did)
            {
                if (commanded)
                {
                    game.Play("nope");
                    game.Say(this, "(looks around: nobody to hit)", U.C(200, 220, 240));
                }
                cd = commanded ? 0.5f : 1f;   // check again soon
                return false;
            }
            cd = maxCd * (game.allyFrenzy ? 0.5f : 1f);
            game.Say(this, Lines.AllyLine(power), U.C(170, 230, 255));
            return true;
        }
    }

    public class Enemy : Mob
    {
        public string kind, name, anim;
        public float speed, stun, ghost, stuck, pause, t, face = Mathf.PI / 2, baseFace, retarget, light, heft, reach;
        public Vector2[] path;
        public int pi;
        public bool moving, flip, chasing, big;
        public Vector2 target;

        public Enemy(EnemySpec spec)
        {
            kind = spec.kind; name = spec.name;
            anim = spec.anim ?? spec.kind;
            x = spec.pos.x; y = spec.pos.y;
            speed = spec.speed;
            path = spec.path ?? new Vector2[0];
            pi = 1 % Mathf.Max(1, path.Length);
            big = spec.big;
            r = spec.big ? 18 : Allies.IsDragon(anim) ? 15 : 13;
            t = U.Random() * 3;
            target = spec.pos;
            light = Watcher ? 130 : 0;
            heft = spec.heft;     // how hard it is to shove back
            reach = spec.reach;
        }

        /// <summary>Watchers walk a beat and sweep a gaze cone: angels, lookouts with torches.</summary>
        public bool Watcher => kind == "angel" || kind == "watch";

        public void Update(float dt, Game game)
        {
            t += dt; stun -= dt; ghost -= dt;
            moving = false;
            if (stun > 0) return;
            if (Watcher)
            {
                PatrolAndScan(dt, game);
                return;
            }
            float tx, ty;
            if (kind == "demon")
            {
                tx = game.level.goalPos.x; ty = game.level.goalPos.y;
                if (U.Hypot(tx - x, ty - y) < 48)
                {
                    game.siegeHp -= game.level.siegeDps * (big ? 1.6f : 1f) * dt;
                    if (U.Random() < 0.1f) game.Burst(tx + U.Uniform(-20, 20), ty - 30, "smoke", 1);
                    return;
                }
            }
            else
            {
                var tgt = game.players.OrderBy(p => U.Dist(p, this)).First();
                float d = U.Dist(tgt, this);
                chasing = d < reach || (chasing && d < reach + 120);
                if (tgt.boost > 0) chasing = false;
                if (chasing)
                {
                    tx = tgt.x; ty = tgt.y;
                }
                else if (path.Length > 0)
                {
                    tx = path[pi].x; ty = path[pi].y;
                    if (U.Hypot(tx - x, ty - y) < 10) pi = (pi + 1) % path.Length;
                }
                else
                {
                    retarget -= dt;
                    if (retarget <= 0)
                    {
                        retarget = U.Uniform(2, 4);
                        target = new Vector2(U.Uniform(80, Game.W - 80), U.Uniform(Game.TopY + 20, Game.H - 50));
                    }
                    tx = target.x; ty = target.y;
                }
            }
            StepTowards(tx, ty, speed * game.Rage() * dt, game);
        }

        void StepTowards(float tx, float ty, float step, Game game)
        {
            float dx = tx - x, dy = ty - y, d = U.Hypot(dx, dy);
            if (d < 1) return;
            float want = Mathf.Min(d, step);
            float ox = x, oy = y;
            game.Move(this, dx / d * want, dy / d * want, ghost > 0);
            float moved = U.Hypot(x - ox, y - oy);
            moving = moved > 0.1f;
            if (Mathf.Abs(dx) > 2) flip = dx < 0;
            if (moving) face = Mathf.Atan2(y - oy, x - ox);
            stuck = moved < want * 0.3f ? stuck + game.dt : Mathf.Max(0, stuck - game.dt);
            if (stuck > 0.6f) { ghost = 1.2f; stuck = 0; }   // cornered: take a supernatural shortcut
        }

        /// <summary>Watchers walk their beat, then stop at each corner and sweep their gaze around.</summary>
        void PatrolAndScan(float dt, Game game)
        {
            if (pause > 0)
            {
                pause -= dt;
                face = baseFace + Mathf.Sin((1.6f - pause) * 2.4f) * 1.0f;
                return;
            }
            if (path.Length == 0) return;
            var p = path[pi];
            if (U.Hypot(p.x - x, p.y - y) < 6)
            {
                pi = (pi + 1) % path.Length;
                pause = 1.6f;
                baseFace = face;
                return;
            }
            StepTowards(p.x, p.y, speed * dt, game);
        }

        public const float ConeRange = 240, ConeHalfAngle = 30 * Mathf.Deg2Rad;

        public bool Sees(Mob thing, Game game)
        {
            if (!Watcher || stun > 0 || thing == null) return false;
            float dx = thing.x - x, dy = thing.y - y, d = U.Hypot(dx, dy);
            if (d > ConeRange || d < 1) return false;
            float off = U.Mod(Mathf.Atan2(dy, dx) - face + Mathf.PI, U.Tau) - Mathf.PI;
            if (Mathf.Abs(off) > ConeHalfAngle) return false;
            for (int k = 1; k < 8; k++)
                if (game.Blocked(x + dx * k / 8, y + dy * k / 8, 2)) return false;
            return true;
        }
    }

    public class Particle
    {
        public string kind;
        public float x, y, vx, vy, life, maxLife, r = 10;

        static float Life(string kind) => kind switch
        {
            "sparkle" => 0.8f, "splash" => 0.7f, "debris" => 0.7f, "fire" => 0.7f, "plasma" => 0.6f, "spines" => 0.6f,
            "lava" => 0.8f, "ice" => 0.8f, "gas" => 1.2f, "net" => 0.5f,
            "smoke" => 0.9f, "ring" => 0.6f, _ => 0.25f,   // flash
        };

        public Particle(string kind, float x, float y, float life = 0)
        {
            this.kind = kind; this.x = x; this.y = y;
            float a = U.Uniform(0, U.Tau), sp = 0;
            if (kind == "sparkle" || kind == "plasma" || kind == "ice") sp = U.Uniform(80, 260);
            else if (kind == "splash" || kind == "spines") sp = U.Uniform(120, 300);
            else if (kind == "debris" || kind == "lava") sp = U.Uniform(100, 320);
            vx = Mathf.Cos(a) * sp; vy = Mathf.Sin(a) * sp;
            if (kind == "fire") { vx = U.Uniform(-60, 60); vy = U.Uniform(-90, -40); }
            else if (kind == "smoke" || kind == "gas") { vx = U.Uniform(-10, 10); vy = U.Uniform(-40, -20); }
            this.life = maxLife = life > 0 ? life : Life(kind);
        }

        public void Update(float dt)
        {
            life -= dt;
            x += vx * dt;
            y += vy * dt;
            if (kind == "ring") r += (Game.Aura - r) * dt * 7;
            else if (kind != "fire" && kind != "smoke" && kind != "gas")
            {
                vx *= 0.92f;
                vy = vy * 0.92f + (kind == "debris" || kind == "lava" ? 300 * dt : 0);
            }
        }

        public float K => U.Clamp(life / maxLife, 0, 1);
    }

    /// <summary>
    /// Something about to land: a fireball, a catapult boulder, lightning, an ice spike (hurt you) or a gas cloud
    /// from Barf and Belch (hurts them).
    /// </summary>
    public class Strike
    {
        public float x, y, t, r, max = 1.3f;
        public string kind;
        public bool friendly;
    }

    /// <summary>A plasma blast in flight, for drawing.</summary>
    public class Bolt2D
    {
        public float x0, y0, x1, y1, life;
        public string kind;
    }

    public class Pickup
    {
        public string kind;
        public float x, y;
        public bool got;
    }

    public class FloatText
    {
        public float x, y, life;
        public string msg;
        public Color32 color;
    }
}
