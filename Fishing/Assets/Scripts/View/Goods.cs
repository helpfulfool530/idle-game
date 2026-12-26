using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>What the goods look like: their pictures in the shop and the tackle box, made by Tools/art/goods.py, and the colours of rod and reel in the hands.</summary>
    public static class Goods
    {
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        const float Wide = 1.5f;

        /// <summary>The picture of a thing, by its mark in the shop, or none where nobody has painted one yet.</summary>
        public static Texture2D Of(string id)
        {
            if (pictures.TryGetValue(id, out var t)) return t; var file = Resources.Load<TextAsset>("Goods/" + id); if (file == null) return pictures[id] = null;
            t = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = id, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 }; if (t.LoadImage(file.bytes)) { t.Compress(true); t.Apply(false, true); } return pictures[id] = t;
        }

        public static bool Has(string id) => Of(id) != null;

        /// <summary>Gets one more picture ready, while the title is on the screen. Otherwise the first look at a shelf would halt the game for a fifth of a second.</summary>
        public static void Ready()
        {
            if (all == null) all = new Queue<string>(new Ware[][] { Shop.Baits, Shop.Hooks, Shop.Lines, Shop.Floats, Shop.Lures, Shop.Sinkers, Shop.Rods, Shop.Reels, Shop.Gear }.SelectMany(q => q).Select(q => q.Id).Append("feed").Append("pass").Append("boat").Append("boat_own").Append("sounder"));
            if (all.Count > 0) Of(all.Dequeue());
        }
        static Queue<string> all;

        /// <summary>Shows a picture so that it fills its place. What does not fit is cut off at the sides or at the top and bottom.</summary>
        public static void Show(Transform on, Vector2 a, float x, float y, float w, float h, string id, float light = 1)
        {
            var t = Of(id); if (t == null) { Ui.Panel(on, a, x, y, w, h, new Color(0, 0, 0, 0.22f)); return; }
            var g = new GameObject("picture"); Ui.Place(g, on, a, x, y, w, h); var i = g.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false; i.color = new Color(light, light, light); float k = w / h / Wide; i.uvRect = k > 1 ? new Rect(0, 0.5f - 0.5f / k, 1, 1 / k) : new Rect(0.5f - 0.5f * k, 0, k, 1);
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>The blank, and the grip: none stands for cork.</summary>
        static (Color blank, Color? grip) Rod(string id)
        {
            var foam = C(0.044f, 0.045f, 0.048f); switch (id)
            {
                case "rod_alder": return (C(0.20f, 0.105f, 0.035f), null); case "rod_heron": return (C(0.050f, 0.085f, 0.040f), null); case "rod_tamarack": return (C(0.018f, 0.055f, 0.030f), null); case "rod_dipper": return (C(0.060f, 0.034f, 0.020f), null);
                case "rod_kestrel": return (C(0.075f, 0.080f, 0.088f), null); case "rod_cutbank": return (C(0.040f, 0.034f, 0.033f), foam); case "rod_talon": return (C(0.022f, 0.022f, 0.024f), foam); case "rod_wisp": return (C(0.52f, 0.55f, 0.57f), null);
                case "rod_kodiak": return (C(0.028f, 0.026f, 0.025f), foam); case "rod_basalt": return (C(0.026f, 0.027f, 0.029f), foam); case "rod_obsidian": return (C(0.010f, 0.010f, 0.012f), foam); default: return (C(0.035f, 0.045f, 0.05f), null);
            }
        }

        /// <summary>The body of a reel, its moving parts and its spool.</summary>
        static (Color body, Color rotor, Color spool) Reel(string id)
        {
            switch (id)
            {
                case "reel_pebble": return (C(0.17f, 0.175f, 0.18f), C(0.24f, 0.245f, 0.25f), C(0.20f, 0.205f, 0.21f)); case "reel_creek": return (C(0.032f, 0.100f, 0.055f), C(0.42f, 0.43f, 0.45f), C(0.52f, 0.52f, 0.50f));
                case "reel_osprey": return (C(0.43f, 0.42f, 0.385f), C(0.030f, 0.045f, 0.10f), C(0.55f, 0.56f, 0.58f)); case "reel_granite": return (C(0.050f, 0.050f, 0.052f), C(0.12f, 0.125f, 0.13f), C(0.09f, 0.094f, 0.10f));
                case "reel_firefly": return (C(0.40f, 0.39f, 0.36f), C(0.020f, 0.022f, 0.025f), C(0.50f, 0.53f, 0.55f)); case "reel_glacier": return (C(0.37f, 0.40f, 0.42f), C(0.36f, 0.42f, 0.445f), C(0.50f, 0.52f, 0.53f)); default: return (C(0.05f, 0.055f, 0.06f), C(0.42f, 0.43f, 0.45f), C(0.34f, 0.36f, 0.35f));
            }
        }

        static Texture cork;
        static void Tint(Transform t, string part, Color c) { foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (r.name == part) r.material.SetColor("_Tint", c); }

        /// <summary>Gives the rod in the hands the looks of the one in the picture.</summary>
        public static void Paint(Transform grip, GameObject blank, string rod, string reel)
        {
            var (stick, foam) = Rod(rod); var (body, rotor, spool) = Reel(reel); Tint(blank.transform, blank.name, stick); Tint(grip, "seat", body); Tint(grip, "holder", rod == "rod_alder" || rod == "rod_tamarack" ? C(0.055f, 0.026f, 0.018f) : rod == "rod_heron" ? C(0.55f, 0.43f, 0.29f) : C(0.030f, 0.030f, 0.032f)); Tint(grip, "rotor", rotor); Tint(grip, "crank", rotor); Tint(grip, "spool", spool);
            foreach (var r in grip.GetComponentsInChildren<Renderer>(true)) if (r.name == "cork") { var m = r.material; if (cork == null) cork = m.GetTexture("_MainTex"); m.SetTexture("_MainTex", foam != null ? Texture2D.whiteTexture : cork); m.SetColor("_Tint", foam ?? (rod == "rod_alder" ? C(0.62f, 0.56f, 0.50f) : Color.white)); }
        }
    }
}
