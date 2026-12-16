using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>
    /// Third-person camera. Follow: orbit behind one player (mouse / right stick, scroll to zoom, avoids walls).
    /// Shared: frames both co-op players from above. Orbit and Fixed are for menus. Mode changes glide smoothly.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public enum Mode { Fixed, Orbit, Follow, Shared, Shot }

        public const int CharacterLayer = 2;   // "Ignore Raycast": the camera's wall check skips characters

        public Camera cam;
        public Mode mode { get; private set; } = Mode.Fixed;
        /// <summary>How fast the followed player is moving (m/s), so the camera can swing round behind them.</summary>
        public System.Func<float> TargetSpeed;

        float yaw, pitch = 16f, dist = 6.5f, orbitYaw = 200f, orbitDist = 52f, orbitPitch = 26f;
        Vector3 orbitCenter, fixedPos, fixedLook, focus, focusVel;
        readonly List<Transform> targets = new List<Transform>();
        float shake, blend = 1f, lastLook = -10f, sharedDist = 18f, sharedVel;
        Vector3 fromPos;
        Quaternion fromRot;
        // a film shot: the camera drifts from one framing to another over a few seconds, through a longer lens
        Vector3 shotFrom, shotTo, shotLookFrom, shotLookTo;
        float shotT, shotDur = 1f, fov = 55f;

        /// <summary>The yaw that player movement is relative to.</summary>
        public float Yaw => mode == Mode.Shared ? 0f : yaw;

        void Begin(Mode m, bool snap)
        {
            fromPos = transform.position;
            fromRot = transform.rotation;
            blend = snap ? 1f : 0f;
            mode = m;
            if (m != Mode.Shot) fov = 55f;
        }

        /// <summary>A shot for a story scene: a cut (or a glide when cut is false) to a framing that slowly drifts
        /// from (pos0, look0) to (pos1, look1) over `seconds`.</summary>
        public void SetShot(Vector3 pos0, Vector3 look0, Vector3 pos1, Vector3 look1, float seconds, float lens, bool cut)
        {
            Begin(Mode.Shot, cut);
            shotFrom = pos0; shotTo = pos1; shotLookFrom = look0; shotLookTo = look1;
            shotT = 0f;
            shotDur = Mathf.Max(0.5f, seconds);
            fov = lens;
            if (cut && cam) cam.fieldOfView = lens;
        }

        public void SetFixed(Vector3 pos, Vector3 look, bool snap = false)
        {
            Begin(Mode.Fixed, snap);
            fixedPos = pos;
            fixedLook = look;
        }

        public void SetOrbit(Vector3 center, float distance, float p)
        {
            Begin(Mode.Orbit, false);
            orbitCenter = center;
            orbitDist = distance;
            orbitPitch = p;
        }

        public void SetFollow(Transform t, float startYaw)
        {
            Begin(Mode.Follow, false);
            targets.Clear();
            targets.Add(t);
            yaw = startYaw;
            pitch = 14f;
            focus = t.position + Vector3.up * 1.55f;
            focusVel = Vector3.zero;
        }

        public void SetShared(IEnumerable<Transform> ts)
        {
            Begin(Mode.Shared, false);
            targets.Clear();
            targets.AddRange(ts);
            focus = Centroid() + Vector3.up;
            focusVel = Vector3.zero;
            sharedDist = 14f;
        }

        public void Shake(float s) => shake = Mathf.Max(shake, s);

        Vector3 Centroid()
        {
            var c = Vector3.zero;
            int n = 0;
            foreach (var t in targets) if (t) { c += t.position; n++; }
            return n > 0 ? c / n : World3D.Center;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            bool paused = Time.timeScale == 0f;
            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;

            switch (mode)
            {
                case Mode.Fixed:
                {
                    float tt = Time.unscaledTime;
                    pos = fixedPos + new Vector3(Mathf.Sin(tt * 0.25f) * 0.25f, Mathf.Sin(tt * 0.33f) * 0.1f, 0);
                    rot = Quaternion.LookRotation(fixedLook - pos);
                    break;
                }
                case Mode.Shot:
                {
                    shotT += dt;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shotT / shotDur));
                    pos = Vector3.Lerp(shotFrom, shotTo, k);
                    rot = Quaternion.LookRotation(Vector3.Lerp(shotLookFrom, shotLookTo, k) - pos);
                    break;
                }
                case Mode.Orbit:
                    orbitYaw += 4f * dt;
                    rot = Quaternion.Euler(orbitPitch, orbitYaw, 0);
                    pos = orbitCenter - rot * Vector3.forward * orbitDist;
                    break;
                case Mode.Follow:
                {
                    var t = targets.Count > 0 ? targets[0] : null;
                    if (t == null) break;
                    if (!paused)
                    {
                        var look = GameInput.Look(dt);
                        if (look.sqrMagnitude > 0.0001f) lastLook = Time.unscaledTime;
                        yaw += look.x;
                        pitch = Mathf.Clamp(pitch - look.y, -8f, 65f);
                        float z = GameInput.Zoom();
                        if (z != 0f) dist = Mathf.Clamp(dist - z * 0.8f, 3f, 14f);

                        // gently swing round behind a running player who isn't steering the camera
                        float spd = TargetSpeed != null ? TargetSpeed() : 0f;
                        if (Time.unscaledTime - lastLook > 1.5f && spd > 1f)
                        {
                            float d = Mathf.DeltaAngle(yaw, t.eulerAngles.y);
                            if (Mathf.Abs(d) < 110f) yaw = Mathf.MoveTowardsAngle(yaw, t.eulerAngles.y, 30f * dt * Mathf.Clamp01(spd / 6f));
                        }
                    }
                    focus = Vector3.SmoothDamp(focus, t.position + Vector3.up * 1.55f, ref focusVel, 0.06f, Mathf.Infinity, dt);
                    rot = Quaternion.Euler(pitch, yaw, 0);
                    float dd = dist;
                    if (Physics.SphereCast(focus, 0.3f, -(rot * Vector3.forward), out var hit, dist,
                                           ~(1 << CharacterLayer), QueryTriggerInteraction.Ignore))
                        dd = Mathf.Max(0.8f, hit.distance - 0.05f);
                    pos = focus - rot * Vector3.forward * dd;
                    if (pos.y < 0.3f) pos.y = 0.3f;
                    break;
                }
                case Mode.Shared:
                {
                    var c = Centroid();
                    float spread = 0f;
                    foreach (var a in targets)
                    foreach (var b in targets)
                        if (a && b) spread = Mathf.Max(spread, Vector3.Distance(a.position, b.position));
                    sharedDist = Mathf.SmoothDamp(sharedDist, Mathf.Clamp(8.5f + spread * 0.8f, 8.5f, 26f), ref sharedVel, 0.4f, Mathf.Infinity, dt);
                    focus = Vector3.SmoothDamp(focus, c + Vector3.up, ref focusVel, 0.25f, Mathf.Infinity, dt);
                    rot = Quaternion.Euler(38f, 0f, 0f);
                    pos = focus - rot * Vector3.forward * sharedDist;
                    break;
                }
            }

            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + dt / 1.4f);
                float k = Mathf.SmoothStep(0f, 1f, blend);
                pos = Vector3.Lerp(fromPos, pos, k);
                rot = Quaternion.Slerp(fromRot, rot, k);
            }
            if (shake > 0f && !paused)
            {
                pos += Random.insideUnitSphere * shake * 0.12f;
                shake = Mathf.Max(0f, shake - dt * 4f);
            }
            transform.SetPositionAndRotation(pos, rot);
            if (cam) cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, fov, dt * 40f);
        }
    }
}
