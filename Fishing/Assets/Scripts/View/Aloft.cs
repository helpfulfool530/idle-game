using Fishing.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>
    /// The fish that was landed, hanging free in mid-air, to be looked at from all sides. A small camera far above the lake draws it in an even light, and the picture lies between
    /// the lake and the card. Dragging turns it, the wheel brings it closer, and a double click shows its side again.
    /// </summary>
    public sealed class Aloft
    {
        const int Layer = 31; const float Wide = 20, Far = 3.1f, Nearest = 3.2f, Furthest = 0.75f; static readonly Vector3 stage = new Vector3(0, 950, 0); static readonly Quaternion side = Quaternion.LookRotation(Vector3.left, Vector3.up);

        readonly Game g; readonly Material laid; Camera cam; FishBody fish; RenderTexture drawn; RawImage picture; Image veil; float turned, room = 1; Vector2 pan, anchor; float zoom = 1, wants = 1; Vector3 spin; Quaternion turn = side; bool drags, home; float pressed = -9; Vector2 pressedAt, last;

        /// <summary>Whether the fish hangs in the air, how far it has come up there (0 to 1), and for how long it has been back in the hands.</summary>
        public bool On { get; private set; }
        public float Open { get; private set; }
        public float Since { get; private set; } = 9;

        public Aloft(Game game) { g = game; laid = new Material(Art.Shader("Picture")); }

        public void Look(bool on)
        {
            if (on == On || on && g.Trip.InHand == null) return; On = on; Since = 0; if (!on) { drags = false; return; } var c = g.Trip.InHand; Clear(); turn = side; spin = Vector3.zero; pan = anchor = Vector2.zero; zoom = wants = 1; home = drags = false; pressed = -9;
            fish = new FishBody(c.Kind, c.Weight); fish.Thing.layer = Layer; fish.Studio(); cam = new GameObject("aloft").AddComponent<Camera>(); cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.nearClipPlane = 1; cam.farClipPlane = 8; cam.allowHDR = false; cam.allowMSAA = true; cam.depth = g.Eye.depth - 10; cam.transform.SetPositionAndRotation(stage - Vector3.forward * Far, Quaternion.identity);
            var more = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); more.renderPostProcessing = false; more.renderShadows = false; more.requiresColorOption = more.requiresDepthOption = CameraOverrideOption.Off;
        }

        /// <summary>The fish is gone, kept or let go.</summary>
        public void Gone() { On = false; Open = 0; g.Sky.Blur(0); Clear(); }

        void Clear() { if (fish != null) Object.Destroy(fish.Thing); fish = null; if (cam != null) { cam.targetTexture = null; Object.Destroy(cam.gameObject); } cam = null; if (drawn != null) { drawn.Release(); Object.Destroy(drawn); } drawn = null; }

        /// <summary>Puts the picture under the card. The menu draws its page anew now and then, so this can come at any time.</summary>
        /// <param name="right">What of the screen's right side belongs to the card, in the measure of the page.</param>
        public void Lay(RectTransform page, float right)
        {
            var bl = Vector2.zero; veil = Ui.Panel(page, new Vector2(0.5f, 0.5f), 0, 0, 6000, 3000, Color.clear, false); var o = new GameObject("picture"); float wide = page.rect.width - right; Ui.Place(o, page, bl, 0, 0, wide, page.rect.height); picture = o.AddComponent<RawImage>(); picture.raycastTarget = false; picture.material = laid; room = right; Tint();
        }
        void Tint() { float up = Mathf.SmoothStep(0, 1, Open); if (veil != null) veil.color = new Color(0.015f, 0.03f, 0.035f, 0.50f * up); if (picture == null) return; picture.texture = drawn; picture.enabled = drawn != null && Open > 0; picture.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Open * 1.6f - 0.5f)); picture.rectTransform.anchoredPosition = new Vector2(0, -150 * (1 - up)); }

        public void Step(float dt, RectTransform card)
        {
            Since += dt; float to = On ? 1 : 0; if (Open != to) Open = Mathf.MoveTowards(Open, to, dt / 0.42f); if (Open <= 0) { if (fish != null) { g.Sky.Blur(0); Clear(); } Tint(); return; } if (fish == null) return; g.Sky.Blur(Mathf.SmoothStep(0, 1, Open));
            // As large as its part of the screen, to the pixel.
            float scale = Screen.height / 1080f; int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width - room * scale)), h = Screen.height; if (drawn == null || drawn.width != w || drawn.height != h) { if (drawn != null) { cam.targetTexture = null; drawn.Release(); Object.Destroy(drawn); } drawn = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, name = "aloft" }; cam.targetTexture = drawn; }
            // Long and short fish, small and large ones, take the same part of the view.
            float fill = Mathf.Min(0.80f * w / h, 0.94f), half = 0.5f / fill, unit = 2 * half / h; if (On) Listen(dt, card, w, h, unit);
            float was = zoom; zoom = Mathf.Lerp(zoom, wants, 1 - Mathf.Exp(-12 * dt)); if (Mathf.Abs(zoom - wants) < 0.001f) zoom = wants; pan += anchor * (unit * (1 / was - 1 / zoom)); float free = Mathf.Max(0, 0.62f * (1 - 1 / zoom)); if (home) pan = Vector2.Lerp(pan, Vector2.zero, 1 - Mathf.Exp(-7 * dt)); pan = new Vector2(Mathf.Clamp(pan.x, -free, free), Mathf.Clamp(pan.y, -free, free));
            if (home) { turn = Quaternion.Slerp(turn, side, 1 - Mathf.Exp(-7 * dt)); if (Quaternion.Angle(turn, side) < 0.05f) { turn = side; home = false; } } else if (!drags && spin.sqrMagnitude > 0.01f) { Roll(spin * dt); spin *= Mathf.Exp(-3 * dt); }
            cam.fieldOfView = 2 * Mathf.Atan(half / zoom / Far) * Mathf.Rad2Deg; cam.transform.position = stage + new Vector3(pan.x, pan.y, -Far); turned += dt; fish.Hang(stage, turn, turned); Tint();
        }

        /// <summary>Turns it by so many degrees around the axes of the screen: to the right, up, and toward the eyes.</summary>
        void Roll(Vector3 by) { float a = by.magnitude; if (a > 1e-5f) turn = Quaternion.Normalize(Quaternion.AngleAxis(a, by / a) * turn); }

        void Listen(float dt, RectTransform card, int w, int h, float unit)
        {
            var m = Mouse.current; if (m == null) return; var at = m.position.ReadValue(); bool over = card != null && RectTransformUtility.RectangleContainsScreenPoint(card, at) || at.x > w || at.x < 0 || at.y < 0 || at.y > h;
            float wheel = m.scroll.ReadValue().y; if (!over && Mathf.Abs(wheel) > 0.01f) { wants = Mathf.Clamp(wants * (wheel > 0 ? 1.18f : 1 / 1.18f), Furthest, Nearest); anchor = at - new Vector2(w, h) * 0.5f; home = false; }
            if (m.leftButton.wasPressedThisFrame && !over) { if (Time.unscaledTime - pressed < 0.32f && (at - pressedAt).magnitude < 0.012f * h) { home = true; wants = 1; spin = Vector3.zero; pressed = -9; drags = false; return; } pressed = Time.unscaledTime; pressedAt = last = at; drags = true; spin = Vector3.zero; return; }
            if (!drags) return; if (!m.leftButton.isPressed) { drags = false; return; } var by = at - last; last = at; if (by.sqrMagnitude > 0) home = false; float k = 0.26f * 1080 / h / Mathf.Sqrt(Mathf.Max(1, zoom)); var step = new Vector3(by.y, -by.x, 0) * k; Roll(step); if (dt > 1e-5f) spin = Vector3.ClampMagnitude(Vector3.Lerp(spin, step / dt, 1 - Mathf.Exp(-18 * dt)), 900);
        }

        /// <summary>For pictures: how it is turned, in degrees around the upright axis and around the one across the screen, and how close it is.</summary>
        public void Pose(float around, float over, float close = 1) { turn = Quaternion.Euler(over, around, 0) * side; spin = Vector3.zero; zoom = wants = close; pan = Vector2.zero; Open = 1; home = false; }
        public string Says => $"turned {Quaternion.Angle(turn, side):0} degrees from the side view, zoom {zoom:0.00}, open {Open:0.00}, {(On ? "in mid-air" : "in the hands")}";
    }
}
