using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GoodOmens
{
    /// <summary>
    /// A story scene acted out in the level itself. Everyone who speaks (and anyone else the level asks for) stands
    /// together in an open spot; the camera cuts line by line between close-ups, over-the-shoulder shots, two-shots
    /// and wide shots; the speaker's mouth moves while their line types out, with an expression and a gesture to
    /// match; everyone else turns to look at them. Enter / Space / click advances, Esc skips the rest.
    /// </summary>
    public class StoryStage
    {
        class Actor
        {
            public string id, name;
            public CharacterVisual v;
            public Mood rest;
            public bool dragon;
            public float scale = 1f;   // dragons: their size, for framing
            public Vector3 Head => v.Head.position;
        }

        enum Shot { Wide, Close, OverShoulder, TwoShot }

        readonly CameraRig rig;
        readonly GameUI ui;
        Transform root;
        readonly List<Actor> cast = new List<Actor>();
        Line[] lines;
        int index;
        Actor speaker, listener;
        Vector3 centre;
        float width, lineT;
        Light key, fill;
        bool snapLight;   // film lighting: a key light that follows whoever is talking, and a soft fill over the group
        Shot lastShot = Shot.Wide;
        int shotCount;

        public bool Active => root != null;

        public StoryStage(CameraRig rig, GameUI ui)
        {
            this.rig = rig;
            this.ui = ui;
        }

        /// <summary>The character id for a speaker's name, or null if there's nobody to show (the narrator).</summary>
        public static string IdFor(string who)
        {
            if (string.IsNullOrEmpty(who)) return null;
            string id = who.ToLowerInvariant().Replace(" ", "").Replace("&", "");
            if (id == "themetatron") id = "metatron";
            return Allies.IsDragon(id) || HumanRig.Known(id) ? id : null;
        }

        static string NameFor(string id) => Allies.IsDragon(id) ? Allies.DragonName(id) : char.ToUpperInvariant(id[0]) + id.Substring(1);

        static bool Villain(string id) =>
            id is "grimmel" or "drago" or "beelzebub" or "shax" or "metatron" or "michael" or "uriel" or "hastur";

        static Color ColourFor(string id) => Villain(id) ? new Color(1f, 0.45f, 0.4f) : id switch
        {
            "crowley" => new Color(1f, 0.6f, 0.52f),
            "aziraphale" => new Color(1f, 0.95f, 0.78f),
            "hiccup" => new Color(0.7f, 0.85f, 1f),
            "toothless" => new Color(0.75f, 0.95f, 0.5f),
            _ => GameUI.Gold,
        };

        // ------------------------------------------------------------------ setting the stage
        /// <summary>Builds the cast for these lines in the level (already built under `parent`) and plays the first line.</summary>
        public void Begin(Level lv, Line[] storyLines, string[] extras, Transform parent, string title)
        {
            End();
            lines = storyLines ?? new Line[0];
            root = new GameObject("Story stage").transform;
            root.SetParent(parent, false);
            float lit = lv.dark > 0 ? 1f : 0.45f;   // night levels need the lights much more
            key = MakeLight("Key light", LightType.Spot, new Color(1f, 0.9f, 0.78f), 7f * lit, 9f);
            key.spotAngle = 50f;
            key.innerSpotAngle = 25f;
            fill = MakeLight("Fill light", LightType.Point, new Color(0.7f, 0.8f, 1f), 2.6f * lit, 14f);

            // who's in it: the speakers in the order they first speak, then anyone else the level wants on stage
            var who = new List<(string id, string mood)>();
            foreach (var l in lines)
            {
                var id = IdFor(l.who);
                if (id != null && who.All(w => w.id != id)) who.Add((id, null));
            }
            foreach (var e in extras ?? new string[0])
            {
                var parts = e.Split(':');
                var id = parts[0];
                string mood = parts.Length > 1 ? parts[1] : null;
                int at = who.FindIndex(w => w.id == id);
                if (at >= 0) who[at] = (id, mood);
                else if (Allies.IsDragon(id) || HumanRig.Known(id)) who.Add((id, mood));
            }

            // the first speakers stand in the middle, later ones out to either side
            var order = new List<(string id, string mood)>();
            for (int i = 0; i < who.Count; i++)
                if (i % 2 == 0) order.Insert(0, who[i]); else order.Add(who[i]);

            float Slot(string id) => Allies.IsDragon(id) ? 1.2f + 1.5f * DragonLook.For(id).size : 1.05f;
            width = order.Sum(o => Slot(o.id));
            var spot = FindSpot(lv, width);
            centre = World3D.W(spot);
            var focus = centre + new Vector3(0, 0, -1.3f);
            float x = -width * 0.5f;
            foreach (var (id, mood) in order)
            {
                float slot = Slot(id);
                float cx = x + slot * 0.5f;
                x += slot;
                bool dragon = Allies.IsDragon(id);
                // a shallow arc, its ends a little closer to the camera; dragons stand a step further back
                var pos = centre + new Vector3(cx, 0, -0.05f * cx * cx + (dragon ? 0.7f : 0f));
                var v = CharacterVisual.Create(root, id);
                var dir = focus - pos; dir.y = 0;
                if (dragon) dir = Quaternion.Euler(0, cx < 0 ? 35f : -35f, 0) * dir;   // side on, so they don't block anyone
                v.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.back));
                SetLayer(v.gameObject, CameraRig.CharacterLayer);
                System.Enum.TryParse(mood ?? "Neutral", true, out Mood rest);
                var a = new Actor { id = id, name = NameFor(id), v = v, rest = rest, dragon = dragon, scale = dragon ? DragonLook.For(id).size : 1f };
                cast.Add(a);
            }

            index = -1;
            speaker = listener = null;
            shotCount = 0;
            if (!string.IsNullOrEmpty(title)) ui.Banner(title, GameUI.Gold, 3.5f);
            Next();
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>An open strip of ground, clear of buildings and props, with room in front of it for the camera.</summary>
        static Vector2 FindSpot(Level lv, float widthM)
        {
            float halfW = widthM * 0.5f * World3D.PX + 24f, front = 3.4f * World3D.PX;
            Vector2 best = new Vector2(Game.W * 0.5f, 520f);
            float bestScore = float.MaxValue;
            for (float y = 380f; y <= 640f; y += 20f)
                for (float x = 280f; x <= Game.W - 280f; x += 40f)
                {
                    float x0 = x - halfW, x1 = x + halfW, y0 = y - 80f, y1 = y + front;
                    int hits = 0;
                    if (lv != null)
                        foreach (var o in lv.obstacles)
                        {
                            if (!o.rect.HasValue) continue;
                            var r = o.rect.Value;
                            if (r.x < x1 && r.x + r.w > x0 && r.y < y1 && r.y + r.h > y0) hits++;
                        }
                    float score = hits * 1000f + Mathf.Abs(x - Game.W * 0.5f) * 0.4f + Mathf.Abs(y - 500f) * 0.6f + (y1 > Game.H + 40f ? 400f : 0f);
                    if (score < bestScore) { bestScore = score; best = new Vector2(x, y); }
                }
            return best;
        }

        Light MakeLight(string name, LightType type, Color col, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.type = type;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Keeps the key light on the speaker's face, from the camera's side and a little above, and the fill on the group.</summary>
        void Light()
        {
            if (!key || !rig.cam) return;
            var target = speaker != null ? speaker.Head : centre + Vector3.up * 1.4f;
            var toCam = rig.cam.transform.position - target; toCam.y = 0;
            if (toCam.sqrMagnitude < 1e-4f) toCam = Vector3.back;
            var dir = Quaternion.Euler(0, 35f, 0) * toCam.normalized;
            float dist = speaker != null && speaker.dragon ? 3f * Mathf.Max(1f, speaker.scale) : 2.2f;
            var want = target + dir * dist + Vector3.up * 1.1f;
            key.transform.position = Vector3.Lerp(key.transform.position, want, snapLight ? 1f : 0.15f);
            snapLight = false;
            key.transform.rotation = Quaternion.LookRotation(target - key.transform.position);
            fill.transform.position = centre + new Vector3(0f, 2.8f, -3.2f - width * 0.3f);
        }

        // ------------------------------------------------------------------ playing it out
        /// <summary>Runs the scene for a frame. Returns true when it's over (the last line was dismissed or Esc was pressed).</summary>
        public bool Tick(float dt)
        {
            if (!Active) return true;
            lineT += dt;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (GameInput.Back()) { End(); return true; }
            if (GameInput.Confirm() || click)
            {
                if (ui.DialogueTyping) ui.FinishTyping();
                else if (!Next()) { End(); return true; }
            }
            Act();
            Light();
            return false;
        }

        /// <summary>Jumps straight to a line (for the screenshot tool).</summary>
        public void JumpTo(int line)
        {
            index = Mathf.Clamp(line, 0, lines.Length) - 1;
            Next();
        }

        /// <summary>Moves on to the next line; false when there are no more.</summary>
        bool Next()
        {
            index++;
            if (index >= lines.Length) return false;
            var line = lines[index];
            lineT = 0f;
            snapLight = true;   // the camera cuts, so the light does too
            var id = IdFor(line.who);
            var next = id != null ? cast.FirstOrDefault(c => c.id == id) : null;
            if (next != null && next != speaker) listener = speaker;
            speaker = next;
            if (speaker != null && (listener == null || listener == speaker))
                listener = cast.Where(c => c != speaker).OrderBy(c => Vector3.Distance(c.v.transform.position, speaker.v.transform.position)).FirstOrDefault();
            Frame(line);
            string name = string.IsNullOrEmpty(line.who) ? "" : line.who;
            ui.ShowDialogue(name, id != null ? ColourFor(id) : GameUI.Gold, line.text,
                            $"{index + 1} / {lines.Length}      Enter / click: next      Esc: skip scene");
            return true;
        }

        (Mood mood, Gesture gesture) ActFor(Line line, Actor a)
        {
            var mood = Mood.Neutral;
            var g = Gesture.None;
            if (!string.IsNullOrEmpty(line.act))
            {
                var parts = line.act.Split('/');
                System.Enum.TryParse(parts[0], true, out mood);
                if (parts.Length > 1) System.Enum.TryParse(parts[1], true, out g);
            }
            else if (line.text.EndsWith("!")) mood = Mood.Happy;
            else if (line.text.StartsWith("(quietly)") || line.text.StartsWith("...")) mood = Mood.Worried;
            if (g == Gesture.None && line.text.Length > 70) g = Gesture.Talk;
            if (a.dragon) g = Gesture.None;
            return (mood, g);
        }

        /// <summary>Everyone's acting for this frame: the speaker talks (while the line types out), the rest look at them.</summary>
        void Act()
        {
            var line = index >= 0 && index < lines.Length ? lines[index] : default;
            bool typing = ui.DialogueTyping;
            foreach (var a in cast)
            {
                if (a == speaker)
                {
                    var (mood, g) = ActFor(line, a);
                    Vector3? look = listener != null ? listener.Head : (Vector3?)null;
                    a.v.Express(mood, typing, g, look);
                }
                else
                {
                    // listeners react a little to what's said: a smile for a joke, a worried look at a threat
                    var mood = a.rest;
                    if (speaker != null && mood == Mood.Neutral && !a.dragon)
                    {
                        var (sm, _) = ActFor(line, speaker);
                        if (Villain(speaker.id) && (sm == Mood.Evil || sm == Mood.Smug || sm == Mood.Angry)) mood = Mood.Worried;
                        else if (sm == Mood.Grin && lineT > 1f) mood = Mood.Happy;
                    }
                    a.v.Express(mood, false, Gesture.None, speaker != null ? speaker.Head : (Vector3?)null);
                }
            }
        }

        // ------------------------------------------------------------------ the camera
        void Frame(Line line)
        {
            float secs = 3f + line.text.Length / 20f;
            var groupLook = centre + Vector3.up * 1.15f;
            if (speaker == null)
            {
                // the narrator: a wide shot of everybody with the level behind them, slowly pushing in
                float back = 6.5f + width * 0.45f;
                var p0 = centre + new Vector3(-0.8f, 2.4f, -back);
                var p1 = centre + new Vector3(0.4f, 2.1f, -back + 1.4f);
                rig.SetShot(p0, groupLook + Vector3.up * 0.4f, p1, groupLook, secs, 45f, true);
                lastShot = Shot.Wide;
                return;
            }

            var (mood, _) = ActFor(line, speaker);
            var head = speaker.Head;
            var other = listener != null ? listener.Head : head + speaker.v.transform.forward;
            var across = other - head; across.y = 0;
            if (across.sqrMagnitude < 0.01f) across = Vector3.right;
            across.Normalize();
            // the side of the line between them that faces the open ground (towards the camera side of the stage)
            var side = Vector3.Cross(Vector3.up, across);
            if (side.z > 0f) side = -side;

            // vary the coverage: close-up, over the shoulder, two-shot; the first line of a scene opens wide
            Shot shot;
            if (index == 0) shot = Shot.Wide;
            else if (mood == Mood.Evil || speaker.dragon) shot = Shot.Close;
            else if (listener == null) shot = Shot.Close;
            else shot = (Shot)(1 + (shotCount % 3));
            if (shot == lastShot && shot != Shot.Close && listener != null) shot = Shot.Close;
            shotCount++;
            lastShot = shot;

            float s = speaker.dragon ? Mathf.Max(1f, speaker.scale * 1.6f) : 1f;
            switch (shot)
            {
                case Shot.Wide:
                {
                    float back = 5.5f + width * 0.4f;
                    var look = Vector3.Lerp(groupLook, head, 0.4f);
                    rig.SetShot(centre + new Vector3(-0.6f, 2.2f, -back), look, centre + new Vector3(0.3f, 1.9f, -back + 1.2f), look, secs, 42f, true);
                    break;
                }
                case Shot.Close:
                {
                    // in front of the speaker and a little to the side, at eye level; a villain is shot from below
                    var face = speaker.v.transform.forward; face.y = 0;
                    var toward = (face.normalized * 0.7f + side * 0.55f).normalized;
                    float d = 1.45f * s;
                    float low = mood == Mood.Evil ? -0.3f : speaker.dragon ? 0.15f : 0.02f;
                    var p0 = head + toward * d + Vector3.up * low;
                    var p1 = head + toward * d * 0.86f + Vector3.up * low;
                    var look = head + Vector3.down * 0.04f * s;
                    rig.SetShot(p0, look, p1, look, secs, 32f, true);
                    break;
                }
                case Shot.OverShoulder:
                {
                    // behind the listener's shoulder, looking past them at the speaker
                    var behind = (listener.Head - head); behind.y = 0;
                    behind.Normalize();
                    float ls = listener.dragon ? Mathf.Max(1f, listener.scale * 1.4f) : 1f;
                    var p0 = listener.Head + behind * 0.75f * ls + side * 0.42f * ls + Vector3.up * 0.12f;
                    var p1 = p0 + side * 0.12f;
                    rig.SetShot(p0, head, p1, head, secs, 36f, true);
                    break;
                }
                default:
                {
                    // a two-shot: both of them, side on
                    var mid = (head + other) * 0.5f;
                    float apart = Vector3.Distance(head, other);
                    var p0 = mid + side * (2.1f + apart * 0.9f) + Vector3.up * 0.25f;
                    var p1 = mid + side * (1.9f + apart * 0.85f) + Vector3.up * 0.2f;
                    rig.SetShot(p0, mid - Vector3.up * 0.1f, p1, mid - Vector3.up * 0.1f, secs, 40f, true);
                    break;
                }
            }
        }

        public void End()
        {
            if (root) Object.Destroy(root.gameObject);
            root = null;
            key = fill = null;
            cast.Clear();
            speaker = listener = null;
            ui.HideDialogue();
        }
    }
}
