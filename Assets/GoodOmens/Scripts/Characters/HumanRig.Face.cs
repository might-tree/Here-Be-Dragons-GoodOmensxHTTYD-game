using UnityEngine;
using static GoodOmens.Shapes;

namespace GoodOmens
{
    /// <summary>
    /// The moving parts of a sculpted face: brows that lift and knit, upper lids that blink and narrow, eyes that
    /// follow whoever is talking, and a mouth that smiles, frowns, bares its teeth and opens as the character speaks.
    /// </summary>
    public partial class HumanRig
    {
        readonly Transform[] irisT = new Transform[2], pupilT = new Transform[2], browT = new Transform[2], lidT = new Transform[2];
        readonly Vector3[] irisBase = new Vector3[2], pupilBase = new Vector3[2], browBase = new Vector3[2];
        readonly Transform[] cornerT = new Transform[2];
        Transform mouthT, upperLip, lowerLip, innerMouth, teethT;
        Vector3 lowerLipBase, upperLipScale, lowerLipScale;
        bool hasFace;

        // the face's current state, eased towards each mood's targets
        float fSmile, fOpen, fRaise, fTilt, fLid, fAsym, fTeeth, fLookX, fLookY, blinkT, nextBlink = 2f, gestureW, headYaw, headPitch;
        float mouthW = 1f;

        public override Transform HeadBone => head ? head : transform;

        static Mesh lidMesh;

        /// <summary>A dome (the top half of a sphere, radius 1, rising along +y), used as an eyelid.</summary>
        static Mesh LidDome()
        {
            if (lidMesh != null) return lidMesh;
            var rings = new Ring[8];
            for (int k = 0; k < rings.Length; k++)
            {
                float a = k / (rings.Length - 1f) * Mathf.PI * 0.5f;
                float r = Mathf.Max(0.001f, Mathf.Cos(a));
                rings[k] = new Ring(Mathf.Sin(a), r, r);
            }
            lidMesh = Loft(rings, 20);
            return lidMesh;
        }

        float BaseTilt => L.brows == Brows.Angry ? 16f : L.brows == Brows.Worried ? -10f : L.brows == Brows.Arched ? 9f : 0f;

        void BuildFace(Material eyeWhite)
        {
            bool fem = L.female;
            float f = HeadF;
            float ex = 0.145f * hh * f, ey = 0.56f * hh, ez = 0.325f * hh;
            var skinM = SkinM;
            var browM = Mats.Textured(L.brow, 0.3f, ProcTex.Kind.Hair, 1f, 0.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                int e = s < 0 ? 0 : 1;
                float by = (L.brows == Brows.Arched ? 0.69f : 0.68f) * hh;
                var b = Part(head, Sphere, V(s * ex, by, 0.372f * hh), V(0.165f, fem ? 0.024f : 0.034f, 0.046f) * hh, browM, V(0, s * 12f, s * BaseTilt), "Brow");
                NoShadow(b);
                browT[e] = b.transform;
                browBase[e] = b.transform.localPosition;

                // the upper lid: a skin-coloured dome hinged at the eye's centre; tucked up out of sight when the eye is open
                var pivot = Pivot(head, V(s * ex, ey, ez), "Lid");
                NoShadow(MeshPart(pivot, LidDome(), Vector3.zero, V(0.058f, 0.058f, 0.056f) * hh, skinM, name: "UpperLid"));
                lidT[e] = pivot;
            }

            // ---- the mouth
            float lipH = fem ? 1.1f : 1f, fw = fem ? 0.92f : 1f;
            mouthW = (L.smile > 0.8f ? 1.15f : 1f) * fw;
            var lipM = fem ? Mats.Lit(L.lips, 0.6f) : Mats.Lit(Color.Lerp(L.skin, L.lips, 0.55f), 0.5f);
            var lineM = Mats.Lit(Color.Lerp(L.lips, C(50, 20, 20), 0.65f), 0.4f);
            mouthT = Pivot(head, V(0, 0.272f, 0.39f) * hh, "Mouth");
            innerMouth = NoShadow(Part(mouthT, Sphere, V(0, 0, 0.004f) * hh, V(0.1f, 0.01f, 0.03f) * hh, Mats.Lit(C(66, 22, 26), 0.3f), name: "Inside")).transform;
            teethT = NoShadow(Part(mouthT, Sphere, V(0, 0.006f, 0.008f) * hh, V(0.1f, 0.022f, 0.02f) * hh, Mats.Lit(C(244, 240, 228), 0.7f), name: "Teeth")).transform;
            upperLip = NoShadow(Part(mouthT, Sphere, V(0, 0.018f, -0.007f) * hh, V(0.148f * mouthW, 0.036f * lipH, 0.056f) * hh, lipM, name: "UpperLip")).transform;
            lowerLip = NoShadow(Part(mouthT, Sphere, V(0, -0.017f, -0.014f) * hh, V(0.134f * mouthW, 0.04f * lipH, 0.06f) * hh, lipM, name: "LowerLip")).transform;
            upperLipScale = upperLip.localScale;
            lowerLipScale = lowerLip.localScale;
            lowerLipBase = lowerLip.localPosition;
            for (int s = -1; s <= 1; s += 2)
            {
                int e = s < 0 ? 0 : 1;
                cornerT[e] = Pivot(mouthT, V(0, 0, 0.02f) * hh, "Corner");
                NoShadow(Part(cornerT[e], Sphere, V(s * 0.036f * mouthW, 0, 0) * hh, V(0.08f * mouthW, 0.009f, 0.022f) * hh, lineM, name: "MouthLine"));
            }
            hasFace = true;
            nextBlink = 1f + Random.value * 3f;
            AnimateFace(0f);
        }

        /// <summary>The targets for each mood: smile (-1 frown .. 1), mouth open, brow lift (head units), brow tilt
        /// (degrees, + knits them angrily), upper lid (0 open .. 1 shut), lopsidedness, teeth.</summary>
        (float smile, float open, float raise, float tilt, float lid, float asym, float teeth) MoodTargets()
        {
            float baseSmile = Mathf.Clamp(L.smile * 0.5f, -0.4f, 0.4f), bt = BaseTilt;
            switch (mood)
            {
                case Mood.Happy:     return (0.95f, 0.12f, 0.014f, bt - 8f, 0.12f, 0f, 0.6f);
                case Mood.Grin:      return (1f, 0.22f, 0.008f, bt, 0.18f, 0f, 1f);
                case Mood.Evil:      return (0.9f, 0.1f, -0.014f, 22f, 0.38f, 0.5f, 1f);
                case Mood.Angry:     return (-0.7f, 0.04f, -0.02f, 24f, 0.25f, 0f, 0f);
                case Mood.Snarl:     return (-0.4f, 0.22f, -0.022f, 26f, 0.3f, 0.3f, 1f);
                case Mood.Worried:   return (-0.45f, 0.05f, 0.014f, -18f, 0f, 0f, 0f);
                case Mood.Sad:       return (-0.75f, 0f, 0.008f, -20f, 0.32f, 0f, 0f);
                case Mood.Surprised: return (0f, 0.55f, 0.036f, -4f, -0.3f, 0f, 0.4f);
                case Mood.Smug:      return (0.55f, 0f, 0.006f, bt + 6f, 0.32f, 1f, 0f);
                default:             return (baseSmile, 0f, 0f, bt, 0f, L.idle == IdlePose.Pockets ? 0.5f : 0f, 0f);
            }
        }

        void AnimateFace(float dt)
        {
            if (!hasFace) return;
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 10f);
            var m = MoodTargets();
            fSmile = Mathf.Lerp(fSmile, m.smile, k);
            fRaise = Mathf.Lerp(fRaise, m.raise, k);
            fTilt = Mathf.Lerp(fTilt, m.tilt, k);
            fAsym = Mathf.Lerp(fAsym, m.asym, k);
            fTeeth = Mathf.Lerp(fTeeth, m.teeth, k);
            fLid = Mathf.Lerp(fLid, m.lid, k);
            // talking: the jaw works open and shut in syllable-sized beats
            float talk = talking ? 0.12f + 0.55f * Mathf.Clamp01(Noise(t * 7.5f, 3.1f) * 1.6f - 0.35f) : 0f;
            fOpen = Mathf.Lerp(fOpen, Mathf.Max(m.open, talk), dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 22f));

            // blinking
            nextBlink -= dt;
            if (nextBlink <= 0f) { blinkT = 0.16f; nextBlink = 2.2f + Random.value * 3.5f; }
            blinkT -= dt;
            float blink = blinkT > 0f ? Mathf.Sin(Mathf.Clamp01(blinkT / 0.16f) * Mathf.PI) : 0f;
            float close = Mathf.Max(fLid, blink);

            // where the eyes look: at a point in the world, or straight ahead
            float lx = 0f, ly = 0f;
            if (hasLook && head)
            {
                var d = head.InverseTransformPoint(lookAt) - new Vector3(0, 0.56f * hh, 0.3f * hh);
                if (d.z > 0.01f)
                {
                    lx = Mathf.Clamp(Mathf.Atan2(d.x, d.z) / 0.5f, -1f, 1f);
                    ly = Mathf.Clamp(Mathf.Atan2(d.y, d.z) / 0.5f, -1f, 1f);
                }
            }
            fLookX = Mathf.Lerp(fLookX, lx, k);
            fLookY = Mathf.Lerp(fLookY, ly, k);

            for (int e = 0; e < 2; e++)
            {
                float s = e == 0 ? -1f : 1f;
                // a smug look lifts one brow (his right) and lowers the other
                float lift = fRaise + fAsym * (s > 0 ? 0.022f : -0.008f) * (mood == Mood.Smug ? 1f : 0.4f);
                browT[e].localPosition = browBase[e] + new Vector3(0, lift * hh, 0);
                browT[e].localRotation = Quaternion.Euler(0, s * 12f, s * fTilt);
                lidT[e].localRotation = Quaternion.Euler(Mathf.Lerp(-24f, 42f, Mathf.Clamp01(close)), 0, 0);
                lidT[e].gameObject.SetActive(close > 0.04f);
                var look = new Vector3(fLookX * 0.02f * hh, fLookY * 0.012f * hh, 0);
                if (irisT[e]) irisT[e].localPosition = irisBase[e] + look;
                if (pupilT[e]) pupilT[e].localPosition = pupilBase[e] + look * 1.05f;
            }

            // the mouth: corners curl up or down (one more than the other in a smirk); the lower lip drops to open it
            float open = Mathf.Clamp01(fOpen);
            for (int e = 0; e < 2; e++)
            {
                float s = e == 0 ? -1f : 1f;
                float curl = fSmile * 22f + (s > 0 ? fAsym * 12f : -fAsym * 4f);
                cornerT[e].localRotation = Quaternion.Euler(0, 0, s * curl);
                cornerT[e].localPosition = new Vector3(0, (Mathf.Max(0f, fSmile) * 0.004f - open * 0.01f) * hh, 0.02f * hh);
            }
            float widen = 1f + 0.12f * Mathf.Max(0f, fSmile) - 0.15f * open * (mood == Mood.Surprised ? 1f : 0f);
            upperLip.localScale = Vector3.Scale(upperLipScale, new Vector3(widen, 1f, 1f));
            lowerLip.localScale = Vector3.Scale(lowerLipScale, new Vector3(widen * (1f - 0.08f * open), 1f, 1f));
            lowerLip.localPosition = lowerLipBase + new Vector3(0, -open * 0.042f * hh, open * 0.004f * hh);
            mouthT.localRotation = Quaternion.Euler(0, 0, fAsym * 4f);
            bool showInside = open > 0.03f;
            innerMouth.gameObject.SetActive(showInside);
            if (showInside)
            {
                innerMouth.localPosition = new Vector3(0, -open * 0.02f * hh, 0.004f * hh);
                innerMouth.localScale = new Vector3(0.1f * mouthW * widen, Mathf.Max(0.004f, open * 0.058f), 0.03f) * hh;
            }
            bool showTeeth = fTeeth > 0.3f && (open > 0.02f || fSmile > 0.5f);
            teethT.gameObject.SetActive(showTeeth);
            if (showTeeth) teethT.localScale = new Vector3(0.1f * mouthW * widen, 0.022f, 0.02f) * hh;
        }

        /// <summary>Arm poses for gestures, per arm (0 = his left, 1 = his right): raise forward, out to the side,
        /// elbow bend, forearm twist. NaN means the arm keeps its own pose.</summary>
        (float x, float o, float e, float ez) GesturePose(int i)
        {
            bool right = i == 1;
            float wob = Mathf.Sin(t * 2.6f) * 9f, wob2 = Mathf.Sin(t * 3.3f + 1f) * 10f;
            switch (gesture)
            {
                case Gesture.Talk:
                    return right ? (-36f + wob, 14f, 78f + wob2, 12f) : (-12f, 8f, 34f + wob * 0.5f, 0f);
                case Gesture.Point:
                    return right ? (-84f, 4f, 6f, 0f) : (float.NaN, 0, 0, 0);
                case Gesture.Shrug:
                    return (-24f, 26f + wob * 0.2f, 88f, -42f);
                case Gesture.Welcome:
                    return (-58f + wob * 0.3f, 34f, 34f, 0f);
                case Gesture.Chest:
                    return right ? (-30f, -6f, 122f, 34f) : (float.NaN, 0, 0, 0);
                case Gesture.Fist:
                    return right ? (-72f + Mathf.Sin(t * 13f) * 7f, 10f, 124f, 0f) : (float.NaN, 0, 0, 0);
                default:
                    return (float.NaN, 0, 0, 0);
            }
        }
    }
}
