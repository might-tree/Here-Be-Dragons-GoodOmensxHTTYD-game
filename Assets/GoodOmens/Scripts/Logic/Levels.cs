using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>One piece of level furniture: a draw kind, a sort position (its base y) and an optional collision box.</summary>
    public class Obstacle
    {
        public string kind, label = "";
        public float x, y, w, h, s = 1f, light;
        public Box? rect;
        public Color32 roof, wall, front, color;
        public bool marquee, boarded;

        public bool IsBuilding => kind == "house" || kind == "shop" || kind == "kirk" || kind == "tent" || kind == "cave" ||
                                  kind == "longhouse" || kind == "hut" || kind == "ship" || kind == "gate";
    }

    public class EnemySpec
    {
        public string kind, name, anim;
        public Vector2 pos;
        public float speed;
        public Vector2[] path = new Vector2[0];
        public bool big;
        public float heft = 1f, reach = 210f;
    }

    /// <summary>One line of the story scenes shown between levels.</summary>
    public struct Line
    {
        public string who, text;
        /// <summary>Optional acting for the story scene: "mood" or "mood/gesture", e.g. "evil/welcome" (see Mood and Gesture).</summary>
        public string act;
        public Line(string who, string text, string act = null) { this.who = who; this.text = text; this.act = act; }
    }

    public class Level
    {
        public string name, place, era, mode, ground, mood, crowleyPower, hiccupPower, intro, outro, itemName, lose;
        public float time;
        public string strikeKind;           // null, "lightning", "bomb", "fire" or "ice"
        public float strikeEvery;
        public int dark;                    // how dark the level is, 0 for daylight
        public string[] items = new string[0];
        public string goalKind, goalLabel;
        public Vector2 goalPos;
        public Vector2[] spawn;

        // escort: who you are guiding
        public string escortId, escortName;
        public Vector2 escortPos;

        // rescue: who you are leading to safety (anim ids); caged ones wait in cages instead of wandering about
        public string[] rescue = new string[0];
        public string[] rescueNames = new string[0];
        public bool caged;

        // siege
        public float siegeHp, siegeEvery, siegeDps;
        public EnemySpec[] minions = new EnemySpec[0];
        public EnemySpec bigMinion;

        // dragon allies that can come along (rider + dragon pairs, see Allies), and a boss in the backdrop
        public string[] allies = new string[0];
        public float allyFreeAt = -1f;      // > 0: allies are under a spell until the clock drops below this
        public string boss;                 // a giant dragon looming at the back of the level (scenery)

        public Line[] banter = new Line[0];  // the story scene before this level
        public string[] extras = new string[0];   // who else stands in the story scene without speaking ("id" or "id:mood")
        public string[] howTo = new string[0];

        public List<EnemySpec> enemies = new List<EnemySpec>();
        public List<Obstacle> obstacles = new List<Obstacle>();
    }

    /// <summary>The dragon-and-rider pairs who can come along as an ally.</summary>
    public static class Allies
    {
        public static readonly string[] All = { "toothless", "stormfly", "meatlug", "hookfang", "barfbelch", "cloudjumper" };

        public static string Rider(string dragon) => dragon switch
        {
            "toothless" => "hiccup", "stormfly" => "astrid", "meatlug" => "fishlegs", "hookfang" => "snotlout",
            "barfbelch" => "tuffnut", "cloudjumper" => "valka", _ => null,
        };

        public static string RiderName(string dragon) => dragon switch
        {
            "toothless" => "Hiccup", "stormfly" => "Astrid", "meatlug" => "Fishlegs", "hookfang" => "Snotlout",
            "barfbelch" => "Ruffnut & Tuffnut", "cloudjumper" => "Valka", _ => "",
        };

        public static string DragonName(string dragon) => dragon switch
        {
            "toothless" => "Toothless", "stormfly" => "Stormfly", "meatlug" => "Meatlug", "hookfang" => "Hookfang",
            "barfbelch" => "Barf & Belch", "cloudjumper" => "Cloudjumper", _ => dragon,
        };

        public static string Power(string dragon) => dragon switch
        {
            "toothless" => "plasma", "stormfly" => "spines", "meatlug" => "lava", "hookfang" => "flame",
            "barfbelch" => "gas", _ => "calm",
        };

        public static string PowerName(string dragon) => Power(dragon) switch
        {
            "plasma" => "Plasma blast", "spines" => "Spine volley", "lava" => "Lava shield", "flame" => "Fire burst",
            "gas" => "Gas and spark", _ => "Calming call",
        };

        public static string PowerHelp(string dragon) => Power(dragon) switch
        {
            "plasma" => "blasts the nearest enemy and stuns it",
            "spines" => "stuns every enemy close to the dragon",
            "lava" => "shields you from fireballs, bombs and ice, and patches up whatever you're defending",
            "flame" => "drives back everything close by and sends minions packing",
            "gas" => "drops a gas cloud on an enemy, then lights it",
            _ => "calms every wild or bewitched dragon nearby for a long while",
        };

        public static float Cooldown(string dragon) => Power(dragon) switch
        {
            "plasma" => 6f, "spines" => 7f, "lava" => 9f, "flame" => 7f, "gas" => 8f, _ => 10f,
        };

        /// <summary>Ids drawn as dragons rather than people.</summary>
        public static bool IsDragon(string id) =>
            id == "toothless" || id == "stormfly" || id == "meatlug" || id == "hookfang" || id == "barfbelch" || id == "cloudjumper" ||
            id == "terror" || id == "gronckle" || id == "raider" || id == "nadder" || id == "deathgripper" || id == "thrall" ||
            id == "reddeath" || id == "bewilderbeast";
    }

    public static class Levels
    {
        // ------------------------------------------------ furniture builders
        /// <summary>
        /// In 3D a building is solid all the way back, so buildings along the back of the map reach the top edge.
        /// </summary>
        static Obstacle Building(string kind, float x, float baseY, float w, string label, float h = 90, float depth = 46)
        {
            if (baseY - depth < Game.TopY + 70) depth = baseY - (Game.TopY - 20);
            return new Obstacle { kind = kind, x = x, y = baseY, w = w, h = h, label = label, rect = new Box(x, baseY - depth, w, depth) };
        }

        static Obstacle Shop(float x, float b, float w, string label, Color32 front, float h = 110, bool marquee = false, bool boarded = false)
        {
            var o = Building("shop", x, b, w, label, h);
            o.front = front; o.marquee = marquee; o.boarded = boarded;
            return o;
        }

        static Obstacle Longhouse(float x, float b, float w, string label, Color32 roof)
        {
            var o = Building("longhouse", x, b, w, label);
            o.roof = roof;
            return o;
        }

        static Obstacle Hut(float x, float b, float w, string label, Color32 wall, bool forge = false)
        {
            var o = Building("hut", x, b, w, label);
            o.wall = wall; o.marquee = forge;
            return o;
        }

        static Obstacle Gate(float x, float b, float w, string label, Color32 stone, bool crystal = false)
        {
            var o = Building("gate", x, b, w, label, 90, 50);
            o.wall = stone; o.marquee = crystal;
            return o;
        }

        static Obstacle Ship(float x, float b, float w, string label, Color32 sail, bool big = false)
        {
            var o = Building("ship", x, b, w, label, 90, 50);
            o.color = sail; o.marquee = big;
            return o;
        }

        static Obstacle Cave(float x, float b, float w, Color32 rock)
        {
            var o = Building("cave", x, b, w, "", 90, 50);
            o.color = rock;
            return o;
        }

        static Obstacle Prop(string kind, float x, float y, float cw, float ch) =>
            new Obstacle { kind = kind, x = x, y = y, rect = new Box(x - (int)(cw / 2), y - ch, cw, ch) };

        static Obstacle Pine(float x, float y) => Prop("pine", x, y, 22, 14);
        static Obstacle Barrel(float x, float y) => Prop("barrel", x, y, 26, 16);
        static Obstacle Catapult(float x, float y) => Prop("catapult", x, y, 70, 30);
        static Obstacle ShieldRack(float x, float y) => Prop("shieldrack", x, y, 56, 16);
        static Obstacle Pillar(float x, float y) => Prop("pillar", x, y, 30, 20);
        static Obstacle Crate(float x, float y) => Prop("crate", x, y, 44, 24);
        static Obstacle Phonebox(float x, float y) => Prop("phonebox", x, y, 36, 22);

        static Obstacle Boulder(float x, float y, float s = 1f, Color32? c = null)
        {
            var o = Prop("boulder", x, y, (int)(56 * s), (int)(24 * s));
            o.s = s;
            o.color = c ?? U.C(120, 118, 112);
            return o;
        }

        static Obstacle Crystal(float x, float y, float s = 1f, Color32? c = null)
        {
            var o = Prop("crystal", x, y, (int)(30 * s), (int)(18 * s));
            o.s = s; o.light = 100;
            o.color = c ?? U.C(90, 200, 255);
            return o;
        }

        static Obstacle Firepit(float x, float y)
        {
            var o = Prop("firepit", x, y, 34, 18);
            o.light = 140;
            return o;
        }

        static Obstacle Lamp(float x, float y)
        {
            var o = Prop("lamp", x, y, 10, 10);
            o.light = 130;
            return o;
        }

        static Obstacle Lavapool(float x, float y, float w, float h) =>
            new Obstacle { kind = "lava", x = x, y = y + h, w = w, h = h, light = 120, rect = new Box(x, y, w, h) };

        static Obstacle Fence(float x, float y, float w, float h) =>
            new Obstacle { kind = "fence", x = x, y = y + h, w = w, h = h, rect = new Box(x, y, w, h) };

        static Obstacle Wall(float x, float y, float w, float h, Color32? color = null) =>
            new Obstacle { kind = "wall", x = x, y = y + h, w = w, h = h, color = color ?? U.C(120, 116, 108), rect = new Box(x, y, w, h) };

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static EnemySpec E(string kind, string name, string anim, Vector2 pos, float speed, params Vector2[] path) =>
            new EnemySpec { kind = kind, name = name, anim = anim, pos = pos, speed = speed, path = path };

        static Line L(string who, string text, string act = null) => new Line(who, text, act);

        static List<Obstacle> SohoShops() => new List<Obstacle>
        {
            Shop(30, 232, 230, "Soho Cafe", U.C(60, 110, 90)),
            Shop(470, 240, 340, "A.Z. Fell & Co.", U.C(40, 64, 50)),
            Shop(900, 232, 190, "Records", U.C(110, 50, 80)),
            Shop(1110, 232, 160, "Deli", U.C(150, 90, 40)),
        };

        static readonly string[] Everyone = { "toothless", "stormfly", "meatlug", "hookfang", "barfbelch", "cloudjumper" };

        // ------------------------------------------------ the eight levels
        public static readonly List<Level> All = Build();

        /// <summary>The story scene after the last level.</summary>
        public static readonly Line[] Epilogue =
        {
            L("", "The Bewilderbeast's call falls silent. All over the world, every dragon turns, very slowly, and looks at Toothless instead."),
            L("Hiccup", "He's the Alpha. Bud, you're in charge of everybody now. Try not to let it go to your head."),
            L("Toothless", "(a deeply smug warble)", "smug"),
            L("Metatron", "This will all be in my report.", "smug"),
            L("Crowley", "Put us both in. Spell my name right.", "smug/point"),
            L("Aziraphale", "Hiccup, will they be safe now? In the Hidden World?", "worried"),
            L("Hiccup", "As long as people forget they exist. That's the deal we made."),
            L("Crowley", "People forget all sorts of things. Angels and demons, for a start."),
            L("Aziraphale", "Then we'll simply have to remember for them. Now: crepes. There's a place on Greek Street.", "happy/chest"),
            L("Astrid", "What's a crepe?", "surprised/shrug"),
            L("Crowley", "Oh, you are going to love this.", "grin"),
        };

        static List<Level> Build()
        {
            var levels = new List<Level>();

            // ===================================================================== ACT ONE: BERK
            var l1 = new Level
            {
                name = "Pest Control", place = "Berk, around the year 900", era = "berk", mode = "collect",
                ground = "village", mood = "raid", time = 120, crowleyPower = "snake", hiccupPower = "bola", dark = 170,
                strikeKind = "fire", strikeEvery = 2.6f,
                intro = "A dragon raid lights up Berk. Hiccup's homemade bola launcher has shaken itself to pieces all over the " +
                        "village, and Hastur (very badly disguised as a Viking) is stirring the fight up.",
                outro = "The launcher fires. Somewhere past Raven Point, something black and very fast falls out of the sky.",
                lose = "Gobber finds you instead. You are put on fire-bucket duty until spring.",
                items = new[] { "boltpart", "boltpart", "boltpart", "boltpart" }, itemName = "Launcher part",
                goalKind = "door", goalPos = V(640, 252), goalLabel = "Gobber's forge",
                spawn = new[] { V(120, 660), V(190, 660) },
                extras = new[] { "hiccup" },
                howTo = new[]
                {
                    "Find the 4 glowing launcher parts. Gold diamonds point to them.",
                    "Keep out of the Viking lookouts' torchlight. If a cone touches you, you lose 8 seconds.",
                    "An orange circle on the ground means a fireball is about to land there. Step out of it.",
                    "Stay away from Hastur, who chases you. With all 4 parts, walk into the glowing ring at Gobber's forge.",
                },
                banter = new[]
                {
                    L("", "Berk. It snows nine months of the year and hails the other three. Also, there are dragons."),
                    L("Crowley", "Memo from Downstairs: \"encourage the dragon raids.\" Encourage them how? They're dragons. They're extremely encouraged.", "neutral/shrug"),
                    L("Aziraphale", "Mine says \"strengthen the Vikings' resolve.\" Have you met the Vikings? Their resolve could stop a glacier."),
                    L("Crowley", "So Heaven wants the war, Hell wants the war, and if we both do our jobs..."),
                    L("Aziraphale", "...we cancel each other out entirely. How very tidy.", "happy/chest"),
                    L("Crowley", "Which means neither of us has to bother. Mead?", "smug"),
                    L("Aziraphale", "Oh, look. There's a boy. Small, earnest, building some sort of catapult. It's just come apart all over the village."),
                    L("Crowley", "Leave it, angel.", "worried"),
                    L("Aziraphale", "I'm only going to help him pick up the pieces."),
                    L("Crowley", "...Course you are.", "smug"),
                },
            };
            l1.enemies.Add(E("watch", "Viking lookout", "viking", V(300, 470), 70, V(300, 470), V(300, 620), V(560, 620), V(560, 470)));
            l1.enemies.Add(E("watch", "Viking lookout", "viking", V(980, 340), 70, V(980, 340), V(740, 340), V(740, 560), V(980, 560)));
            l1.enemies.Add(new EnemySpec { kind = "chaser", name = "Hastur", anim = "hastur", pos = V(1180, 540), speed = 78, reach = 230 });
            l1.obstacles.AddRange(new[]
            {
                Longhouse(30, 236, 300, "Mead Hall", U.C(96, 118, 70)),
                Hut(470, 244, 340, "Gobber's Forge", U.C(112, 92, 72), true),
                Longhouse(900, 236, 350, "Great Hall", U.C(88, 110, 64)),
                Firepit(240, 540), Firepit(880, 450), Firepit(1120, 640),
                Catapult(420, 420), Barrel(620, 540), Barrel(656, 544), Barrel(1080, 380),
                Fence(1000, 600, 150, 18), Fence(440, 320, 18, 70),
                Pine(110, 420), Pine(1220, 470), Pine(560, 670),
            });
            levels.Add(l1);

            var l2 = new Level
            {
                name = "The Cove", place = "The woods past Raven Point", era = "berk", mode = "escort",
                ground = "forest", mood = "dusk", time = 120, crowleyPower = "snake", hiccupPower = "bola", dark = 90,
                intro = "The dragon Hiccup brought down is real, it's injured, and it can't fly. Hunters with torches are combing " +
                        "the woods for it. Toothless is hungry, suspicious and willing to follow anyone carrying fish.",
                outro = "In the hidden cove, a dragon and a boy look at each other for a very long time. Neither of them runs.",
                lose = "Night falls. The hunters' torches close in on the cove.",
                items = new[] { "fish", "fish", "fish" }, itemName = "Fish",
                escortId = "toothless", escortName = "Toothless", escortPos = V(1150, 600),
                goalKind = "cove", goalPos = V(200, 262), goalLabel = "the cove",
                spawn = new[] { V(1100, 650), V(1180, 650) },
                howTo = new[]
                {
                    "Pick up the 3 fish in the forest. Toothless follows whoever is closest to him.",
                    "Keep Toothless out of the hunters' torch cones. When a cone turns red, he's been seen: -8 seconds.",
                    "Rocks and trees block the hunters' view. A stunned hunter's torch goes out for a few seconds.",
                    "Once you have all 3 fish, lead Toothless into the glowing ring at the cove.",
                },
                banter = new[]
                {
                    L("Hiccup", "I hit one. I actually hit a Night Fury! Nobody saw, obviously. Nobody ever sees.", "grin/fist"),
                    L("Aziraphale", "We saw. Well, I saw. He was a snake at the time."),
                    L("Crowley", "Still saw."),
                    L("Hiccup", "Okay. A talking snake. That's... fine. Everything's fine. It came down in the woods past Raven Point.", "worried/point"),
                    L("Crowley", "And you want to go and finish it off. Make your dad proud.", "smug"),
                    L("Hiccup", "I want to go and look at it. Is that weird?"),
                    L("Aziraphale", "My dear boy, it's the least weird thing anyone's said all night.", "happy/chest"),
                },
            };
            l2.enemies.Add(E("watch", "Hunter", "viking", V(820, 420), 62, V(820, 420), V(600, 420), V(600, 600), V(820, 600)));
            l2.enemies.Add(E("watch", "Hunter", "viking", V(420, 330), 62, V(420, 330), V(250, 450), V(420, 560)));
            l2.enemies.Add(E("watch", "Hunter", "viking", V(1050, 300), 58, V(1050, 300), V(1200, 420), V(960, 470)));
            l2.obstacles.AddRange(new[]
            {
                Cave(90, 250, 220, U.C(120, 124, 118)),
                Pine(380, 240), Pine(520, 250), Pine(700, 230), Pine(880, 250), Pine(1180, 260), Pine(900, 380),
                Pine(300, 640), Pine(740, 500), Pine(520, 480), Pine(950, 660), Pine(150, 480),
                Boulder(660, 360, 1.3f), Boulder(900, 520, 1.1f), Boulder(180, 380, 0.9f), Boulder(1120, 560, 0.9f), Boulder(470, 640, 1.2f),
                Firepit(1220, 640),
            });
            levels.Add(l2);

            var l3 = new Level
            {
                name = "Dragon Training", place = "The Kill Ring, Berk", era = "berk", mode = "rescue",
                ground = "arena", mood = "overcast", time = 110, crowleyPower = "snake", hiccupPower = "bola",
                strikeKind = "fire", strikeEvery = 2.4f,
                intro = "Dragon training has begun, and the new assistant instructor is a nervous angel with a shield. Three baby " +
                        "Terrible Terrors have slipped their pen and are hiding around the ring while a Gronckle lobs fireballs.",
                outro = "Gobber counts the Terrors twice and frowns. \"Well. Nobody's been eaten. Is that... a first?\"",
                lose = "The Terrors scatter into the village. Gobber is not pleased.",
                rescue = new[] { "terror", "terror", "terror" }, rescueNames = new[] { "Terror", "Terror", "Terror" },
                itemName = "Terror", goalKind = "pen", goalPos = V(640, 262), goalLabel = "the dragon pen",
                spawn = new[] { V(560, 660), V(720, 660) },
                allies = new[] { "toothless" },
                extras = new[] { "toothless:happy" },
                howTo = new[]
                {
                    "Find the 3 baby Terrors. Gold diamonds show where they're hiding.",
                    "Walk into a Terror and it follows you in a line. You can lead several at once.",
                    "A fireball (orange circle) scares a Terror off the line. Go back and pick it up again.",
                    "Lead them all into the glowing ring at the dragon pen. Keep away from the loose Gronckle.",
                    "Toothless comes along. He blasts the nearest enemy on his own, or press F to make him do it now.",
                },
                banter = new[]
                {
                    L("Hiccup", "He can't fly. One side of his tail fin's gone, and that's my fault. So I'm building him a new one."),
                    L("Crowley", "He took three fish out of your hand and sicked half of one back up for you. I'd call that friendship."),
                    L("Hiccup", "I'm calling him Toothless."),
                    L("Aziraphale", "He has teeth. Rather a lot of them."),
                    L("Hiccup", "Retractable! It's a whole thing.", "grin/talk"),
                    L("Gobber", "Hiccup! Dragon training! Now! And who's this, then?", "surprised/point"),
                    L("Aziraphale", "Assistant instructor. Very qualified. Extensively... ordained.", "worried/chest"),
                    L("Gobber", "Grand. Grab a shield. Mind the Gronckle. Mind the Terrors. Mind everything, really.", "grin/shrug"),
                    L("Astrid", "Is the new instructor hiding behind his shield?", "smug"),
                    L("Aziraphale", "Strategically.", "worried"),
                },
            };
            l3.enemies.Add(new EnemySpec { kind = "chaser", name = "Loose Gronckle", anim = "gronckle", pos = V(1000, 420), speed = 66, reach = 240 });
            l3.obstacles.AddRange(new[]
            {
                Gate(80, 246, 300, "Cells", U.C(110, 104, 96)),
                Gate(470, 252, 340, "Dragon Pen", U.C(118, 112, 102)),
                Gate(900, 246, 300, "Cells", U.C(110, 104, 96)),
                Wall(0, 260, 40, 460, U.C(104, 98, 90)), Wall(1240, 260, 40, 460, U.C(104, 98, 90)),
                Pillar(330, 420), Pillar(950, 420), Pillar(330, 600), Pillar(950, 600),
                ShieldRack(640, 470), Barrel(200, 640), Barrel(1080, 640), Crate(470, 560), Crate(820, 560),
            });
            levels.Add(l3);

            var l4 = new Level
            {
                name = "The Nest", place = "Helheim's Gate", era = "berk", mode = "siege",
                ground = "volcano", mood = "volcano", time = 60, crowleyPower = "snake", hiccupPower = "inferno", dark = 120,
                strikeKind = "fire", strikeEvery = 3f, boss = "reddeath",
                intro = "The Vikings have found the nest, and the nest has found them. The Red Death is awake, Beelzebub has been " +
                        "feeding it, and thralled dragons are swarming the beached longships. Hiccup and Toothless need time.",
                outro = "Toothless dives. The Red Death follows him all the way down, and doesn't pull up. Neither does Beelzebub's investment.",
                lose = "The longships burn. The Vikings will be walking home.",
                itemName = "Dragon", goalKind = "defend", goalPos = V(640, 262), goalLabel = "the longships",
                spawn = new[] { V(560, 340), V(720, 340) },
                siegeHp = 100, siegeEvery = 3.6f, siegeDps = 3.5f,
                minions = new[]
                {
                    new EnemySpec { kind = "demon", name = "Thralled Nadder", anim = "nadder", speed = 70 },
                    new EnemySpec { kind = "demon", name = "Thralled Gronckle", anim = "gronckle", speed = 56, heft = 1.4f },
                    new EnemySpec { kind = "demon", name = "Wild dragon", anim = "raider", speed = 76 },
                },
                bigMinion = new EnemySpec { kind = "demon", name = "Big Nightmare", anim = "raider", speed = 64, big = true, heft = 2.2f },
                allies = Everyone,
                extras = new[] { "toothless:snarl" },
                howTo = new[]
                {
                    "Hold the longships until the clock runs out (60 seconds). If their health hits 0%, you lose.",
                    "Thralled dragons march on the ships and wear them down. Run into them to shove them back.",
                    "Your power and your dragon ally knock them out of the fight. Press F to aim your dragon.",
                    "Beelzebub watches the shore. Being seen costs the ships 6%. Fireballs (orange circles) hurt too.",
                    "Snacks (pink diamonds) patch the ships up by 12%.",
                },
                banter = new[]
                {
                    L("Astrid", "You've been training dragons. In secret. While the rest of us were being set on fire.", "angry/point"),
                    L("Hiccup", "In my defence... no, I've got nothing.", "worried/shrug"),
                    L("Stoick", "You can find the nest. Show me.", "angry/point"),
                    L("Hiccup", "Dad, please. There's something in there. Something huge. They feed it, or it eats them.", "worried/talk"),
                    L("Crowley", "(quietly) Angel. Hear that buzzing?", "worried"),
                    L("Aziraphale", "Flies. An awful lot of flies. I'd know that buzz anywhere."),
                    L("Beelzebub", "You two. Of course it's you two. Do you know how long it takes to fatten up a queen this size?", "angry/point"),
                    L("Crowley", "Couldn't say, my lord. Didn't know you kept pets.", "smug"),
                    L("Fishlegs", "Okay, by my count it's about a hundred and fifty Gronckles long, and I've decided to stop counting.", "worried/talk"),
                    L("Snotlout", "I call dibs on its face!", "grin/fist"),
                },
            };
            l4.enemies.Add(E("watch", "Beelzebub", "beelzebub", V(640, 470), 40, V(420, 470), V(860, 470)));
            l4.obstacles.AddRange(new[]
            {
                Ship(40, 240, 320, "", U.C(170, 60, 50)), Ship(480, 246, 320, "", U.C(200, 190, 160)), Ship(920, 240, 320, "", U.C(60, 90, 140)),
                Lavapool(150, 430, 110, 50), Lavapool(1000, 520, 140, 46), Lavapool(560, 610, 120, 40),
                Boulder(380, 560, 1.2f, U.C(60, 54, 52)), Boulder(860, 380, 1f, U.C(60, 54, 52)), Boulder(1150, 380, 0.9f, U.C(60, 54, 52)),
                Boulder(300, 360, 0.9f, U.C(60, 54, 52)), Boulder(800, 640, 1.1f, U.C(60, 54, 52)),
            });
            levels.Add(l4);

            // ===================================================================== ACT TWO: SOHO
            var l5 = new Level
            {
                name = "A Night Fury in Soho", place = "Soho, rather more than a thousand years later", era = "modern", mode = "escort",
                ground = "street", mood = "soho_day", time = 115, crowleyPower = "bentley", hiccupPower = "inferno",
                intro = "A dragon has turned up in the bookshop with no memory and a bad temper. Michael and Uriel are on the street " +
                        "asking about \"unauthorised fauna\". Three of Toothless's memories are glowing somewhere in Soho.",
                outro = "Back in the bookshop, Toothless sniffs a very old map of Berk, then curls up on the sofa and refuses to move.",
                lose = "Heaven files the dragon under \"unauthorised fauna\". Toothless is taken away.",
                items = new[] { "memory", "memory", "memory" }, itemName = "Memory",
                escortId = "toothless", escortName = "Toothless", escortPos = V(150, 610),
                goalKind = "door", goalPos = V(640, 246), goalLabel = "the bookshop",
                spawn = new[] { V(120, 660), V(190, 660) },
                extras = new[] { "toothless:snarl" },
                howTo = new[]
                {
                    "Collect Toothless's 3 glowing memories around the street. He follows whoever is closest.",
                    "Keep him out of Michael's and Uriel's gaze cones. A red cone means he's been seen: -8 seconds.",
                    "The archangels stop at each corner and look around. Slip past while they're looking the other way.",
                    "With all 3 memories, bring Toothless to the glowing ring at the bookshop door.",
                    "Crowley's Bentley makes you fast and untouchable for a few seconds. Aziraphale's miracle stuns the angels.",
                },
                banter = new[]
                {
                    L("", "Soho. Rather more than a thousand years later."),
                    L("Aziraphale", "Crowley. Crowley, there is a dragon in the shop.", "surprised/point"),
                    L("Crowley", "You've been at the cooking sherry again.", "smug"),
                    L("Aziraphale", "It's eaten a first edition. Well, chewed it. Thoughtfully."),
                    L("Crowley", "...Big? Wings? Looks at you like you owe him fish?"),
                    L("Aziraphale", "You know him?"),
                    L("Crowley", "That's Toothless. He's meant to be in the Hidden World. He's... angel, he doesn't know who we are.", "worried"),
                    L("Aziraphale", "He doesn't seem to know anything. And Michael and Uriel are on the corner asking about \"unauthorised fauna\"."),
                    L("Crowley", "Right. Fine. We've hidden worse in that shop.", "neutral/shrug"),
                    L("Aziraphale", "We have hidden the Archangel Gabriel in that shop.", "worried/chest"),
                    L("Crowley", "Exactly my point.", "grin/point"),
                },
            };
            l5.enemies.Add(E("angel", "Michael", "michael", V(300, 470), 70, V(300, 470), V(300, 620), V(560, 620), V(560, 470)));
            l5.enemies.Add(E("angel", "Uriel", "uriel", V(980, 330), 70, V(980, 330), V(720, 330), V(720, 560), V(980, 560)));
            l5.obstacles.AddRange(SohoShops());
            l5.obstacles.AddRange(new[]
            {
                Phonebox(400, 450), Lamp(250, 530), Lamp(860, 420), Lamp(1080, 520),
                Crate(630, 520), Crate(674, 520), Wall(1000, 610, 160, 20, U.C(96, 112, 70)), Wall(430, 330, 20, 80, U.C(96, 112, 70)),
            });
            levels.Add(l5);

            var l6 = new Level
            {
                name = "The Hidden World", place = "The Hidden World, at the edge of the map", era = "modern", mode = "rescue",
                ground = "cavern", mood = "cavern", time = 120, crowleyPower = "snake", hiccupPower = "inferno", dark = 150,
                caged = true,
                intro = "Hiccup has come looking for Toothless, and found him. But Grimmel the Grisly is hunting the Hidden World with " +
                        "his Deathgrippers, and he has four of the riders' dragons in cages. Shax is paying him.",
                outro = "Four dragons, four very happy riders, and one extremely annoyed dragon hunter with nothing to show for his trouble.",
                lose = "Grimmel's ships sail with the cages still full.",
                rescue = new[] { "stormfly", "meatlug", "hookfang", "barfbelch" },
                rescueNames = new[] { "Stormfly", "Meatlug", "Hookfang", "Barf & Belch" },
                itemName = "Dragon", goalKind = "cave", goalPos = V(640, 262), goalLabel = "the Hidden World gate",
                spawn = new[] { V(120, 660), V(190, 660) },
                allies = new[] { "toothless" },
                howTo = new[]
                {
                    "Find the 4 caged dragons. Gold diamonds show where Grimmel has hidden them.",
                    "Walk into a cage to break it open. The dragon follows you. You can lead several at once.",
                    "Grimmel and his Deathgrippers chase you. If they catch you, you lose 8 seconds. Shax spots you with her gaze.",
                    "Lead all 4 dragons into the glowing ring at the Hidden World gate.",
                    "Toothless comes along. Press F to make him blast whoever is closest.",
                },
                banter = new[]
                {
                    L("Hiccup", "Okay. Hi. You don't know me, but I've been looking for that dragon for a really long time."),
                    L("Crowley", "Hiccup? You're... taller. Older. You've got a beard. Sort of."),
                    L("Hiccup", "And you haven't aged a day. That's not creepy at all.", "smug"),
                    L("Toothless", "(warbles, then knocks Hiccup flat and sits on him)", "happy"),
                    L("Aziraphale", "Oh, he remembers you! How wonderful.", "happy/chest"),
                    L("Hiccup", "Grimmel's found the Hidden World. He's got Stormfly, Meatlug, Hookfang and Barf and Belch in cages.", "angry/fist"),
                    L("Shax", "Mr Crowley. Hell has a contract with Mr Grimmel. Dragons are such useful things in a war.", "smug"),
                    L("Crowley", "Shax. Every time. Every single time.", "angry"),
                    L("Grimmel", "A demon, an angel and a boy who thinks he's a dragon. Do come in. I've got plenty of cages.", "evil/welcome"),
                },
            };
            l6.enemies.Add(new EnemySpec { kind = "chaser", name = "Grimmel", anim = "grimmel", pos = V(1000, 420), speed = 84, reach = 240 });
            l6.enemies.Add(new EnemySpec { kind = "chaser", name = "Deathgripper", anim = "deathgripper", pos = V(400, 380), speed = 74, reach = 220 });
            l6.enemies.Add(new EnemySpec { kind = "chaser", name = "Deathgripper", anim = "deathgripper", pos = V(1100, 620), speed = 74, reach = 220 });
            l6.enemies.Add(E("watch", "Shax", "shax", V(640, 520), 50, V(460, 520), V(820, 520), V(820, 620), V(460, 620)));
            l6.obstacles.AddRange(new[]
            {
                Gate(470, 252, 340, "The Hidden World", U.C(70, 66, 96), true),
                Crystal(120, 300, 1.6f), Crystal(300, 260, 1.2f, U.C(180, 110, 255)), Crystal(960, 270, 1.4f), Crystal(1180, 300, 1.6f, U.C(120, 255, 200)),
                Crystal(260, 480, 1f, U.C(180, 110, 255)), Crystal(1010, 470, 1.1f), Crystal(640, 420, 0.9f, U.C(120, 255, 200)),
                Boulder(380, 650, 1.2f, U.C(70, 70, 90)), Boulder(880, 600, 1.1f, U.C(70, 70, 90)), Boulder(140, 620, 0.9f, U.C(70, 70, 90)),
                Boulder(1160, 520, 0.9f, U.C(70, 70, 90)), Boulder(520, 360, 0.8f, U.C(70, 70, 90)), Boulder(790, 360, 0.8f, U.C(70, 70, 90)),
            });
            levels.Add(l6);

            var l7 = new Level
            {
                name = "Armada", place = "Drago's armada, off the coast", era = "modern", mode = "collect",
                ground = "harbour", mood = "storm", time = 120, crowleyPower = "bentley", hiccupPower = "inferno", dark = 110,
                strikeKind = "bomb", strikeEvery = 2.6f,
                intro = "Drago Bludvist's armada has docked, full of chained dragons, and the Archangel Michael is flying cover for it. " +
                        "One miracle can break every chain at once, but it needs three ingredients: a feather from Heaven, an ember " +
                        "from Hell and a scale from a free dragon.",
                outro = "The chains fall off every dragon in the harbour at once. Drago is left holding a very large, very empty net.",
                lose = "Drago's armada sails with every dragon still in chains.",
                items = new[] { "feather", "ember", "scale" }, itemName = "Ingredient",
                goalKind = "door", goalPos = V(640, 262), goalLabel = "Drago's chains",
                spawn = new[] { V(120, 660), V(190, 660) },
                allies = Everyone,
                extras = new[] { "toothless", "stormfly" },
                howTo = new[]
                {
                    "Collect the angel feather, the demon's ember and the dragon scale (gold diamonds).",
                    "Red circles mean a catapult boulder is on its way. Step out of them.",
                    "Drago and his soldiers chase you. Michael patrols the docks and spots you with her gaze: -8 seconds.",
                    "With all three, go to the glowing ring at Drago's chains, by the flagship.",
                    "Pick a dragon ally on this screen. Press F to make your dragon use its power.",
                },
                banter = new[]
                {
                    L("Astrid", "That's all of them. Thanks, Crowley. You're surprisingly nice, for a demon.", "happy"),
                    L("Crowley", "I am not nice. Take that back.", "angry/point"),
                    L("Snotlout", "Can I be a demon? Is there a form?", "grin/shrug"),
                    L("Crowley", "No."),
                    L("Tuffnut", "Can I be one?"),
                    L("Crowley", "...Honestly, you're halfway there already.", "smug"),
                    L("Ruffnut", "Ha!", "grin/point"),
                    L("Valka", "Ships. Drago's flag. And something white and gold flying over them."),
                    L("Aziraphale", "Oh, no. That's Michael.", "worried"),
                    L("Michael", "Mr Bludvist has offered to bring every dragon on Earth under a single command. Heaven is very fond of command.", "smug/welcome"),
                    L("Drago", "And Heaven brought gifts.", "evil/fist"),
                },
            };
            l7.enemies.Add(new EnemySpec { kind = "chaser", name = "Drago", anim = "drago", pos = V(1050, 400), speed = 58, reach = 260, big = true });
            l7.enemies.Add(new EnemySpec { kind = "chaser", name = "Soldier", anim = "soldier", pos = V(400, 420), speed = 72 });
            l7.enemies.Add(new EnemySpec { kind = "chaser", name = "Soldier", anim = "soldier", pos = V(800, 620), speed = 72 });
            l7.enemies.Add(E("angel", "Michael", "michael", V(300, 560), 66, V(300, 560), V(560, 560), V(560, 380), V(300, 380)));
            l7.obstacles.AddRange(new[]
            {
                Ship(30, 240, 330, "", U.C(60, 56, 52)), Ship(470, 250, 340, "Drago's flagship", U.C(40, 36, 34), true), Ship(920, 240, 330, "", U.C(60, 56, 52)),
                Crate(250, 430), Crate(200, 436), Barrel(700, 430), Barrel(736, 436), Barrel(1080, 560), Crate(1120, 380),
                Catapult(900, 470), Catapult(220, 600), Lamp(460, 520), Lamp(840, 620),
                Fence(600, 560, 140, 18),
            });
            levels.Add(l7);

            var l8 = new Level
            {
                name = "The Alpha and the Omega", place = "Soho, the end of the world (again)", era = "modern", mode = "siege",
                ground = "street", mood = "soho_night", time = 70, crowleyPower = "holywater", hiccupPower = "inferno", dark = 130,
                strikeKind = "ice", strikeEvery = 4f, boss = "bewilderbeast", allyFreeAt = 45f,
                intro = "The Metatron has the Bewilderbeast, and with it the alpha call: every dragon on Earth now answers to Heaven. " +
                        "Bewitched dragons and a mob of Erics are converging on the bookshop. Even Toothless can hear the call.",
                outro = "Toothless roars back at the Bewilderbeast, and this time every dragon in the world listens to him.",
                lose = "The bookshop falls, and the Metatron's call goes out across the whole world.",
                itemName = "Dragon", goalKind = "defend", goalPos = V(640, 250), goalLabel = "the bookshop",
                spawn = new[] { V(560, 330), V(720, 330) },
                siegeHp = 100, siegeEvery = 3.6f, siegeDps = 3.5f,
                minions = new[]
                {
                    new EnemySpec { kind = "demon", name = "Bewitched dragon", anim = "thrall", speed = 72 },
                    new EnemySpec { kind = "demon", name = "Bewitched dragon", anim = "nadder", speed = 70 },
                    new EnemySpec { kind = "demon", name = "Eric", anim = "eric", speed = 64 },
                },
                bigMinion = new EnemySpec { kind = "demon", name = "Deathgripper", anim = "deathgripper", speed = 66, big = true, heft = 2f },
                allies = Everyone,
                extras = new[] { "toothless:snarl" },
                howTo = new[]
                {
                    "Hold the bookshop for 70 seconds. If its health hits 0%, you lose.",
                    "Bewitched dragons and Erics walk at the door. Run into them to shove them back; your power knocks them out.",
                    "Your dragon is under the alpha call and won't help at first. With 45 seconds left it breaks free, faster than ever.",
                    "Ice spikes (blue circles) and the Metatron's gaze both cost the bookshop 6%.",
                    "Crepes (pink diamonds) patch the bookshop up by 12%.",
                },
                banter = new[]
                {
                    L("Aziraphale", "The Metatron asked to see me. He says Heaven doesn't want the dragons gone. It wants them obedient."),
                    L("Crowley", "And?"),
                    L("Aziraphale", "He's got a Bewilderbeast. With its call, every dragon on Earth will answer to whoever holds the leash."),
                    L("Hiccup", "Including Toothless. He's already looking at me like he doesn't know me again.", "sad"),
                    L("Crowley", "He knows you. He's still in there.", "neutral/chest"),
                    L("Aziraphale", "Believe me, I know exactly how that feels.", "sad"),
                    L("Crowley", "(quietly) Yeah. So do I.", "sad"),
                    L("Metatron", "Gentlemen. Let's all be sensible, shall we? Stand aside. Nobody needs to get hurt.", "evil/welcome"),
                    L("Hiccup", "Toothless! Come on, bud. Look at me. Just look at me.", "worried/welcome"),
                },
            };
            l8.enemies.Add(E("angel", "The Metatron", "metatron", V(640, 470), 36, V(420, 470), V(860, 470)));
            l8.obstacles.AddRange(SohoShops());
            l8.obstacles.AddRange(new[]
            {
                Lamp(250, 520), Lamp(1030, 520), Lamp(640, 640), Phonebox(380, 470), Crate(900, 600), Crate(330, 640),
            });
            levels.Add(l8);

            foreach (var lv in levels) if (lv.mode == "siege") lv.items = new string[0];
            return levels;
        }
    }
}
