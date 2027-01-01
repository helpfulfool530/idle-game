using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>The picture of the echo sounder: every ping is one column at the right edge, and the older ones move to the left. Deep below is the bed, thick and bright where it is hard. What swims draws arches.</summary>
    public sealed class EchoView
    {
        public const int Wide = 192, High = 144; const int Kept = Wide;
        public readonly Texture2D Picture = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { name = "echoes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        /// <summary>The metres from the top of the picture to its foot.</summary>
        public float Range { get; private set; } = 6;
        readonly Color32[] px = new Color32[Wide * High]; readonly List<Sounder.Echo> echoes = new List<Sounder.Echo>(); readonly System.Random dice = new System.Random(3); static readonly float[] ranges = { 3, 6, 10, 15, 25 };

        public EchoView() { for (int i = 0; i < px.Length; i++) px[i] = Water(0); Send(); }

        static Color32 Water(float grain) => new Color(0.012f + 0.02f * grain, 0.045f + 0.05f * grain, 0.115f + 0.10f * grain);
        /// <summary>From a faint blue over green and yellow to red, as on the sounders of small boats.</summary>
        static Color Strong(float s) { s = Mathf.Clamp01(s); return s < 0.25f ? Color.Lerp(new Color(0.02f, 0.08f, 0.2f), new Color(0.05f, 0.42f, 0.62f), s * 4) : s < 0.5f ? Color.Lerp(new Color(0.05f, 0.42f, 0.62f), new Color(0.25f, 0.70f, 0.22f), s * 4 - 1) : s < 0.75f ? Color.Lerp(new Color(0.25f, 0.70f, 0.22f), new Color(0.98f, 0.80f, 0.16f), s * 4 - 2) : Color.Lerp(new Color(0.98f, 0.80f, 0.16f), new Color(0.86f, 0.16f, 0.07f), s * 4 - 3); }

        public void Add(in Sounder.Echo e)
        {
            echoes.Add(e); if (echoes.Count > Kept) echoes.RemoveAt(0); float deepest = 1; foreach (var o in echoes) deepest = Mathf.Max(deepest, o.Deep); float range = ranges[ranges.Length - 1]; foreach (float r in ranges) if (r > deepest * 1.12f) { range = r; break; }
            if (range != Range) { Range = range; for (int i = 0; i < px.Length; i++) px[i] = Water(0); for (int i = 0; i < echoes.Count; i++) Column(Wide - echoes.Count + i, echoes[i]); }
            else { for (int y = 0; y < High; y++) System.Array.Copy(px, y * Wide + 1, px, y * Wide, Wide - 1); Column(Wide - 1, e); } Send();
        }

        void Send() { Picture.SetPixels32(px); Picture.Apply(false); }

        void Column(int x, in Sounder.Echo e)
        {
            float a = High / Range, thick = 0.18f + 0.55f * e.Hard, again = e.Hard > 0.7f ? e.Deep * 2 : 99;
            for (int y = 0; y < High; y++)
            {
                float d = (High - 1 - y + 0.5f) / a, noise = (float)dice.NextDouble(), s = d < 0.35f ? 0.55f * (1 - d / 0.35f) + 0.2f * noise : noise > 0.985f ? 0.18f : 0;
                if (d > e.Deep) { float q = (d - e.Deep) / thick; s = q < 0.12f ? 1 : (0.55f + 0.45f * e.Hard) * Mathf.Exp(-q * 1.3f) * (0.75f + 0.5f * noise); } else if (e.Plants > 0.1f && d > e.Deep - 0.25f - 0.9f * e.Plants * (0.4f + 0.6f * noise)) s = Mathf.Max(s, noise * 0.55f);
                if (d > again) s = Mathf.Max(s, 0.35f * Mathf.Exp(-(d - again) * 3) * noise * 1.5f);
                if (e.Marks != null) foreach (var m in e.Marks) { float off = Mathf.Abs(d - m.Deep) * a, wide = 1.1f + 1.6f * m.Strong; if (off < wide && d < e.Deep) s = Mathf.Max(s, m.Strong * (1 - 0.55f * off / wide) + 0.1f); }
                var c = s > 0.02f ? (Color32)Strong(s) : Water(noise); int row = y * Wide + x; px[row] = c;
            }
        }
    }
}
