using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>A small ring at the bottom of the picture that fills up, with a number in it and a word below or above it: the power of a cast, or the step of the brake.</summary>
    public sealed class Ring
    {
        readonly RectTransform root; readonly Image fill; readonly Text number, below, above; readonly CanvasGroup all; float left; static Sprite band, disc;

        public Ring(Transform parent)
        {
            root = Ui.Place(new GameObject("ring"), parent, new Vector2(0.5f, 0), 0, 48, 120, 120); all = root.gameObject.AddComponent<CanvasGroup>(); all.blocksRaycasts = false; if (band == null) { band = Draw(0.74f, 0.94f); disc = Draw(-1, 1); }
            Image Put(Sprite s, Color c) { var g = new GameObject("part"); Ui.Place(g, root, new Vector2(0.5f, 0.5f), 0, 0, 120, 120); var i = g.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i; }
            Put(disc, new Color(0.03f, 0.045f, 0.05f, 0.62f)); Put(band, new Color(1, 1, 1, 0.16f)); fill = Put(band, Ui.Paper); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true;
            number = Ui.Shadowed(Ui.Label(root, new Vector2(0.5f, 0.5f), 0, 0, 110, 44, "", 32, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold)); below = Ui.Shadowed(Ui.Label(root, new Vector2(0.5f, 0), 0, -30, 420, 28, "", 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold)); above = Ui.Shadowed(Ui.Label(root, new Vector2(0.5f, 1), 0, 30, 420, 28, "", 21, Ui.Paper, TextAnchor.MiddleCenter, Ui.Bold)); root.gameObject.SetActive(false);
        }

        static Sprite Draw(float from, float to)
        {
            const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "ring" }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Mathf.Sqrt((x - n / 2f + 0.5f) * (x - n / 2f + 0.5f) + (y - n / 2f + 0.5f) * (y - n / 2f + 0.5f)) / (n / 2f), a = Mathf.Clamp01((d - from) * n / 2) * Mathf.Clamp01((to - d) * n / 2); px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(true, true); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        /// <summary>It is there for so many seconds, and fades in the last of them.</summary>
        public void Show(float share, string say, string under, Color c, float seconds, string over = "") { left = seconds; fill.fillAmount = Mathf.Clamp01(share); fill.color = c; number.text = say; below.text = under; above.text = over; }
        public bool On => left > 0;
        public void Step(float dt) { left -= dt; if (root.gameObject.activeSelf != On) root.gameObject.SetActive(On); all.alpha = Mathf.Clamp01(left * 4); }
    }
}
