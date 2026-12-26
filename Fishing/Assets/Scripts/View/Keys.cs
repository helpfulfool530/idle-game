using UnityEngine;
using UnityEngine.InputSystem;

namespace Fishing.View
{
    /// <summary>What the player's hands ask for during one frame, from the mouse and keyboard or from a script that plays.</summary>
    public struct Keys
    {
        public Vector2 Move, Look;
        public bool Run, Pull, PullDown, PullUp, Raise, RaiseDown, Fast, Zoom;
        public float Wheel;
        public bool Net, Feed, Lamp, Tackle, Journal, Map, BackIn, Use, Deeper, Shallower, Escape, Keep, Release, Closer, Help, Anchor;

        public static float Sensitivity = 1; static float turned, idle; static bool told;

        public static Keys Read(bool menu)
        {
            var k = new Keys(); var b = Keyboard.current; var m = Mouse.current; if (b == null || m == null) return k;
            k.Escape = b.escapeKey.wasPressedThisFrame; k.Tackle = b.tKey.wasPressedThisFrame; k.Journal = b.jKey.wasPressedThisFrame; k.Map = b.mKey.wasPressedThisFrame; k.Use = b.eKey.wasPressedThisFrame; k.Help = b.hKey.wasPressedThisFrame || b.f1Key.wasPressedThisFrame;
            k.Keep = b.kKey.wasPressedThisFrame || b.enterKey.wasPressedThisFrame; k.Release = b.rKey.wasPressedThisFrame; k.Closer = b.vKey.wasPressedThisFrame;
            if (menu) return k;
            k.Move = new Vector2((b.dKey.isPressed ? 1 : 0) - (b.aKey.isPressed ? 1 : 0), (b.wKey.isPressed ? 1 : 0) - (b.sKey.isPressed ? 1 : 0)); if (k.Move.sqrMagnitude > 1) k.Move.Normalize();
            k.Look = m.delta.ReadValue() * (0.055f * Sensitivity); k.Run = k.Fast = b.leftShiftKey.isPressed; k.Zoom = b.vKey.isPressed || m.middleButton.isPressed;
            k.Pull = m.leftButton.isPressed; k.PullDown = m.leftButton.wasPressedThisFrame; k.PullUp = m.leftButton.wasReleasedThisFrame; k.Raise = m.rightButton.isPressed; k.RaiseDown = m.rightButton.wasPressedThisFrame;
            // Whole notches: a wheel that reports parts of one is added up, and three notches in one frame are three. Some systems count a notch as 120. Less than one counts as one as soon as the wheel stands still.
            float w = m.scroll.ReadValue().y; if (Mathf.Abs(w) >= 20) w /= 120; if (w == 0) { if ((idle += Time.unscaledDeltaTime) > 0.2f) { if (Mathf.Abs(turned) > 0.02f && !told) k.Wheel = Mathf.Sign(turned); turned = 0; told = false; } } else { idle = 0; if (w * turned < 0) turned = 0; turned += w; k.Wheel = turned > 0 ? Mathf.Floor(turned + 0.01f) : Mathf.Ceil(turned - 0.01f); turned -= k.Wheel; told |= k.Wheel != 0; }
            k.Net = b.spaceKey.wasPressedThisFrame; k.Feed = b.gKey.wasPressedThisFrame; k.Lamp = b.fKey.wasPressedThisFrame; k.BackIn = b.backspaceKey.wasPressedThisFrame; k.Anchor = b.qKey.wasPressedThisFrame;
            k.Deeper = b.equalsKey.wasPressedThisFrame || b.numpadPlusKey.wasPressedThisFrame || b.xKey.wasPressedThisFrame; k.Shallower = b.minusKey.wasPressedThisFrame || b.numpadMinusKey.wasPressedThisFrame || b.zKey.wasPressedThisFrame;
            return k;
        }
    }
}
