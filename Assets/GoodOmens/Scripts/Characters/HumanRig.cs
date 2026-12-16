using UnityEngine;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    public enum HairStyle { Quiff, Curls, Mop, LongWavy, Bob, Crop, Swept, Messy, Bald, Fringe, Afro, Updo, Shaggy, Braid, Braids, Dreads }
    public enum HatStyle { None, Fedora, FlatCap, Beret, TopHat, Headband, Helmet, Hood }
    public enum CoatStyle { None, Jacket, Long, Robe, Tunic }
    public enum NeckWear { None, Tie, BowTie, Cravat, Scarf, Bow, Ruffle, Collar }
    public enum GlassesStyle { None, Shades, Round }
    public enum ShoeStyle { Shoe, Pointed, Boot, Sandal, Trainer }
    public enum IdlePose { Relaxed, Pockets, Clasped, Hunched, Behind, Carry, Reach }
    public enum Brows { Neutral, Arched, Worried, Angry }
    public enum Gait { Normal, Swagger, Prim, March, Shamble, Skip }

    /// <summary>Costume, build and manner for a procedural person.</summary>
    public class HumanLook
    {
        public string id;
        public bool sculpt;    // one smooth sculpted body and head (SdfModel) instead of jointed parts
        public float height = 1.8f, build = 1f, headWidth = 0.8f, belly, jaw = 0.6f, cheek = 0.5f, chin = 0.5f, smile;
        public bool skinnyTie, belt, doubleBreasted;
        public bool beard, stole;       // a full beard; a stole draped over one shoulder (bordered with trimTex)
        public float coatLength = 1f;   // scales a long coat's skirts (greatcoats reach the calf)
        public Texture2D trimTex;       // a patterned border on the lapels, cuffs, front edges and hem   // a long thin tie hanging loose; a belt with a silver buckle
        public float glance;   // -1..1: eyes looking to the character's right (-) or left (+)
        public bool female, child;
        public Color skin = C(240, 204, 178), hair = Color.black, brow = Color.black, eyes = C(60, 50, 40), lips = C(170, 104, 98);
        public Color shirt = Color.white, vest = Color.white, coat = Color.gray, trousers = Color.gray, shoes = Color.black;
        public Color neckColor = Color.black, sash = Color.clear, hatColor = C(28, 28, 32), hatBand = C(64, 24, 26);
        public Texture2D shirtTex, vestTex, coatTex, neckTex;
        public HairStyle hairStyle;
        public HatStyle hat;
        public CoatStyle coatStyle;
        public NeckWear neck;
        public GlassesStyle glasses;
        public ShoeStyle shoeStyle;
        public IdlePose idle;
        public Brows brows;
        public Gait gait;
        public bool showVest, vestButtons, watchChain, halo, box, lantern, stubble, tattoo, flies, pinkyRing, snakeEyes,
                    highCollar, bareLegs, rosy, gloves, lapels = true;

        // Viking kit (sculpted figures)
        public bool furVest;            // a shaggy sleeveless fur vest, open at the front
        public Color fur = C(118, 86, 56);
        public bool furBoots;           // fur wrapped round the tops of the boots
        public bool skirt;              // the coat colour is only the skirt (a studded leather skirt over a shirt)
        public bool studs;              // metal studs on the skirt
        public bool shoulderPads;       // leather pads on the shoulders
        public int helmetHorns;         // 0 none, 1 short, 2 long, 3 curled ram's horns
        public bool noseGuard;          // a nose guard on the helmet
        public bool pegLeg;             // a metal prosthetic in place of the left foot and shin
        public bool freckles;
        public bool goatee;             // a scruffy tuft of beard on the chin
        public bool flightSuit;         // Hiccup's later dragon-riding armour: layered leather plates, a pauldron, straps
        public bool hookHand;           // an iron hook in place of the left hand
    }

    /// <summary>
    /// A jointed figure (hips, legs with knees, spine, arms with elbows, head) built from smooth lofted meshes,
    /// with a procedural walk/run cycle in the character's own manner, blended with a personality idle pose.
    /// </summary>
    public partial class HumanRig : ProcRig
    {
        HumanLook L;
        float H, legLen, thighLen, shinLen, hh;
        Transform hips, spine, neck, head;
        readonly Transform[] leg = new Transform[2], knee = new Transform[2], foot = new Transform[2];
        readonly Transform[] arm = new Transform[2], elbow = new Transform[2];
        Transform[] flies;
        Transform haloT;
        float haloY;
        float phase, w, wVel;

        public override float Height => H;

        // ------------------------------------------------------------------ the cast
        // The Good Omens cast uses the same looks as the Season 2 game. Each figure is a stand-in that you can
        // replace with a model of your own in Good Omens > Edit Cast.
        static readonly string[] Sculpted =
        {
            "crowley", "aziraphale", "michael", "uriel", "metatron", "shax", "beelzebub", "hastur", "eric",
            "hiccup", "astrid", "fishlegs", "snotlout", "ruffnut", "tuffnut", "valka", "grimmel", "drago", "viking", "soldier",
            "gobber", "stoick",
        };

        /// <summary>True for every person the game has a look for (the story scenes skip anyone else).</summary>
        public static bool Known(string id) =>
            id != null && (System.Array.IndexOf(Sculpted, id) >= 0 || id.StartsWith("crowley") || id.StartsWith("aziraphale"));

        /// <summary>Everyone with a sculpted look, for building them all up front behind a loading screen.</summary>
        public static string[] Everyone => (string[])Sculpted.Clone();

        public static HumanLook LookFor(string id)
        {
            var l = Look(id);
            l.id = id;
            l.sculpt = id != null && (System.Array.IndexOf(Sculpted, id) >= 0 || id.StartsWith("crowley") || id.StartsWith("aziraphale"));
            return l;
        }

        static HumanLook Look(string id)
        {
            var cloth = Tex.Cloth;
            var knit = Tex.Knit;
            switch (id)
            {
                // ================================================================ Good Omens (as in the Season 2 game)
                case "crowley":
                case "crowley_ancient":
                case "crowley_1827":
                case "crowley_1941":
                {
                    // tall, lean, all in black, round dark glasses, tousled crimson hair, snakeskin boots and a slouch
                    var l = new HumanLook
                    {
                        height = 1.86f, build = 0.86f, headWidth = 0.76f, jaw = 0.5f, cheek = 0.9f, chin = 0.68f, smile = 0.22f,
                        skin = C(236, 206, 186), hair = C(150, 46, 36), brow = C(84, 30, 28), eyes = C(232, 190, 40), lips = C(170, 116, 110),
                        snakeEyes = true, shirt = C(16, 16, 18), vest = C(54, 52, 52), showVest = true, vestButtons = true, coat = C(24, 26, 34), coatTex = cloth,
                        trousers = C(52, 56, 64), shoes = C(104, 92, 76), shoeStyle = ShoeStyle.Pointed, neck = NeckWear.Tie,
                        neckColor = C(92, 92, 98), skinnyTie = true, belt = true, hairStyle = HairStyle.Quiff, coatStyle = CoatStyle.Jacket, glasses = GlassesStyle.Round,
                        idle = IdlePose.Pockets, brows = Brows.Arched, gait = Gait.Swagger, tattoo = true,
                    };
                    if (id != "crowley") { l.skinnyTie = false; l.belt = false; }
                    if (id == "crowley_ancient")
                    {
                        // the time of Job: long red waves and a full red beard, a striped headband, dark glasses,
                        // a long charcoal woven robe with red-and-black striped bands down the front
                        l.hairStyle = HairStyle.LongWavy; l.beard = true; l.coatStyle = CoatStyle.Robe; l.coat = C(44, 44, 48); l.coatTex = cloth;
                        l.hat = HatStyle.Headband; l.hatColor = C(150, 40, 30); l.hatBand = C(26, 20, 20);
                        l.trimTex = Tex.Tartan(C(140, 34, 28), C(24, 20, 20), C(176, 70, 40));
                        l.sash = Color.clear; l.glasses = GlassesStyle.Shades; l.shoeStyle = ShoeStyle.Sandal; l.bareLegs = true;
                        l.neck = NeckWear.None; l.showVest = false; l.idle = IdlePose.Clasped; l.lapels = false;
                    }
                    else if (id == "crowley_1827")
                    {
                        // Edinburgh: tall black top hat, round dark glasses, a long dark greatcoat with a high collar to the shins,
                        // dark waistcoat, a black stock with a glint of red, black gloves and boots
                        l.hairStyle = HairStyle.Swept; l.hat = HatStyle.TopHat; l.hatColor = C(16, 16, 18); l.hatBand = C(10, 10, 12);
                        l.coatStyle = CoatStyle.Long; l.coatLength = 1.35f; l.coat = C(40, 30, 28); l.highCollar = true;
                        l.vest = C(92, 24, 30); l.vestButtons = true; l.neck = NeckWear.Cravat; l.neckColor = C(18, 16, 18);
                        l.glasses = GlassesStyle.Round; l.shoeStyle = ShoeStyle.Boot; l.shoes = C(14, 12, 14); l.trousers = C(26, 24, 26);
                        l.gloves = true; l.idle = IdlePose.Relaxed;
                    }
                    else if (id == "crowley_1941")
                    {
                        // the Blitz: wide-brimmed black fedora, round dark glasses, a broad-shouldered black double-breasted
                        // pinstripe suit, grey shirt and a red tie
                        l.hairStyle = HairStyle.Swept; l.hat = HatStyle.Fedora; l.hatColor = C(16, 16, 18); l.hatBand = C(10, 10, 12);
                        l.coatStyle = CoatStyle.Jacket; l.coat = C(22, 22, 26); l.coatTex = Tex.Pinstripe; l.doubleBreasted = true;
                        l.showVest = false; l.shirt = C(118, 122, 128); l.neckColor = C(150, 24, 34); l.trousers = C(22, 22, 26);
                        l.shoeStyle = ShoeStyle.Shoe; l.shoes = C(14, 14, 16); l.idle = IdlePose.Pockets;
                    }
                    return l;
                }
                case "aziraphale":
                case "aziraphale_ancient":
                case "aziraphale_1827":
                case "aziraphale_1941":
                {
                    // fluffy white-blond curls, soft face with a sideways glance, camel coat over a waistcoat, tartan bow tie
                    var l = new HumanLook
                    {
                        height = 1.76f, build = 1.1f, belly = 0.7f, headWidth = 0.82f, jaw = 0.74f, cheek = 0.6f, chin = 0.45f, smile = 0.3f,
                        glance = -0.2f,
                        skin = C(242, 210, 192), hair = C(248, 242, 222), brow = C(196, 172, 136), eyes = C(110, 150, 150), lips = C(196, 126, 118),
                        rosy = true, shirt = C(192, 212, 230), vest = C(150, 124, 100), showVest = true, vestButtons = true, watchChain = true,
                        coat = C(220, 204, 174), coatTex = cloth, trousers = C(104, 102, 98), shoes = C(112, 70, 44),
                        neck = NeckWear.BowTie, neckColor = C(150, 152, 160),
                        neckTex = Tex.Tartan(C(168, 170, 176), C(104, 108, 122), C(214, 214, 218)),
                        hairStyle = HairStyle.Curls, coatStyle = CoatStyle.Long, idle = IdlePose.Clasped, brows = Brows.Arched,
                        gait = Gait.Prim, pinkyRing = true,
                    };
                    if (id == "aziraphale_ancient")
                    {
                        // the time of Job: a long cream robe with full sleeves, a gold cord at the waist, a gold collar,
                        // and a stole over one shoulder bordered in gold
                        l.coatStyle = CoatStyle.Robe; l.coat = C(240, 230, 210); l.sash = C(204, 160, 70); l.shoeStyle = ShoeStyle.Sandal;
                        l.bareLegs = true; l.neck = NeckWear.Collar; l.showVest = false; l.watchChain = false; l.lapels = false;
                        l.stole = true; l.trimTex = null; l.pinkyRing = false;
                    }
                    else if (id == "aziraphale_1941")
                    {
                        // the Blitz: cream fedora with a golden band, a long camel overcoat, cream waistcoat with the watch chain,
                        // pale blue shirt, blue check bow tie, dark olive trousers
                        l.hat = HatStyle.Fedora; l.hatColor = C(222, 210, 186); l.hatBand = C(222, 160, 40);
                        l.coat = C(214, 190, 154); l.coatLength = 1.35f; l.vest = C(214, 204, 182); l.shirt = C(186, 208, 232);
                        l.trousers = C(64, 60, 46); l.neckColor = C(150, 164, 190);
                        l.neckTex = Tex.Tartan(C(176, 188, 206), C(92, 110, 150), C(226, 228, 232));
                    }
                    else if (id == "aziraphale_1827")
                    {
                        // Edinburgh: pale grey top hat, a long camel greatcoat bordered in tartan, a tartan stock,
                        // cream waistcoat and breeches, tan boots
                        var trim = Tex.Tartan(C(150, 118, 70), C(52, 78, 58), C(176, 74, 44));
                        l.hat = HatStyle.TopHat; l.hatColor = C(200, 190, 170); l.hatBand = C(150, 136, 110);
                        l.coat = C(196, 168, 122); l.coatLength = 1.3f; l.trimTex = trim;
                        l.vest = C(234, 222, 192); l.vestTex = null; l.shirt = C(248, 244, 234); l.trousers = C(234, 226, 206);
                        l.neck = NeckWear.Cravat; l.neckColor = C(150, 118, 70); l.neckTex = trim;
                        l.shoeStyle = ShoeStyle.Boot; l.shoes = C(168, 112, 62);
                    }
                    return l;
                }
                case "michael":
                    // auburn hair with a heavy blunt fringe, grey double-breasted suit, cream pussy-bow blouse, red lips
                    return new HumanLook
                    {
                        female = true, height = 1.74f, build = 0.95f, headWidth = 0.76f, jaw = 0.5f, cheek = 0.8f, chin = 0.55f, smile = -0.1f,
                        skin = C(238, 208, 190), hair = C(112, 50, 30), brow = C(80, 40, 28), eyes = C(112, 120, 96), lips = C(168, 32, 48),
                        shirt = C(244, 236, 220), coat = C(150, 144, 138), coatTex = cloth, trousers = C(140, 134, 128), shoes = C(30, 30, 34),
                        neck = NeckWear.Bow, neckColor = C(244, 236, 220), hairStyle = HairStyle.Fringe, coatStyle = CoatStyle.Jacket,
                        halo = true, idle = IdlePose.Behind, brows = Brows.Arched, gait = Gait.March,
                    };
                case "uriel":
                    // short natural hair, taupe suit, cream ruffled high-necked blouse
                    return new HumanLook
                    {
                        female = true, height = 1.74f, build = 0.92f, headWidth = 0.76f, jaw = 0.55f, cheek = 0.85f, chin = 0.5f, smile = -0.05f,
                        skin = C(104, 66, 46), hair = C(26, 20, 18), brow = C(24, 18, 16), eyes = C(48, 32, 24), lips = C(122, 72, 64),
                        shirt = C(238, 226, 196), coat = C(142, 128, 114), coatTex = cloth, trousers = C(132, 120, 108), shoes = C(40, 34, 30),
                        neck = NeckWear.Ruffle, neckColor = C(238, 226, 196), hairStyle = HairStyle.Afro, coatStyle = CoatStyle.Jacket,
                        halo = true, idle = IdlePose.Behind, brows = Brows.Neutral, gait = Gait.March, glance = 0.6f,
                    };
                case "shax":
                    // 1940s: dark rolled curls under a tilted red felt hat with a feather, plum coat, patterned scarf,
                    // black leather gloves, red lips
                    return new HumanLook
                    {
                        female = true, height = 1.72f, build = 0.94f, headWidth = 0.76f, jaw = 0.55f, cheek = 0.9f, chin = 0.5f, smile = 0.2f,
                        skin = C(238, 212, 198), hair = C(34, 24, 22), brow = C(40, 28, 24), eyes = C(92, 128, 140), lips = C(150, 24, 40),
                        hat = HatStyle.Beret, hatColor = C(150, 30, 44), hatBand = C(96, 20, 34),
                        shirt = C(70, 30, 44), coat = C(96, 30, 54), coatTex = cloth, trousers = C(40, 28, 34), shoes = C(20, 18, 20),
                        neck = NeckWear.Scarf, neckColor = C(150, 84, 92), neckTex = Tex.Brocade,
                        hairStyle = HairStyle.Updo, coatStyle = CoatStyle.Long, gloves = true,
                        brows = Brows.Arched, gait = Gait.March,
                    };
                case "eric":
                    return new HumanLook
                    {
                        height = 1.74f, build = 0.92f, headWidth = 0.8f, jaw = 0.6f, smile = 0.8f,
                        skin = C(206, 198, 166), hair = C(90, 68, 48), brow = C(80, 60, 42), eyes = C(200, 170, 40),
                        shirt = C(150, 140, 120), coat = C(78, 92, 64), coatTex = cloth, trousers = C(62, 60, 54), shoes = C(40, 34, 28),
                        hairStyle = HairStyle.Messy, coatStyle = CoatStyle.Jacket, flies = true, stubble = true,
                        idle = IdlePose.Hunched, gait = Gait.Normal,
                    };
                // ---------------------------------------------------------------- Good Omens, not in the Season 2 game
                case "metatron":
                    // the voice of God: an elderly man, neat short white hair, clean-shaven, a cream suit and a pale gold tie
                    return new HumanLook
                    {
                        height = 1.78f, build = 0.95f, headWidth = 0.8f, jaw = 0.6f, cheek = 0.5f, chin = 0.5f, smile = 0.25f,
                        skin = C(236, 210, 192), hair = C(236, 234, 228), brow = C(220, 218, 210), eyes = C(110, 130, 150), lips = C(170, 120, 110),
                        shirt = C(246, 244, 238), coat = C(226, 218, 200), coatTex = cloth, coatStyle = CoatStyle.Jacket,
                        trousers = C(214, 206, 188), shoes = C(120, 96, 70), neck = NeckWear.Tie, neckColor = C(206, 176, 100),
                        hairStyle = HairStyle.Crop, halo = true, idle = IdlePose.Behind, brows = Brows.Neutral, gait = Gait.Prim,
                    };
                case "beelzebub":
                    // the Lord of the Flies: pale, short dark hair, a black coat with gold trim, a gold circlet, a cloud of flies
                    return new HumanLook
                    {
                        height = 1.66f, build = 0.86f, headWidth = 0.76f, jaw = 0.5f, cheek = 0.9f, chin = 0.5f, smile = -0.3f,
                        skin = C(226, 212, 204), hair = C(26, 22, 24), brow = C(24, 20, 22), eyes = C(150, 40, 40), lips = C(130, 80, 86),
                        shirt = C(30, 26, 30), coat = C(30, 26, 32), coatTex = cloth, coatStyle = CoatStyle.Robe, sash = C(200, 160, 60), lapels = false,
                        shoes = C(20, 18, 20), hat = HatStyle.Headband, hatColor = C(206, 166, 60), hatBand = C(120, 90, 30),
                        hairStyle = HairStyle.Messy, flies = true, idle = IdlePose.Behind, brows = Brows.Angry, gait = Gait.March,
                    };
                case "hastur":
                    // a Duke of Hell in a very bad Viking disguise: grubby, sallow, a dented helmet on lank hair
                    return new HumanLook
                    {
                        height = 1.8f, build = 0.95f, headWidth = 0.78f, jaw = 0.55f, cheek = 0.7f, smile = -0.6f, stubble = true,
                        skin = C(200, 196, 160), hair = C(60, 56, 46), brow = C(50, 46, 40), eyes = C(170, 150, 60), lips = C(120, 96, 90),
                        shirt = C(90, 92, 84), coat = C(96, 90, 80), coatTex = cloth, coatStyle = CoatStyle.Tunic, lapels = false,
                        trousers = C(62, 60, 56), shoes = C(40, 36, 30), shoeStyle = ShoeStyle.Boot,
                        hat = HatStyle.Helmet, hatColor = C(96, 92, 86), hatBand = C(70, 60, 50), noseGuard = true,
                        hairStyle = HairStyle.LongWavy, idle = IdlePose.Hunched, brows = Brows.Angry, gait = Gait.Shamble,
                    };

                // ================================================================ How to Train Your Dragon
                case "hiccup":
                    // as in How to Train Your Dragon 2: taller and leaner, shaggy auburn hair, green eyes, a little stubble on
                    // the chin; his dragon-riding armour of dark leather (layered plates over the chest, a big pauldron on the
                    // left shoulder, straps and buckles, gauntlets), dark trousers, a boot and his metal prosthetic leg
                    return new HumanLook
                    {
                        height = 1.82f, build = 0.86f, headWidth = 0.78f, jaw = 0.55f, cheek = 0.6f, chin = 0.66f, smile = 0.35f,
                        skin = C(238, 206, 182), hair = C(116, 64, 34), brow = C(96, 56, 32), eyes = C(84, 140, 70), lips = C(184, 120, 108),
                        shirt = C(58, 50, 44), coat = C(74, 56, 44), coatStyle = CoatStyle.Tunic, coatLength = 0.7f, lapels = false, belt = true,
                        flightSuit = true, gloves = true, freckles = true, pegLeg = true, stubble = true,
                        trousers = C(52, 44, 38), shoes = C(48, 36, 28), shoeStyle = ShoeStyle.Boot,
                        hairStyle = HairStyle.Shaggy, idle = IdlePose.Relaxed, brows = Brows.Neutral, gait = Gait.Normal,
                    };
                case "astrid":
                    // a blonde braid over her left shoulder and a side fringe, a brown headband, blue eyes; a blue shirt with
                    // leather shoulder pads, a studded leather skirt over leggings, fur-topped boots
                    return new HumanLook
                    {
                        female = true, height = 1.7f, build = 0.92f, headWidth = 0.76f, jaw = 0.5f, cheek = 0.8f, chin = 0.55f, smile = 0.1f,
                        skin = C(242, 214, 194), hair = C(234, 202, 122), brow = C(176, 136, 80), eyes = C(70, 120, 176), lips = C(184, 110, 104),
                        shirt = C(62, 112, 150), coat = C(76, 58, 44), coatStyle = CoatStyle.Tunic, skirt = true, studs = true, shoulderPads = true,
                        belt = true, lapels = false, trousers = C(104, 86, 64), shoes = C(110, 82, 56), shoeStyle = ShoeStyle.Boot,
                        furBoots = true, fur = C(150, 120, 88),
                        hat = HatStyle.Headband, hatColor = C(116, 74, 46), hatBand = C(92, 58, 36),
                        hairStyle = HairStyle.Braid, idle = IdlePose.Relaxed, brows = Brows.Arched, gait = Gait.March,
                    };
                case "fishlegs":
                    // big and gentle, short blond hair under a helmet with two little horns; an olive-brown tunic under a fur vest
                    return new HumanLook
                    {
                        height = 1.9f, build = 1.32f, belly = 0.7f, headWidth = 0.86f, jaw = 0.8f, cheek = 0.5f, chin = 0.4f, smile = 0.5f,
                        skin = C(242, 210, 188), hair = C(226, 194, 120), brow = C(200, 164, 98), eyes = C(80, 110, 130),
                        shirt = C(112, 104, 62), coat = C(112, 104, 62), coatStyle = CoatStyle.Tunic, belt = true, lapels = false,
                        furVest = true, fur = C(136, 100, 62), furBoots = true,
                        trousers = C(88, 70, 50), shoes = C(84, 62, 40), shoeStyle = ShoeStyle.Boot,
                        hat = HatStyle.Helmet, hatColor = C(150, 148, 140), hatBand = C(104, 90, 70), helmetHorns = 1,
                        hairStyle = HairStyle.Crop, idle = IdlePose.Clasped, brows = Brows.Worried, gait = Gait.Normal,
                    };
                case "snotlout":
                    // the show-off: short and stocky, black hair, a helmet with curling ram's horns, a red-brown tunic and fur vest
                    return new HumanLook
                    {
                        height = 1.66f, build = 1.18f, headWidth = 0.82f, jaw = 0.85f, cheek = 0.45f, chin = 0.7f, smile = 0.6f,
                        skin = C(236, 202, 176), hair = C(34, 28, 24), brow = C(30, 24, 22), eyes = C(80, 90, 110),
                        shirt = C(124, 52, 40), coat = C(124, 52, 40), coatStyle = CoatStyle.Tunic, belt = true, lapels = false,
                        furVest = true, fur = C(92, 70, 50), furBoots = true,
                        trousers = C(72, 58, 46), shoes = C(60, 46, 34), shoeStyle = ShoeStyle.Boot,
                        hat = HatStyle.Helmet, hatColor = C(140, 136, 128), hatBand = C(96, 84, 66), helmetHorns = 3,
                        hairStyle = HairStyle.Crop, idle = IdlePose.Behind, brows = Brows.Arched, gait = Gait.Swagger,
                    };
                case "ruffnut":
                case "tuffnut":
                {
                    // the twins: lanky, long pale-blond hair (Ruffnut in braids, Tuffnut in dreadlocks), horned helmets, fur vests
                    // Tuffnut: a bit taller and broader, a squarer jaw, thick dreadlocks and a scruffy chin beard
                    bool ruff = id == "ruffnut";
                    return new HumanLook
                    {
                        female = ruff, height = ruff ? 1.74f : 1.8f, build = ruff ? 0.84f : 0.94f, headWidth = ruff ? 0.76f : 0.8f,
                        jaw = ruff ? 0.5f : 0.75f, cheek = 0.5f, chin = ruff ? 0.5f : 0.68f, smile = ruff ? 0.3f : 0.9f,
                        goatee = !ruff, stubble = !ruff,
                        skin = C(236, 208, 184), hair = C(236, 218, 158), brow = C(206, 186, 128), eyes = C(110, 130, 90),
                        shirt = ruff ? C(96, 108, 86) : C(128, 106, 74), coat = ruff ? C(96, 108, 86) : C(128, 106, 74),
                        coatStyle = CoatStyle.Tunic, belt = true, lapels = false, furVest = true, fur = C(104, 80, 56),
                        trousers = C(80, 70, 58), shoes = C(56, 42, 30), shoeStyle = ShoeStyle.Boot, furBoots = true,
                        hat = HatStyle.Helmet, hatColor = C(132, 130, 124), hatBand = C(92, 80, 64), helmetHorns = 2,
                        hairStyle = ruff ? HairStyle.Braids : HairStyle.Dreads, idle = ruff ? IdlePose.Behind : IdlePose.Hunched,
                        brows = ruff ? Brows.Arched : Brows.Neutral, gait = Gait.Skip,
                    };
                }
                case "valka":
                    // the dragon rescuer: long auburn braids, a slate-green armoured coat with a fur mantle
                    return new HumanLook
                    {
                        female = true, height = 1.75f, build = 0.9f, headWidth = 0.76f, jaw = 0.52f, cheek = 0.85f, chin = 0.55f, smile = 0.15f,
                        skin = C(234, 204, 184), hair = C(120, 62, 38), brow = C(100, 56, 36), eyes = C(84, 124, 104), lips = C(170, 104, 98),
                        shirt = C(86, 84, 76), coat = C(66, 76, 74), coatStyle = CoatStyle.Long, coatLength = 1.3f, lapels = false,
                        furVest = true, fur = C(84, 72, 60), trousers = C(62, 58, 54), shoes = C(56, 46, 38), shoeStyle = ShoeStyle.Boot, furBoots = true,
                        hairStyle = HairStyle.Braids, idle = IdlePose.Behind, brows = Brows.Neutral, gait = Gait.Prim,
                    };
                case "gobber":
                    // the blacksmith: big and round, a bald head under a horned helmet, a huge braided blond moustache,
                    // a peg leg and a hook for a hand, a leather apron over his tunic
                    return new HumanLook
                    {
                        height = 1.86f, build = 1.4f, belly = 1f, headWidth = 0.86f, jaw = 0.9f, cheek = 0.5f, chin = 0.45f, smile = 0.6f, beard = true,
                        skin = C(232, 194, 166), hair = C(214, 182, 110), brow = C(196, 164, 98), eyes = C(80, 100, 120),
                        shirt = C(130, 104, 70), coat = C(98, 70, 48), coatStyle = CoatStyle.Tunic, belt = true, lapels = false,
                        furVest = true, fur = C(110, 84, 58), pegLeg = true, hookHand = true,
                        trousers = C(84, 74, 60), shoes = C(60, 46, 34), shoeStyle = ShoeStyle.Boot, furBoots = true,
                        hat = HatStyle.Helmet, hatColor = C(140, 136, 128), hatBand = C(96, 84, 66), helmetHorns = 2,
                        hairStyle = HairStyle.Bald, idle = IdlePose.Relaxed, brows = Brows.Arched, gait = Gait.Shamble,
                    };
                case "stoick":
                    // the chief: enormous, a vast braided red beard, a horned helmet, a fur cloak over a green-brown tunic
                    return new HumanLook
                    {
                        height = 2.08f, build = 1.5f, belly = 0.5f, headWidth = 0.9f, jaw = 0.95f, cheek = 0.5f, chin = 0.6f, smile = -0.2f, beard = true,
                        skin = C(230, 190, 160), hair = C(170, 70, 34), brow = C(150, 62, 30), eyes = C(80, 110, 90),
                        shirt = C(96, 92, 62), coat = C(96, 92, 62), coatStyle = CoatStyle.Tunic, belt = true, lapels = false,
                        furVest = true, fur = C(96, 76, 56), furBoots = true,
                        trousers = C(80, 66, 52), shoes = C(56, 42, 30), shoeStyle = ShoeStyle.Boot,
                        hat = HatStyle.Helmet, hatColor = C(130, 128, 124), hatBand = C(90, 78, 62), helmetHorns = 2,
                        hairStyle = HairStyle.LongWavy, idle = IdlePose.Behind, brows = Brows.Angry, gait = Gait.March,
                    };
                case "viking":
                    // a lookout or hunter with a lantern: broad, bearded, a horned iron helmet, a wool tunic and a fur vest
                    return new HumanLook
                    {
                        height = 1.84f, build = 1.25f, belly = 0.3f, headWidth = 0.84f, jaw = 0.8f, smile = -0.3f, beard = true,
                        skin = C(226, 190, 164), hair = C(150, 90, 50), brow = C(130, 80, 44), eyes = C(70, 70, 60),
                        shirt = C(120, 92, 64), coat = C(120, 92, 64), coatTex = knit, coatStyle = CoatStyle.Tunic, belt = true, lapels = false,
                        furVest = true, fur = C(96, 74, 52), furBoots = true,
                        trousers = C(84, 80, 72), shoes = C(60, 46, 34), shoeStyle = ShoeStyle.Boot,
                        hat = HatStyle.Helmet, hatColor = C(130, 130, 132), hatBand = C(90, 80, 70), helmetHorns = 2, noseGuard = true,
                        hairStyle = HairStyle.Messy, lantern = true, idle = IdlePose.Hunched, brows = Brows.Angry, gait = Gait.March,
                    };
                case "soldier":
                    // one of Drago's soldiers: a dark grey tunic, a rusty helmet, a black beard
                    return new HumanLook
                    {
                        height = 1.82f, build = 1.15f, headWidth = 0.8f, jaw = 0.8f, smile = -0.4f, beard = true,
                        skin = C(214, 180, 152), hair = C(30, 26, 24), brow = C(28, 24, 22), eyes = C(60, 50, 40),
                        shirt = C(70, 70, 74), coat = C(70, 70, 74), coatTex = cloth, coatStyle = CoatStyle.Tunic, belt = true, lapels = false,
                        trousers = C(50, 48, 46), shoes = C(40, 34, 30), shoeStyle = ShoeStyle.Boot,
                        hat = HatStyle.Helmet, hatColor = C(120, 90, 70), hatBand = C(70, 60, 50), noseGuard = true,
                        hairStyle = HairStyle.Crop, idle = IdlePose.Hunched, brows = Brows.Angry, gait = Gait.March,
                    };
                case "grimmel":
                    // the dragon hunter: tall and narrow, pale, white hair slicked back, a long near-black coat with a high collar
                    return new HumanLook
                    {
                        height = 1.88f, build = 0.84f, headWidth = 0.74f, jaw = 0.45f, cheek = 0.9f, chin = 0.65f, smile = 0.2f,
                        skin = C(232, 214, 200), hair = C(224, 222, 216), brow = C(204, 200, 194), eyes = C(160, 170, 180), lips = C(150, 110, 106),
                        shirt = C(40, 36, 34), coat = C(50, 42, 38), coatTex = cloth, coatStyle = CoatStyle.Long, coatLength = 1.35f, highCollar = true,
                        trousers = C(30, 28, 26), shoes = C(24, 22, 20), shoeStyle = ShoeStyle.Boot, gloves = true,
                        hairStyle = HairStyle.Swept, idle = IdlePose.Behind, brows = Brows.Arched, gait = Gait.March,
                    };
                case "drago":
                    // the warlord: huge, long black dreadlocks, a black cloak with a shaggy mantle over leather armour
                    return new HumanLook
                    {
                        height = 2.02f, build = 1.38f, headWidth = 0.86f, jaw = 0.95f, cheek = 0.5f, chin = 0.75f, smile = -0.5f, stubble = true,
                        skin = C(150, 110, 84), hair = C(20, 18, 16), brow = C(20, 18, 16), eyes = C(70, 50, 36), lips = C(120, 84, 74),
                        shirt = C(58, 44, 36), coat = C(34, 30, 30), coatStyle = CoatStyle.Long, coatLength = 1.4f, lapels = false,
                        furVest = true, fur = C(40, 34, 30), trousers = C(40, 36, 32), shoes = C(30, 26, 22), shoeStyle = ShoeStyle.Boot, gloves = true,
                        hairStyle = HairStyle.Dreads, idle = IdlePose.Behind, brows = Brows.Angry, gait = Gait.March,
                    };
                default:
                    return new HumanLook { hair = C(90, 60, 40), shirt = C(180, 60, 60), trousers = C(60, 60, 90), hairStyle = HairStyle.Crop };
            }
        }

        public static HumanRig Build(Transform parent, HumanLook look)
        {
            var go = new GameObject("HumanRig");
            go.transform.SetParent(parent, false);
            go.layer = parent ? parent.gameObject.layer : 0;
            var rig = go.AddComponent<HumanRig>();
            rig.L = look;
            rig.Construct();
            rig.Animate(0f);
            return rig;
        }

        static void Limb(Transform pivot, float len, float r0, float r1, Material m, string name = "Limb")
        {
            var rings = new[]
            {
                new Ring(-len - r1 * 0.6f, r1 * 0.55f, r1 * 0.55f), new Ring(-len - r1 * 0.2f, r1, r1),
                new Ring(-len * 0.5f, (r0 + r1) * 0.52f, (r0 + r1) * 0.5f), new Ring(r0 * 0.1f, r0, r0), new Ring(r0 * 0.6f, r0 * 0.6f, r0 * 0.6f),
            };
            MeshPart(pivot, Loft(rings, 14), Vector3.zero, Vector3.one, m, name: name);
        }

        Material Cloth(Color c, Texture2D tex, float smooth, float tile = 3f) =>
            tex != null ? Mats.Tex(tex, c, smooth, new Vector2(tile, tile)) : Mats.Lit(c, smooth);

        // ------------------------------------------------------------------ construction
        void Construct()
        {
            if (L.sculpt) { ConstructSculpted(); return; }
            H = L.height;
            float B = L.build;
            var skinM = Mats.Lit(L.skin, 0.38f);
            var shirtM = Cloth(L.shirt, L.shirtTex, 0.15f, 4f);
            var vestM = Cloth(L.vest, L.vestTex, 0.25f, 2f);
            bool coated = L.coatStyle != CoatStyle.None;
            var coatM = coated ? Cloth(L.coat, L.coatTex, 0.22f) : shirtM;
            var trouserM = Cloth(L.trousers, Tex.Cloth, 0.18f, 3f);
            var hairM = Mats.Lit(L.hair, 0.42f);

            thighLen = 0.235f * H; shinLen = 0.205f * H;
            float footH = 0.035f * H;
            legLen = thighLen + shinLen + footH;
            float T = 0.30f * H, neckLen = 0.04f * H;
            hh = (L.child ? 0.165f : 0.13f) * H;
            float Bs = L.female ? B * 0.88f : B;
            float hipW = 0.05f * H * B;
            float sh = 0.098f * H * Bs, chestW = 0.09f * H * Bs, waistW = (L.female ? 0.066f : 0.077f) * H * B;
            float hipWd = (L.female ? 0.09f : 0.083f) * H * B;
            float chestD = (L.female ? 0.068f : 0.062f) * H * B, waistD = 0.055f * H * B, hipD = 0.06f * H * B;
            float belly = L.belly * 0.03f * H;
            float thighR = 0.036f * H * B, shinR = 0.027f * H * Mathf.Lerp(1f, B, 0.5f);
            float armR = 0.024f * H * Mathf.Lerp(1f, B, 0.6f) * (L.female ? 0.88f : 1f);
            float upper = 0.165f * H, fore = 0.15f * H;

            // ---- hips and legs
            hips = Pivot(transform, V(0, legLen, 0), "Hips");
            MeshPart(hips, Loft(new[] { new Ring(-0.07f * H, hipWd * 0.7f, hipD * 0.8f), new Ring(-0.02f * H, hipWd * 0.95f, hipD), new Ring(0.04f * H, hipWd, hipD) }, 18),
                     Vector3.zero, Vector3.one, L.bareLegs ? skinM : trouserM, name: "Pelvis");
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                leg[i] = Pivot(hips, V(side * hipW, 0, 0), i == 0 ? "LegL" : "LegR");
                var legM = L.bareLegs ? skinM : trouserM;
                Limb(leg[i], thighLen, thighR, shinR * 1.15f, legM, "Thigh");
                knee[i] = Pivot(leg[i], V(0, -thighLen, 0), "Knee");
                Limb(knee[i], shinLen, shinR * 1.1f, shinR * 0.75f, legM, "Shin");
                foot[i] = Pivot(knee[i], V(0, -shinLen, 0), "Foot");
                BuildShoe(foot[i], footH, side);
            }

            // ---- torso
            spine = Pivot(hips, V(0, 0.02f * H, 0), "Spine");
            var torsoRings = new[]
            {
                new Ring(-0.03f * T, hipWd * 0.96f, hipD * 0.95f),
                new Ring(0.14f * T, hipWd, hipD),
                new Ring(0.36f * T, waistW + belly * 0.5f, waistD + belly, belly * 0.6f),
                new Ring(0.56f * T, (waistW + chestW) * 0.5f + belly * 0.3f, (waistD + chestD) * 0.5f + belly * 0.6f, belly * 0.4f),
                new Ring(0.76f * T, chestW, chestD),
                new Ring(0.89f * T, sh, chestD * 0.9f),
                new Ring(0.96f * T, sh * 0.82f, chestD * 0.72f),
                new Ring(1.0f * T, 0.03f * H, 0.028f * H),
            };
            bool robe = L.coatStyle == CoatStyle.Robe || L.coatStyle == CoatStyle.Tunic;
            bool openCoat = L.coatStyle == CoatStyle.Jacket || L.coatStyle == CoatStyle.Long;
            Material torsoM = robe ? coatM : openCoat ? (L.showVest ? vestM : shirtM) : shirtM;
            MeshPart(spine, Loft(torsoRings, 24, 0f, 0.12f), Vector3.zero, Vector3.one, torsoM, name: "Torso");
            float frontZ(float f) => Mathf.Lerp(waistD + belly * 1.6f, chestD, Mathf.InverseLerp(0.36f, 0.76f, f));

            if (openCoat)
            {
                var shell = new Ring[torsoRings.Length - 1];
                for (int k = 0; k < shell.Length; k++)
                {
                    var r = torsoRings[k];
                    shell[k] = new Ring(r.y, r.w * 1.07f + 0.004f * H, r.d * 1.1f + 0.004f * H, r.z);
                }
                MeshPart(spine, Loft(shell, 24, L.showVest ? 62f : 48f, 0.12f), Vector3.zero, Vector3.one, coatM, name: "Jacket");
                if (L.showVest)
                {
                    Part(spine, Sphere, V(0, 0.93f * T, chestD * 0.62f), V(0.034f * H, 0.07f * T, 0.03f * H), shirtM, V(-10f, 0, 0), "ShirtFront");
                    if (L.vestButtons)
                        for (int k = 0; k < 4; k++)
                        {
                            float f = 0.4f + 0.11f * k;
                            Part(spine, Sphere, V(0, f * T, frontZ(f) * 1.03f + 0.002f * H), Vector3.one * 0.011f * H,
                                 Mats.Lit(C(200, 160, 70), 0.85f, 1f), name: "Button");
                        }
                    if (L.watchChain)
                        Part(spine, Cube, V(0.03f * H, 0.47f * T, frontZ(0.47f) * 1.05f), V(0.05f * H, 0.004f * H, 0.003f * H),
                             Mats.Lit(C(220, 180, 70), 0.9f, 1f), V(0, 0, -16f), "WatchChain");
                }
            }
            if (L.sash.a > 0f)
                MeshPart(spine, Loft(new[] { new Ring(0.3f * T, waistW * 1.12f + belly * 0.6f, waistD * 1.16f + belly, belly * 0.6f),
                                             new Ring(0.4f * T, waistW * 1.1f + belly * 0.6f, waistD * 1.14f + belly, belly * 0.6f) }, 20),
                         Vector3.zero, Vector3.one, Mats.Lit(L.sash, 0.3f), name: "Sash");

            // ---- coat skirt / robe, hanging from the hips (open at the front for coats, so legs swing through)
            if (L.coatStyle != CoatStyle.None)
            {
                Ring[] sk;
                float open = 0f;
                float wR = hipWd + belly * 0.3f, dR = hipD + belly * 0.4f;
                switch (L.coatStyle)
                {
                    case CoatStyle.Jacket:
                        sk = new[] { new Ring(-0.075f * H, wR * 1.1f, dR * 1.15f), new Ring(0.045f * H, wR * 1.07f + 0.004f * H, dR * 1.1f + 0.004f * H) };
                        open = 50f;
                        break;
                    case CoatStyle.Long:
                    {
                        float hem = -(thighLen + shinLen * 0.32f);
                        sk = new[] { new Ring(hem, wR * 1.32f, dR * 1.75f), new Ring(-0.2f * H, wR * 1.2f, dR * 1.4f),
                                     new Ring(-0.08f * H, wR * 1.12f, dR * 1.18f), new Ring(0.045f * H, wR * 1.07f + 0.004f * H, dR * 1.1f + 0.004f * H) };
                        open = 34f;
                        break;
                    }
                    case CoatStyle.Robe:
                    {
                        float hem = -(legLen - 0.07f * H);
                        sk = new[] { new Ring(hem, wR * 1.6f, dR * 2.3f), new Ring(-0.26f * H, wR * 1.32f, dR * 1.65f),
                                     new Ring(-0.08f * H, wR * 1.12f, dR * 1.2f), new Ring(0.045f * H, wR * 1.02f, dR * 1.05f) };
                        break;
                    }
                    default:   // tunic
                    {
                        float hem = -(thighLen + 0.05f * H);
                        sk = new[] { new Ring(hem, wR * 1.4f, dR * 1.9f), new Ring(-0.1f * H, wR * 1.15f, dR * 1.3f), new Ring(0.045f * H, wR * 1.02f, dR * 1.05f) };
                        break;
                    }
                }
                MeshPart(hips, Loft(sk, 24, open, 0.05f, open <= 0f), Vector3.zero, Vector3.one, coatM, name: "Skirt");
            }

            // ---- arms
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                arm[i] = Pivot(spine, V(side * (sh - armR * 0.7f), T * 0.9f, 0), i == 0 ? "ArmL" : "ArmR");
                var sleeve = coated ? coatM : shirtM;
                Limb(arm[i], upper, armR * (coated ? 1.18f : 1.05f), armR * 0.98f, sleeve, "UpperArm");
                elbow[i] = Pivot(arm[i], V(0, -upper, 0), "Elbow");
                Limb(elbow[i], fore, armR * (coated ? 1.08f : 0.95f), armR * (coated ? 0.92f : 0.72f), sleeve, "Forearm");
                if (coated && !robe && L.coatStyle != CoatStyle.Tunic)
                    Part(elbow[i], Cylinder, V(0, -fore + 0.005f * H, 0), V(armR * 1.75f, 0.008f * H, armR * 1.75f), shirtM, name: "Cuff");
                var hand = Pivot(elbow[i], V(0, -fore - 0.01f * H, 0), "Hand");
                Part(hand, Sphere, V(0, -0.028f * H, 0.004f * H), V(0.034f * H, 0.056f * H, 0.022f * H), skinM, name: "Palm");
                Part(hand, Capsule, V(-side * 0.014f * H, -0.02f * H, 0.012f * H), V(0.012f * H, 0.02f * H, 0.012f * H), skinM, V(20, 0, side * 30), "Thumb");
                if (L.pinkyRing && i == 1)
                    Part(hand, Sphere, V(0.012f * H, -0.05f * H, 0.004f * H), Vector3.one * 0.008f * H, Mats.Lit(C(222, 180, 56), 0.9f, 1f), name: "Ring");
                if (L.lantern && i == 1) BuildLantern(hand);
            }

            if (L.box)   // the cardboard box Gabriel turned up with
            {
                var card = Mats.Lit(C(196, 156, 104), 0.15f);
                var bx = Pivot(spine, V(0, 0.2f * T, waistD + 0.19f * H * 0.55f), "Box");
                Part(bx, Cube, Vector3.zero, V(0.42f, 0.28f, 0.3f), card, name: "Carton");
                Part(bx, Cube, V(0, 0.142f, 0), V(0.43f, 0.006f, 0.06f), Mats.Lit(C(214, 196, 150), 0.4f), name: "Tape");
                for (int s = -1; s <= 1; s += 2)
                    Part(bx, Cube, V(0, 0.15f, s * 0.11f), V(0.42f, 0.008f, 0.1f), Mats.Lit(C(212, 176, 124), 0.15f), V(s * 25f, 0, 0), "Flap");
                Part(bx, Cube, V(-0.08f, 0.02f, 0.152f), V(0.14f, 0.05f, 0.004f), Mats.Lit(C(40, 40, 40), 0.1f), name: "Label");
            }

            // ---- neck, collar, neckwear
            neck = Pivot(spine, V(0, T * 0.97f, 0), "Neck");
            Part(neck, Cylinder, V(0, neckLen * 0.6f, 0.004f * H), V(0.052f * H, neckLen * 0.75f, 0.054f * H), skinM, name: "NeckSkin");
            if (openCoat || L.coatStyle == CoatStyle.None)
                MeshPart(neck, Loft(new[] { new Ring(0f, 0.033f * H, 0.033f * H), new Ring(0.022f * H, 0.03f * H, 0.031f * H) }, 18, 40f, 0f, false),
                         Vector3.zero, Vector3.one, shirtM, name: "ShirtCollar");
            if (L.highCollar)
                MeshPart(neck, Loft(new[] { new Ring(-0.01f * H, 0.045f * H, 0.044f * H, -0.004f * H), new Ring(0.07f * H, 0.05f * H, 0.048f * H, -0.012f * H) }, 20, 110f, 0f, false),
                         Vector3.zero, Vector3.one, coatM, name: "HighCollar");
            else if (openCoat)
                MeshPart(neck, Loft(new[] { new Ring(-0.012f * H, 0.045f * H, 0.044f * H, -0.004f * H), new Ring(0.025f * H, 0.042f * H, 0.04f * H, -0.008f * H) }, 20, 150f, 0f, false),
                         Vector3.zero, Vector3.one, coatM, name: "CoatCollar");
            BuildNeckwear(T, chestD, frontZ(0.6f), skinM);

            head = Pivot(neck, V(0, neckLen, 0), "Head");
            BuildHead(skinM, hairM);
        }

        void BuildShoe(Transform f, float footH, float side)
        {
            var shoeM = Mats.Lit(L.shoes, 0.6f);
            switch (L.shoeStyle)
            {
                case ShoeStyle.Pointed:
                {
                    var snake = Mats.Tex(Tex.Scales, L.shoes, 0.6f, new Vector2(2, 3));
                    Part(f, Capsule, V(0, -footH * 0.5f, 0.045f * H), V(0.05f * H, 0.085f * H, footH * 1.25f), snake, V(90, 0, 0), "Boot");
                    Part(f, Cylinder, V(0, 0.02f * H, 0.004f * H), V(0.05f * H, 0.03f * H, 0.055f * H), snake, name: "BootShaft");
                    break;
                }
                case ShoeStyle.Boot:
                    Part(f, Capsule, V(0, -footH * 0.5f, 0.035f * H), V(0.055f * H, 0.072f * H, footH * 1.3f), shoeM, V(90, 0, 0), "Boot");
                    Part(f, Cylinder, V(0, 0.075f * H, 0), V(0.058f * H, 0.08f * H, 0.062f * H), shoeM, name: "BootShaft");
                    break;
                case ShoeStyle.Sandal:
                {
                    var skin = Mats.Lit(L.skin, 0.35f);
                    var leather = Mats.Lit(C(120, 80, 46), 0.3f);
                    Part(f, Capsule, V(0, -footH * 0.45f, 0.032f * H), V(0.05f * H, 0.068f * H, footH * 1.1f), skin, V(90, 0, 0), "Foot");
                    Part(f, Cube, V(0, -footH * 0.98f, 0.032f * H), V(0.058f * H, 0.008f * H, 0.15f * H), leather, name: "Sole");
                    Part(f, Cube, V(0, -footH * 0.35f, 0.05f * H), V(0.056f * H, 0.01f * H, 0.016f * H), leather, name: "Strap");
                    break;
                }
                case ShoeStyle.Trainer:
                    Part(f, Capsule, V(0, -footH * 0.42f, 0.035f * H), V(0.062f * H, 0.075f * H, footH * 1.45f), Mats.Lit(L.shoes, 0.35f), V(90, 0, 0), "Trainer");
                    Part(f, Cube, V(0, -footH * 0.95f, 0.035f * H), V(0.064f * H, 0.012f * H, 0.15f * H), Mats.Lit(C(200, 200, 196), 0.3f), name: "Sole");
                    break;
                default:
                    Part(f, Capsule, V(0, -footH * 0.5f, 0.035f * H), V(0.054f * H, 0.072f * H, footH * 1.25f), shoeM, V(90, 0, 0), "Shoe");
                    break;
            }
        }

        void BuildLantern(Transform hand)
        {
            var iron = Mats.Lit(C(40, 36, 32), 0.5f, 0.6f);
            var glow = Mats.Emissive(C(255, 214, 120), new Color(4f, 2.6f, 0.9f));
            var l = Pivot(hand, V(0, -0.06f * H, 0.01f * H), "Lantern");
            Part(l, Cylinder, V(0, -0.02f * H, 0), V(0.006f * H, 0.02f * H, 0.006f * H), iron, name: "Handle");
            Part(l, Cube, V(0, -0.075f * H, 0), V(0.07f * H, 0.012f * H, 0.07f * H), iron, name: "Top");
            Part(l, Cube, V(0, -0.115f * H, 0), V(0.055f * H, 0.07f * H, 0.055f * H), glow, name: "Glass");
            Part(l, Cube, V(0, -0.155f * H, 0), V(0.07f * H, 0.012f * H, 0.07f * H), iron, name: "Base");
            var lg = new GameObject("LanternLight");
            lg.transform.SetParent(l, false);
            lg.transform.localPosition = V(0, -0.11f * H, 0.03f);
            var light = lg.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.72f, 0.35f); light.range = 6f; light.intensity = 3.5f;
            light.shadows = LightShadows.None;
            var fl = lg.AddComponent<Flicker>(); fl.baseIntensity = 3.5f; fl.amount = 0.25f; fl.speed = 6f;
        }

        void BuildNeckwear(float T, float chestD, float midZ, Material skinM)
        {
            var nm = L.neckTex != null ? Mats.Tex(L.neckTex, Color.white, 0.3f, new Vector2(1.5f, 1.5f)) : Mats.Lit(L.neckColor, 0.35f);
            switch (L.neck)
            {
                case NeckWear.Tie:
                    Part(spine, Cube, V(0, 0.92f * T, chestD * 0.98f), V(0.026f * H, 0.035f * H, 0.012f * H), nm, name: "Knot");
                    Part(spine, Cube, V(0, 0.7f * T, Mathf.Lerp(chestD, midZ, 0.5f) * 1.02f + 0.004f * H), V(0.022f * H, 0.38f * T, 0.004f * H), nm, V(-7f, 0, 0), "Tie");
                    break;
                case NeckWear.BowTie:
                    for (int s = -1; s <= 1; s += 2)
                        Part(neck, Cube, V(s * 0.017f * H, 0.006f * H, 0.036f * H), V(0.03f * H, 0.022f * H, 0.012f * H), nm, V(0, 0, s * 12f), "BowTie");
                    Part(neck, Sphere, V(0, 0.006f * H, 0.042f * H), V(0.012f * H, 0.015f * H, 0.01f * H), nm, name: "Knot");
                    break;
                case NeckWear.Cravat:
                    Part(neck, Sphere, V(0, 0.008f * H, 0.03f * H), V(0.06f * H, 0.045f * H, 0.04f * H), nm, name: "Cravat");
                    Part(spine, Sphere, V(0, 0.88f * T, chestD * 0.9f), V(0.045f * H, 0.07f * H, 0.03f * H), nm, name: "CravatFall");
                    break;
                case NeckWear.Scarf:
                    MeshPart(neck, Torus(0.045f * H, 0.016f * H), V(0, 0.01f * H, 0.002f * H), Vector3.one, nm, name: "Scarf");
                    Part(spine, Cube, V(0.03f * H, 0.78f * T, chestD * 1.08f), V(0.04f * H, 0.2f * T, 0.012f * H), nm, V(-6, 0, 6), "ScarfEnd");
                    break;
            }
        }

        // ------------------------------------------------------------------ the head
        void BuildHead(Material skinM, Material hairM)
        {
            float hw = hh * L.headWidth * 0.9f;               // actual head width
            var headScale = V(hw / 0.8f, hh, hh * 0.83f);
            var origin = V(0, -0.12f * hh, 0.02f * hh);       // the chin hangs a little below the top of the neck
            Vector3 F(float x, float f, float z) => origin + V(x, f * hh, z);
            MeshPart(head, Head(L.jaw, L.cheek, L.chin), origin, headScale, skinM, name: "Face");

            var white = Mats.Lit(C(245, 242, 236), 0.6f);
            var iris = Mats.Lit(L.eyes, 0.85f);
            var pupil = Mats.Lit(C(12, 10, 10), 0.9f);
            var lid = Mats.Lit(L.skin * 0.82f, 0.3f);
            var browM = Mats.Lit(L.brow, 0.2f);
            float ex = 0.2f * hw;
            float fz = 0.335f * hh;                             // the front of the face at eye level
            for (int s = -1; s <= 1; s += 2)
            {
                Part(head, Sphere, F(s * ex, 0.52f, fz - 0.03f * hh), V(0.13f * hh, 0.08f * hh, 0.06f * hh), white, name: "Eye");
                float gx = s * ex + L.glance * 0.045f * hh;     // irises shifted for a sideways look
                Part(head, Sphere, F(gx, 0.52f, fz - 0.005f * hh), V(0.065f * hh, 0.07f * hh, 0.03f * hh), iris, name: "Iris");
                if (L.snakeEyes) Part(head, Cube, F(gx, 0.52f, fz + 0.01f * hh), V(0.012f * hh, 0.06f * hh, 0.01f * hh), pupil, name: "Slit");
                else Part(head, Sphere, F(gx, 0.52f, fz + 0.005f * hh), V(0.03f * hh, 0.035f * hh, 0.015f * hh), pupil, name: "Pupil");
                Part(head, Sphere, F(s * ex, 0.555f, fz - 0.022f * hh), V(0.15f * hh, 0.05f * hh, 0.07f * hh), lid, name: "Lid");
                float tilt = L.brows == Brows.Angry ? s * 14f : L.brows == Brows.Worried ? -s * 12f : L.brows == Brows.Arched ? s * 9f : 0f;
                float bh = L.brows == Brows.Arched ? 0.645f : 0.63f;
                Part(head, Cube, F(s * ex, bh, fz + 0.005f * hh), V(0.16f * hh, (L.female ? 0.022f : 0.032f) * hh, 0.04f * hh), browM, V(-10, 0, tilt), "Brow");
                Part(head, Sphere, V(s * hw * 0.49f, origin.y + 0.5f * hh, -0.01f * hh), V(0.07f * hh, 0.19f * hh, 0.13f * hh), skinM, name: "Ear");
                if (L.rosy)
                    Part(head, Sphere, F(s * 0.27f * hw, 0.37f, fz - 0.04f * hh), V(0.11f * hh, 0.07f * hh, 0.05f * hh), Mats.Lit(Color.Lerp(L.skin, C(236, 150, 140), 0.3f), 0.3f), name: "Cheek");
            }
            bool longNose = L.jaw < 0.45f;
            Part(head, Sphere, F(0, 0.42f, fz - 0.005f * hh), V(0.08f * hh, (longNose ? 0.2f : 0.16f) * hh, 0.11f * hh), skinM, name: "Nose");
            Part(head, Sphere, F(0, 0.35f, fz + 0.025f * hh), V(0.075f * hh, 0.06f * hh, 0.07f * hh), skinM, name: "NoseTip");
            var lipM = Mats.Lit(L.lips, L.female ? 0.6f : 0.35f);
            float my = 0.245f, mz = fz - 0.018f * hh;
            for (int s = -1; s <= 1; s += 2)
                Part(head, Cube, F(s * 0.042f * hh, my + L.smile * 0.012f, mz), V(0.09f * hh, (L.female ? 0.03f : 0.022f) * hh, 0.04f * hh), lipM,
                     V(0, s * 8f, s * L.smile * 16f), "Lip");
            Part(head, Sphere, F(0, my - 0.03f, mz - 0.01f * hh), V(0.11f * hh, 0.04f * hh, 0.05f * hh), Mats.Lit(Color.Lerp(L.lips, L.skin, 0.5f), 0.4f), name: "LowerLip");
            if (L.stubble)
                MeshPart(head, FaceShell(L.jaw, L.cheek, L.chin, 0.3f, 0.48f, 0.012f), origin, headScale, Mats.Lit(Color.Lerp(L.skin, L.hair, 0.28f), 0.2f), name: "Stubble");
            if (L.tattoo)
                for (int k = 0; k < 3; k++)
                    Part(head, Cube, V(-hw * 0.47f, origin.y + (0.47f + k * 0.035f) * hh, 0.1f * hh + (k % 2) * 0.012f * hh), V(0.006f * hh, 0.04f * hh, 0.02f * hh),
                         Mats.Lit(C(36, 30, 32), 0.2f), V(0, 0, k % 2 == 0 ? 30f : -30f), "Tattoo");

            switch (L.glasses)
            {
                case GlassesStyle.Shades:
                {
                    var lens = Mats.Lit(C(8, 8, 10), 0.96f, 0.3f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(head, Sphere, F(s * ex * 1.02f, 0.525f, fz + 0.02f * hh), V(0.2f * hh, 0.125f * hh, 0.035f * hh), lens, name: "Lens");
                        Part(head, Cube, V(s * hw * 0.5f, origin.y + 0.55f * hh, 0.14f * hh), V(0.012f * hh, 0.018f * hh, 0.4f * hh), lens, name: "GlassesArm");
                    }
                    Part(head, Cube, F(0, 0.55f, fz + 0.035f * hh), V(0.12f * hh, 0.016f * hh, 0.016f * hh), lens, name: "Bridge");
                    break;
                }
                case GlassesStyle.Round:
                {
                    // large round black lenses in thin silver wire frames
                    var lens = Mats.Lit(C(10, 12, 20), 0.97f, 0.3f);
                    var rim = Mats.Lit(C(178, 178, 186), 0.85f, 1f);
                    float r = 0.095f * hh, lz = fz + 0.035f * hh;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(head, Cylinder, F(s * ex, 0.525f, lz), V(2f * r, 0.006f * hh, 2f * r), lens, V(90, 0, 0), "Lens");
                        MeshPart(head, Torus(r, 0.007f * hh, 32, 6), F(s * ex, 0.525f, lz), Vector3.one, rim, V(90, 0, 0), "Rim");
                        Part(head, Cube, V(s * hw * 0.5f, origin.y + 0.55f * hh, 0.14f * hh), V(0.008f * hh, 0.01f * hh, 0.4f * hh), rim, name: "GlassesArm");
                    }
                    Part(head, Cube, F(0, 0.56f, lz), V(2f * (ex - r) + 0.02f * hh, 0.01f * hh, 0.01f * hh), rim, name: "Bridge");
                    break;
                }
            }

            BuildHair(origin, headScale, hw, hairM);
            BuildHat(F, hw);
            if (L.halo)
            {
                haloT = Pivot(head, F(0, 1.22f, -0.04f * hh), "Halo");
                haloY = haloT.localPosition.y;
                NoShadow(MeshPart(haloT, Torus(0.36f * hh, 0.022f * hh), Vector3.zero, Vector3.one,
                                  Mats.Emissive(C(255, 236, 170), new Color(3.2f, 2.8f, 1.6f)), name: "Ring"));
            }
            if (L.flies)
            {
                flies = new Transform[3];
                var black = Mats.Lit(C(14, 14, 14), 0.6f);
                for (int k = 0; k < 3; k++)
                {
                    flies[k] = Pivot(head, F(0, 0.9f, 0), "Fly");
                    NoShadow(Part(flies[k], Sphere, Vector3.zero, V(0.012f, 0.009f, 0.016f), black, name: "Body"));
                }
            }
        }

        void BuildHair(Vector3 origin, Vector3 scale, float hw, Material hairM)
        {
            float j = L.jaw, c = L.cheek, ch = L.chin;
            var dark = Mats.Lit(L.hair * 0.78f, 0.3f);
            var light = Mats.Lit(Color.Lerp(L.hair, Color.white, 0.12f), 0.45f);
            GameObject Cap(float front, float side, float back, float thick, float lift = 0f, float part = 0f, Material m = null)
                => MeshPart(head, HeadCap(j, c, ch, front, side, back, thick, lift, part), origin, scale, m ?? hairM, name: "Hair");
            Vector3 F(float x, float f, float z) => origin + V(x, f * hh, z);
            switch (L.hairStyle)
            {
                case HairStyle.Quiff:
                    // short at the sides and back, swept up and back off the forehead
                    Cap(0.78f, 0.56f, 0.3f, 0.08f, 0.04f);
                    Cap(0.8f, 0.7f, 0.55f, 0.115f, 0.06f, 0f, light);   // a fuller, lighter top layer, swept up and back
                    for (int s = -1; s <= 1; s += 2)
                        Part(head, Cube, V(s * hw * 0.475f, origin.y + 0.46f * hh, 0.07f * hh), V(0.035f * hh, 0.2f * hh, 0.09f * hh), dark, name: "Sideburn");
                    // tousled locks on top, pushed up off the forehead and back over the crown
                    {
                        int k = 0;
                        foreach (var (z, f, lean, n) in new[] { (0.24f, 0.86f, -55f, 3), (0.08f, 0.9f, -72f, 4), (-0.1f, 0.86f, -85f, 3) })
                            for (int i = 0; i < n; i++, k++)
                            {
                                float u = n == 1 ? 0f : i / (n - 1f) * 2f - 1f;          // -1..1 across the head
                                var lock_ = Pivot(head, F(u * hw * 0.2f, f - 0.05f * u * u, z * hh), "Tuft");
                                lock_.localRotation = Quaternion.Euler(lean + ((k * 5) % 3 - 1) * 6f, ((k * 7) % 5 - 2) * 6f, -u * 14f);
                                Part(lock_, Sphere, V(0, 0.07f * hh, 0), V(0.24f * hh, 0.32f * hh, 0.12f * hh), k % 2 == 1 ? light : hairM, name: "Lock");
                            }
                    }
                    break;
                case HairStyle.Swept:
                    Cap(0.79f, 0.55f, 0.28f, 0.06f, 0.05f);
                    break;
                case HairStyle.Crop:
                    Cap(0.8f, 0.58f, 0.32f, 0.03f);
                    break;
                case HairStyle.Curls:
                case HairStyle.Mop:
                {
                    bool mop = L.hairStyle == HairStyle.Mop;
                    Cap(mop ? 0.72f : 0.77f, mop ? 0.46f : 0.52f, 0.26f, mop ? 0.1f : 0.07f, 0f, 0f, mop ? dark : hairM);
                    // a cluster of curls over the crown, sides and back, kept off the face; Aziraphale's is a denser,
                    // fluffier cloud with extra height on top
                    var centre = F(0, mop ? 0.64f : 0.66f, -0.05f * hh);
                    float rx = hw * (mop ? 0.53f : 0.56f), ry = (mop ? 0.44f : 0.5f) * hh, rz = 0.48f * hh, size = (mop ? 0.27f : 0.19f) * hh;
                    int k = 0;
                    var rings = mop
                        ? new[] { (10f, 3, 0f), (38f, 9, 0f), (64f, 12, 38f), (88f, 12, 75f) }
                        : new[] { (0f, 1, 0f), (18f, 6, 0f), (34f, 11, 0f), (50f, 15, 0f), (66f, 17, 0f), (82f, 17, 38f), (98f, 14, 70f) };
                    foreach (var (polar, count, skip) in rings)
                        for (int i = 0; i < count; i++)
                        {
                            float az = i * 360f / count + polar * 0.7f;
                            if (skip > 0 && Mathf.Abs(Mathf.DeltaAngle(az, 90f)) < skip) continue;
                            float p = polar * Mathf.Deg2Rad, a = az * Mathf.Deg2Rad;
                            var pos = centre + V(Mathf.Sin(p) * Mathf.Cos(a) * rx, Mathf.Cos(p) * ry, Mathf.Sin(p) * Mathf.Sin(a) * rz);
                            Part(head, Sphere, pos, Vector3.one * size * (0.85f + 0.3f * ((k * 7) % 5) / 4f), (k++ % 3 == 0) ? light : hairM, name: "Curl");
                        }
                    break;
                }
                case HairStyle.LongWavy:
                {
                    Cap(0.8f, 0.36f, 0.2f, 0.06f, 0f, 0.04f);
                    // long waves falling down the back and over the shoulders
                    var back = new[]
                    {
                        new Ring(-0.6f * hh, hw * 0.66f, 0.17f * hh, -0.26f * hh), new Ring(-0.3f * hh, hw * 0.62f, 0.2f * hh, -0.22f * hh),
                        new Ring(0.05f * hh, hw * 0.6f, 0.26f * hh, -0.17f * hh), new Ring(0.4f * hh, hw * 0.56f, 0.3f * hh, -0.12f * hh),
                    };
                    MeshPart(head, Loft(back, 20, 120f, 0.1f, false), origin, Vector3.one, hairM, name: "LongHair");
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = 0; k < 4; k++)
                            Part(head, Sphere, V(s * hw * (0.5f + 0.04f * (k % 2)), origin.y + (0.2f - k * 0.2f) * hh, (-0.02f - k * 0.04f) * hh),
                                 V(0.16f * hh, 0.24f * hh, 0.18f * hh), k % 2 == 0 ? hairM : dark, name: "Wave");
                    break;
                }
                case HairStyle.Bob:
                    Cap(0.7f, 0.16f, 0.12f, 0.075f);
                    Part(head, Capsule, F(0, 0.79f, 0.29f * hh), V(0.12f * hh, hw * 0.44f, 0.1f * hh), hairM, V(0, 0, 90), "Fringe");
                    break;
                case HairStyle.Messy:
                    Cap(0.8f, 0.55f, 0.3f, 0.065f, 0.04f);
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * 30f + 10f, ar = a * Mathf.Deg2Rad;
                        float ring = k % 2 == 0 ? 0.32f : 0.18f;
                        var tuft = Pivot(head, F(Mathf.Sin(ar) * hw * ring, 0.95f, Mathf.Cos(ar) * hh * ring), "Tuft");
                        tuft.localRotation = Quaternion.Euler(Mathf.Cos(ar) * 50f, 0, -Mathf.Sin(ar) * 50f);
                        Part(tuft, Sphere, V(0, 0.04f * hh, 0), V(0.13f * hh, 0.16f * hh, 0.1f * hh), k % 3 == 0 ? dark : hairM, name: "Lock");
                    }
                    break;
            }
        }

        void BuildHat(System.Func<float, float, float, Vector3> F, float hw)
        {
            var hatM = Mats.Tex(Tex.Cloth, L.hatColor, 0.25f, new Vector2(2, 2));
            switch (L.hat)
            {
                case HatStyle.Fedora:
                {
                    var hat = Pivot(head, F(0, 0.86f, -0.03f * hh), "Fedora");
                    hat.localRotation = Quaternion.Euler(-6f, 0, 0);
                    MeshPart(hat, Loft(new[] { new Ring(0f, hw * 0.92f, hh * 0.78f), new Ring(0.012f * hh, hw * 0.92f, hh * 0.78f) }, 28), Vector3.zero, Vector3.one, hatM, name: "Brim");
                    MeshPart(hat, Loft(new[] { new Ring(0f, hw * 0.56f, hh * 0.58f), new Ring(0.2f * hh, hw * 0.5f, hh * 0.54f),
                                               new Ring(0.3f * hh, hw * 0.34f, hh * 0.46f, -0.02f * hh), new Ring(0.33f * hh, hw * 0.1f, hh * 0.32f, -0.03f * hh) }, 24, 0f, 0.15f),
                             Vector3.zero, Vector3.one, hatM, name: "Crown");
                    MeshPart(hat, Loft(new[] { new Ring(0.01f * hh, hw * 0.57f, hh * 0.57f), new Ring(0.08f * hh, hw * 0.555f, hh * 0.555f) }, 24, 0f, 0.15f),
                             Vector3.zero, Vector3.one, Mats.Lit(L.hatBand, 0.3f), name: "Band");
                    break;
                }
                case HatStyle.Beret:
                {
                    // a 1940s felt hat tilted over one eye, with a bow and a long dark feather
                    var hat = Pivot(head, F(0.06f * hh, 0.9f, 0.02f * hh), "Beret");
                    hat.localRotation = Quaternion.Euler(-8f, 0, -16f);
                    MeshPart(hat, Loft(new[] { new Ring(-0.02f * hh, hw * 0.74f, hh * 0.66f), new Ring(0.06f * hh, hw * 0.8f, hh * 0.7f),
                                               new Ring(0.16f * hh, hw * 0.7f, hh * 0.62f), new Ring(0.22f * hh, hw * 0.4f, hh * 0.36f, -0.02f * hh) }, 28, 0f, 0.2f),
                             Vector3.zero, Vector3.one, hatM, name: "Crown");
                    var band = Mats.Lit(L.hatBand, 0.35f);
                    for (int s = -1; s <= 1; s += 2)
                        Part(hat, Sphere, V(-hw * 0.5f + s * 0.07f * hh, 0.08f * hh, 0.42f * hh), V(0.13f * hh, 0.08f * hh, 0.04f * hh), band, V(0, -40, s * 20f), "Bow");
                    var plume = Mats.Lit(C(70, 18, 40), 0.3f);
                    var feather = Pivot(hat, V(-hw * 0.55f, 0.12f * hh, 0.3f * hh), "Feather");
                    feather.localRotation = Quaternion.Euler(-30f, 0, 38f);
                    Part(feather, Capsule, V(0, 0.32f * hh, 0), V(0.05f * hh, 0.34f * hh, 0.015f * hh), plume, name: "Plume");
                    Part(feather, Capsule, V(0.03f * hh, 0.4f * hh, 0.02f * hh), V(0.035f * hh, 0.3f * hh, 0.012f * hh), plume, V(0, 0, -10f), "Plume");
                    break;
                }
                case HatStyle.TopHat:
                {
                    // a tall stovepipe crown, flaring a touch towards the top, on a narrow brim curled at the sides
                    var hat = Pivot(head, F(0, 0.8f, -0.02f * hh), "TopHat");
                    hat.localRotation = Quaternion.Euler(-4f, 0, 0);
                    MeshPart(hat, Loft(new[] { new Ring(0.03f * hh, hw * 0.86f, hh * 0.74f), new Ring(0f, hw * 0.8f, hh * 0.7f),
                                               new Ring(0.012f * hh, hw * 0.8f, hh * 0.7f), new Ring(0.04f * hh, hw * 0.86f, hh * 0.74f) }, 32), Vector3.zero, Vector3.one, hatM, name: "Brim");
                    MeshPart(hat, Loft(new[] { new Ring(0f, hw * 0.6f, hh * 0.56f), new Ring(0.6f * hh, hw * 0.64f, hh * 0.6f),
                                               new Ring(0.62f * hh, hw * 0.62f, hh * 0.58f) }, 28, 0f, 0.1f), Vector3.zero, Vector3.one, hatM, name: "Crown");
                    MeshPart(hat, Loft(new[] { new Ring(0.01f * hh, hw * 0.605f, hh * 0.565f), new Ring(0.08f * hh, hw * 0.61f, hh * 0.57f) }, 28, 0f, 0.1f),
                             Vector3.zero, Vector3.one, Mats.Lit(L.hatBand, 0.3f), name: "Band");
                    break;
                }
                case HatStyle.Headband:
                {
                    // a woven striped band round the brow, over the hair
                    var bandM = Mats.Tex(Tex.Tartan(L.hatColor, L.hatBand, L.hatColor * 1.2f), Color.white, 0.2f, new Vector2(6, 1));
                    MeshPart(head, Torus(hw * 0.555f, 0.036f * hh, 32, 8), F(0, 0.76f, -0.05f * hh), new Vector3(1f, 1.3f, 1.08f), bandM, V(-16, 0, 0), "Headband");
                    break;
                }
                case HatStyle.Helmet:
                {
                    // a plain rounded iron helmet with a riveted band and a nose guard
                    var metal = Mats.Lit(L.hatColor, 0.6f, 0.75f);
                    var hat = Pivot(head, F(0, 0.72f, -0.01f * hh), "Helmet");
                    MeshPart(hat, Loft(new[] { new Ring(0f, hw * 0.6f, hh * 0.58f), new Ring(0.14f * hh, hw * 0.6f, hh * 0.58f),
                                               new Ring(0.3f * hh, hw * 0.48f, hh * 0.47f), new Ring(0.4f * hh, hw * 0.22f, hh * 0.22f),
                                               new Ring(0.43f * hh, hw * 0.04f, hh * 0.04f) }, 28), Vector3.zero, Vector3.one, metal, name: "Dome");
                    MeshPart(hat, Loft(new[] { new Ring(-0.01f * hh, hw * 0.63f, hh * 0.61f), new Ring(0.06f * hh, hw * 0.63f, hh * 0.61f) }, 28),
                             Vector3.zero, Vector3.one, Mats.Lit(L.hatBand, 0.5f, 0.8f), name: "Band");
                    if (L.noseGuard)
                        Part(hat, Cube, V(0, -0.1f * hh, 0.6f * hh), V(0.05f * hh, 0.3f * hh, 0.04f * hh), metal, V(-8, 0, 0), "NoseGuard");
                    if (L.helmetHorns > 0)
                    {
                        var hornM = Mats.Lit(C(226, 214, 186), 0.45f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var root = Pivot(hat, V(s * hw * 0.56f, 0.14f * hh, 0.02f * hh), "HornRoot");
                            switch (L.helmetHorns)
                            {
                                case 1:   // short, stubby, pointing out and up
                                    root.localRotation = Quaternion.Euler(0, 0, -s * 62f);
                                    CurvedHorn(root, 0.22f * hh, 0.07f * hh, 25f, s, hornM);
                                    break;
                                case 2:   // long, sweeping out and up
                                    root.localRotation = Quaternion.Euler(-10f, 0, -s * 70f);
                                    CurvedHorn(root, 0.55f * hh, 0.085f * hh, 55f, s, hornM);
                                    break;
                                default:  // ram's horns curling back and down round the ear
                                    root.localRotation = Quaternion.Euler(-30f, 0, -s * 60f);
                                    CurvedHorn(root, 0.85f * hh, 0.1f * hh, 300f, s, hornM, true);
                                    break;
                            }
                        }
                    }
                    break;
                }
                case HatStyle.Hood:
                {
                    // a deep cloth hood pushed back off the face
                    var hood = Pivot(head, F(0, 0.5f, -0.12f * hh), "Hood");
                    hood.localRotation = Quaternion.Euler(-12f, 0, 0);
                    MeshPart(hood, Loft(new[] { new Ring(-0.3f * hh, hw * 0.7f, hh * 0.62f, -0.06f * hh), new Ring(0f, hw * 0.66f, hh * 0.64f),
                                               new Ring(0.3f * hh, hw * 0.6f, hh * 0.6f), new Ring(0.46f * hh, hw * 0.36f, hh * 0.4f, -0.04f * hh),
                                               new Ring(0.52f * hh, hw * 0.08f, hh * 0.1f, -0.06f * hh) }, 26, 110f), Vector3.zero, Vector3.one, hatM, name: "Hood");
                    break;
                }
                case HatStyle.FlatCap:
                {
                    Part(head, Sphere, F(0, 0.86f, 0.0f), V(hw * 1.14f, 0.24f * hh, hh * 1.04f), hatM, name: "Cap");
                    Part(head, Cube, F(0, 0.8f, 0.42f * hh), V(hw * 0.82f, 0.025f * hh, 0.22f * hh), hatM, V(12, 0, 0), "Peak");
                    break;
                }
            }
        }

        /// <summary>
        /// A tapering horn grown along the parent's +y, bending by `bend` degrees in total (towards +y-to-side for
        /// side = +1/-1). A ram's horn bends backwards (about x) instead of sideways, so it curls round.
        /// </summary>
        static void CurvedHorn(Transform root, float len, float r, float bend, float side, Material m, bool ram = false)
        {
            const int segs = 8;
            float seg = len / segs;
            var at = root;
            for (int k = 0; k < segs; k++)
            {
                float r0 = r * (1f - k / (float)segs * 0.9f), r1 = r * (1f - (k + 1) / (float)segs * 0.9f);
                MeshPart(at, Loft(new[] { new Ring(-r0 * 0.3f, r0, r0), new Ring(seg + r1 * 0.3f, r1, r1) }, 10), Vector3.zero, Vector3.one, m, name: "Horn");
                var next = Pivot(at, V(0, seg, 0), "HornSeg");
                next.localRotation = ram ? Quaternion.Euler(-bend / segs, 0, side * 4f) : Quaternion.Euler(0, 0, side * bend / segs);
                at = next;
            }
        }

        // ------------------------------------------------------------------ animation
        public override void Animate(float dt)
        {
            t += dt;
            float target = Mathf.Clamp01(speed / 2.0f);
            w = dt > 0f ? Mathf.SmoothDamp(w, target, ref wVel, 0.1f, Mathf.Infinity, dt) : target;
            float run = Mathf.Clamp01((speed - 2.6f) / 3f);

            float stride = 1f, armK = 1f, bounce = 1f, sway = 0f, leanK = 1f, hzK = 1f;
            switch (L.gait)
            {
                case Gait.Swagger: stride = 1.12f; armK = 1.25f; sway = 7f; hzK = 0.95f; break;
                case Gait.Prim: stride = 0.8f; armK = 0.55f; leanK = 0.4f; hzK = 1.15f; break;
                case Gait.March: stride = 1f; armK = 0.8f; leanK = 0.3f; break;
                case Gait.Shamble: stride = 0.6f; armK = 0.3f; hzK = 0.75f; leanK = 1.6f; break;
                case Gait.Skip: bounce = 2.2f; hzK = 1.15f; break;
            }
            if (L.coatStyle == CoatStyle.Robe) stride *= 0.7f;
            float hz = (0.9f + Mathf.Min(speed, 8f) * 0.1f) * hzK / Mathf.Lerp(1f, stride, 0.5f);
            if (speed > 0.05f) phase += dt * hz * Mathf.PI * 2f;
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);

            float A = Mathf.Lerp(24f, 38f, run) * w * stride;
            float K = Mathf.Lerp(30f, 85f, run) * w;
            float armA = Mathf.Lerp(20f, 42f, run) * w * armK;
            float elbowRun = Mathf.Lerp(12f, 85f, run);
            float lean = Mathf.Lerp(3f, 11f, run) * w * leanK;

            // the idle pose is part of each character's personality
            float iArm = 0f, iOut = 5f, iElbow = 8f, iElbowZ = 0f, iSpine = 0f, iHead = 0f;
            bool hold = false;
            switch (L.idle)
            {
                case IdlePose.Pockets: iArm = 10f; iOut = 16f; iElbow = 22f; iElbowZ = 34f; iSpine = -7f; iHead = -5f; break;
                case IdlePose.Clasped: iArm = -14f; iOut = 6f; iElbow = 62f; iElbowZ = 58f; iSpine = 2f; iHead = 6f; break;
                case IdlePose.Hunched: iArm = -10f; iOut = 10f; iElbow = 24f; iSpine = 14f; iHead = -12f; break;
                case IdlePose.Behind: iArm = 26f; iOut = 6f; iElbow = 25f; iElbowZ = 65f; iSpine = -3f; iHead = -3f; hold = true; break;
                case IdlePose.Carry: iArm = -26f; iOut = 4f; iElbow = 72f; iSpine = -2f; iHead = 2f; hold = true; break;
                case IdlePose.Reach: iArm = -82f; iOut = 7f; iElbow = 8f; iSpine = 6f; iHead = 10f; hold = true; break;
            }
            if (stunned) { iArm = -10f; iOut = 35f; iElbow = 30f; iElbowZ = 0f; hold = false; }
            float breath = Mathf.Sin(t * 2.2f);
            float ease = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 6f);
            gestureW = Mathf.Lerp(gestureW, gesture != Gesture.None && !stunned ? 1f : 0f, ease);

            // turning to look at someone: mostly the head, a little of the shoulders
            float lookYaw = 0f, lookPitch = 0f;
            if (hasLook)
            {
                var d = transform.InverseTransformPoint(lookAt) - new Vector3(0, H * 0.92f, 0);
                lookYaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -60f, 60f);
                lookPitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -20f, 25f);
            }
            // body language for the mood: hang the head, drop the chin to glower, rear back in surprise
            lookPitch += mood switch
            {
                Mood.Sad => 12f, Mood.Evil => 7f, Mood.Angry => 4f, Mood.Snarl => 6f, Mood.Surprised => -6f, Mood.Smug => -4f, Mood.Worried => 3f, _ => 0f,
            };
            headYaw = Mathf.Lerp(headYaw, lookYaw, ease);
            headPitch = Mathf.Lerp(headPitch, lookPitch, ease);
            float nod = talking ? Mathf.Sin(t * 5.3f) * 2.2f + Mathf.Sin(t * 2.1f) * 1.5f : 0f;
            float idleW = 1f - w;
            float armW = hold ? 0f : w;

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float sg = i == 0 ? 1f : -1f;
                float th = A * s * sg;
                float limp = L.gait == Gait.Shamble && i == 1 ? 0.35f : 1f;
                float kn = 4f + K * Mathf.Max(0f, c * sg) * limp + run * 12f * w;
                leg[i].localRotation = Quaternion.Euler(-th, 0, side * 1.5f);
                knee[i].localRotation = Quaternion.Euler(kn, 0, 0);
                foot[i].localRotation = Quaternion.Euler((th - kn) * 0.5f, 0, 0);
                if (coatTail[i]) coatTail[i].localRotation = Quaternion.Euler(-th * 0.75f, 0, side * (3f + Mathf.Abs(s) * sway * 0.5f * w));
                if (wrist[i]) wrist[i].localRotation = Quaternion.Euler(0, side * Mathf.Lerp(L.idle == IdlePose.Pockets ? 30f : 0f, 0f, w), 0);

                float swing = armA * s * sg;
                float ia = iArm, ie = iElbow, io = iOut, iez = iElbowZ;
                if (L.lantern && i == 1) { ia = -24f; ie = 50f; io = 6f; iez = 0f; }
                float aw = (L.lantern && i == 1) ? 0f : armW;
                float ax = Mathf.Lerp(ia, swing, aw) + breath * 1.2f * idleW, ao = Mathf.Lerp(io, 7f, aw);
                float ae = Mathf.Lerp(ie, elbowRun + Mathf.Max(0f, -swing) * 0.4f, aw), aez = Mathf.Lerp(iez, 0f, aw);
                var gp = GesturePose(i);
                float gw = gestureW * idleW * (L.lantern && i == 1 ? 0f : 1f);
                if (!float.IsNaN(gp.x) && gw > 0.001f)
                {
                    ax = Mathf.Lerp(ax, gp.x, gw); ao = Mathf.Lerp(ao, gp.o, gw);
                    ae = Mathf.Lerp(ae, gp.e, gw); aez = Mathf.Lerp(aez, gp.ez, gw);
                }
                arm[i].localRotation = Quaternion.Euler(ax, 0, side * ao);
                elbow[i].localRotation = Quaternion.Euler(-ae, 0, -side * aez);
            }

            float dip = (1f - Mathf.Cos(Mathf.Abs(A * s) * Mathf.Deg2Rad)) * (thighLen + shinLen);
            float hop = bounce > 1f ? Mathf.Abs(Mathf.Sin(phase)) * 0.025f * H * (bounce - 1f) * w : 0f;
            float y = legLen - dip * 0.85f - run * 0.02f * H * w + breath * 0.002f * H * idleW + hop;
            float roll = sway * s * w;
            hips.localPosition = new Vector3(Mathf.Sin(t * 0.9f) * 0.008f * H * idleW + sway * 0.002f * H * s * w, y, 0);
            hips.localRotation = Quaternion.Euler(0, -s * 6f * w, roll);
            spine.localRotation = Quaternion.Euler(Mathf.Lerp(iSpine, lean, w) + breath * 0.8f * idleW + (mood == Mood.Angry ? 4f : 0f),
                                                   s * 9f * w + headYaw * 0.25f * idleW, -roll * 1.6f);
            float lolling = L.gait == Gait.Shamble ? 14f + Mathf.Sin(t * 1.3f) * 6f : 0f;
            float headSway = Mathf.Sin(t * 0.37f) * 10f * idleW * (hasLook ? 0.2f : 1f);
            var hq = Quaternion.Euler(Mathf.Lerp(iHead, -lean * 0.6f, w) + (headPitch + nod) * idleW, headSway + headYaw * 0.75f * idleW,
                                      lolling + roll * 0.6f + (mood == Mood.Smug || mood == Mood.Evil ? 5f : 0f) * idleW);
            if (stunned) hq *= Quaternion.Euler(Mathf.Sin(t * 7f) * 8f, Mathf.Sin(t * 9f) * 18f, Mathf.Sin(t * 6f) * 12f);
            head.localRotation = hq;

            AnimateFace(dt);
            if (haloT) haloT.localPosition = new Vector3(haloT.localPosition.x, haloY + Mathf.Sin(t * 2f) * 0.02f * hh, haloT.localPosition.z);
            if (flies != null)
                for (int k = 0; k < flies.Length; k++)
                {
                    float a = t * (3f + k) + k * 2.1f;
                    flies[k].localPosition = new Vector3(Mathf.Cos(a) * 0.22f, 0.85f * hh + Mathf.Sin(a * 1.7f) * 0.06f, Mathf.Sin(a) * 0.22f);
                }
        }
    }
}
