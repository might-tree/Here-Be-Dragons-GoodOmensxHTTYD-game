using UnityEngine;
using UnityEngine.InputSystem;

namespace GoodOmens
{
    /// <summary>
    /// Keyboard, mouse and gamepad input via the Input System package, polled directly (no action asset needed).
    /// Solo: WASD or arrows + Space/E/Enter, mouse to look, gamepad 1.
    /// Co-op: player one (Aziraphale or Hiccup) = WASD + E + F (or gamepad 1), Crowley = arrows + Enter + right Ctrl (or gamepad 2).
    /// </summary>
    public static class GameInput
    {
        public enum Slot { Solo, Azi, Crowley }

        static Keyboard K => Keyboard.current;
        static Gamepad Pad(int i) => Gamepad.all.Count > i ? Gamepad.all[i] : null;
        static Gamepad PadFor(Slot s) => Pad(s == Slot.Crowley ? 1 : 0);

        static float Axis(bool neg, bool pos) => (pos ? 1f : 0f) - (neg ? 1f : 0f);

        public static Vector2 Move(Slot s)
        {
            var v = Vector2.zero;
            var k = K;
            if (k != null)
            {
                if (s != Slot.Crowley)
                    v += new Vector2(Axis(k.aKey.isPressed, k.dKey.isPressed), Axis(k.sKey.isPressed, k.wKey.isPressed));
                if (s != Slot.Azi)
                    v += new Vector2(Axis(k.leftArrowKey.isPressed, k.rightArrowKey.isPressed), Axis(k.downArrowKey.isPressed, k.upArrowKey.isPressed));
            }
            var pad = PadFor(s);
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.magnitude > 0.15f) v += stick;
                v += pad.dpad.ReadValue();
            }
            return Vector2.ClampMagnitude(v, 1f);
        }

        public static bool Ability(Slot s)
        {
            var k = K;
            bool hit = false;
            if (k != null)
            {
                switch (s)
                {
                    case Slot.Solo:
                        hit = k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame ||
                              k.numpadEnterKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
                        break;
                    case Slot.Azi:
                        hit = k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                        break;
                    case Slot.Crowley:
                        hit = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
                        break;
                }
            }
            var pad = PadFor(s);
            if (pad != null) hit |= pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame;
            if (s == Slot.Solo && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
                hit |= Mouse.current.leftButton.wasPressedThisFrame;
            return hit;
        }

        /// <summary>Tell your dragon ally to use its power now: F or Q (player two: right Ctrl or /), right-click, gamepad Y.</summary>
        public static bool Command(Slot s)
        {
            var k = K;
            bool hit = false;
            if (k != null)
            {
                if (s != Slot.Crowley) hit = k.fKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame;
                if (s == Slot.Crowley) hit = k.rightCtrlKey.wasPressedThisFrame || k.slashKey.wasPressedThisFrame;
            }
            var pad = PadFor(s);
            if (pad != null) hit |= pad.buttonNorth.wasPressedThisFrame;
            if (s == Slot.Solo && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
                hit |= Mouse.current.rightButton.wasPressedThisFrame;
            return hit;
        }

        /// <summary>Camera look in degrees this frame (x = yaw, y = pitch up).</summary>
        public static Vector2 Look(float dt)
        {
            var v = Vector2.zero;
            var m = Mouse.current;
            if (m != null && Cursor.lockState == CursorLockMode.Locked) v += m.delta.ReadValue() * 0.1f;
            var pad = Pad(0);
            if (pad != null)
            {
                var r = pad.rightStick.ReadValue();
                if (r.magnitude > 0.15f) v += new Vector2(r.x * 170f, r.y * 110f) * dt;
            }
            return v;
        }

        public static float Zoom()
        {
            float z = 0f;
            var m = Mouse.current;
            if (m != null) z = Mathf.Sign(m.scroll.ReadValue().y) * (Mathf.Abs(m.scroll.ReadValue().y) > 0.01f ? 1f : 0f);
            var pad = Pad(0);
            if (pad != null)
            {
                if (pad.rightShoulder.wasPressedThisFrame) z += 1f;
                if (pad.leftShoulder.wasPressedThisFrame) z -= 1f;
            }
            return z;
        }

        static bool KeyDown(params Key[] keys)
        {
            var k = K;
            if (k == null) return false;
            foreach (var key in keys) if (k[key].wasPressedThisFrame) return true;
            return false;
        }

        static bool PadDown(System.Func<Gamepad, bool> f)
        {
            foreach (var p in Gamepad.all) if (f(p)) return true;
            return false;
        }

        public static bool MenuUp() => KeyDown(Key.UpArrow, Key.W) || PadDown(p => p.dpad.up.wasPressedThisFrame);
        public static bool MenuDown() => KeyDown(Key.DownArrow, Key.S) || PadDown(p => p.dpad.down.wasPressedThisFrame);
        public static bool Confirm() => KeyDown(Key.Enter, Key.NumpadEnter, Key.Space) || PadDown(p => p.buttonSouth.wasPressedThisFrame || p.startButton.wasPressedThisFrame);
        public static bool Back() => KeyDown(Key.Escape) || PadDown(p => p.buttonEast.wasPressedThisFrame);
        public static bool Pause() => KeyDown(Key.Escape, Key.P) || PadDown(p => p.startButton.wasPressedThisFrame);
        public static bool Mute() => KeyDown(Key.M);
        public static bool Fullscreen() => KeyDown(Key.F11);
    }
}
