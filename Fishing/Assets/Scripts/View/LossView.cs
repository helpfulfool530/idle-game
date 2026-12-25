using Fishing.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fishing.View
{
    /// <summary>After a fish is lost: the last seconds as a line against the limit, where it began to go wrong, and what to do there.</summary>
    public sealed class LossView
    {
        const int W = 1040, H = 240; readonly RectTransform box; readonly Text title, line, top, mark, words; readonly Texture2D sheet; readonly Color32[] px = new Color32[W * H]; float left;

        public LossView(Transform hud)
        {
            var tr = new Vector2(1, 1); var tl = new Vector2(0, 1); box = Ui.Panel(hud, tr, -34, -30, 580, 330, new Color(0.03f, 0.045f, 0.05f, 0.88f)).rectTransform; title = Ui.Label(box, tl, 28, -16, 520, 36, "", 26, Ui.Paper, TextAnchor.UpperLeft, Ui.Bold); line = Ui.Label(box, tl, 28, -52, 524, 26, "", 18, Ui.Quiet);
            sheet = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var o = new GameObject("line"); Ui.Place(o, box, tl, 28, -84, W / 2, H / 2); var i = o.AddComponent<RawImage>(); i.texture = sheet; i.raycastTarget = false; top = Ui.Label(o.transform, tl, 6, 0, 260, 22, "", 16, Ui.Bad); mark = Ui.Label(o.transform, tl, 0, 0, 240, 22, "", 16, Ui.Gold);
            words = Ui.Label(box, tl, 28, -216, 524, 110, "", 20, Ui.Paper); box.gameObject.SetActive(false);
        }

        public bool Open => left > 0;
        public void Close() { left = 0; box.gameObject.SetActive(false); }

        public void Show(Loss l, float seconds = 18)
        {
            if (l == null || l.Line.Length < 2) return; left = seconds; box.gameObject.SetActive(true); string part = l.Part switch { Part.Rod => "rod", Part.Reel => "reel", Part.Line => "main line", Part.Hook => "hook", Part.Mouth => "mouth of this fish", _ => "leader" }; string from = l.Before < 1 ? "in the last moment" : $"{l.Before:0} seconds before the end";
            switch (l.Cause)
            {
                case Loss.Why.TooTight: title.text = "The brake was too tight"; words.text = $"It was set to slip at {Units.Pull(l.Slipped)}, but the {part} bears only {Units.Pull(l.Bears)}. With this tackle set it to about {l.Better * 100:0}%. Then a strong fish takes line, and breaks nothing."; break;
                case Loss.Why.TooSudden: title.text = "The pull came too quickly"; words.text = $"From the golden mark on, the {part} was close to its limit. That is the moment to stop winding, to lower the rod, and to loosen the brake a step."; break;
                case Loss.Why.Wood: title.text = "It reached a drowned tree"; words.text = "There the line sawed on the wood. Turn its head before it gets there: look to the other side as soon as it runs that way. The depth map (M) shows the trees as crosses."; break;
                case Loss.Why.Slack: title.text = "The line hung loose"; words.text = "From the golden mark on, nothing held the hook in its mouth. When a fish swims toward you, wind quickly (Shift) and raise the rod."; break;
                default: title.text = "It took all the line"; words.text = $"This reel holds {Units.Far(l.Holds)}. Look to the side as soon as it runs, which turns its head{(l.Slipped < 0.7f * l.Bears ? $", and close the brake to about {l.Better * 100:0}%" : "")}. A larger reel gives you more time."; break;
            }
            line.text = l.Cause == Loss.Why.Spooled ? "Line left on the spool" : l.Cause == Loss.Why.Slack ? "Loose line between the rod and the fish" : l.Part == Part.Mouth ? "Pull on the hook in its mouth" : $"Pull on the {part}"; top.text = l.Cause == Loss.Why.Spooled ? "" : l.Cause == Loss.Why.Slack ? "" : "What it bears"; Draw(l, from);
            box.sizeDelta = new Vector2(580, 232 + words.preferredHeight);
        }

        void Draw(Loss l, string from)
        {
            var back = new Color32(255, 255, 255, 14); for (int i = 0; i < px.Length; i++) px[i] = back; int n = l.Line.Length; float X(float i) => i / (n - 1) * (W - 1); int Y(float v) => Mathf.Clamp(Mathf.RoundToInt(v / l.Top * (H - 12)) + 3, 0, H - 1); int m = Mathf.RoundToInt(X(l.Mark)), limit = Y(l.Limit); var good = (Color32)Ui.Good; var bad = (Color32)Ui.Bad; int was = -1;
            for (int x = 0; x < W; x++)
            {
                float at = x / (float)(W - 1) * (n - 1); int a = Mathf.Min((int)at, n - 2); int y = Y(Mathf.Lerp(l.Line[a], l.Line[a + 1], at - a)); var c = x >= m ? bad : good; var under = new Color32(c.r, c.g, c.b, 46); for (int k = 0; k < y; k++) px[k * W + x] = under;
                int lo = was < 0 ? y : Mathf.Min(was, y), hi = was < 0 ? y : Mathf.Max(was, y); for (int k = Mathf.Max(0, lo - 2); k <= Mathf.Min(H - 1, hi + 2); k++) px[k * W + x] = c; was = y;
                if (l.Limit > 0 && x / 14 % 2 == 0) for (int k = -1; k <= 1; k++) px[Mathf.Clamp(limit + k, 0, H - 1) * W + x] = bad;
            }
            var gold = (Color32)Ui.Gold; for (int x = Mathf.Max(0, m - 2); x <= Mathf.Min(W - 1, m + 1); x++) for (int k = 0; k < H; k++) px[k * W + x] = gold; sheet.SetPixels32(px); sheet.Apply(false);
            top.rectTransform.anchoredPosition = new Vector2(6, Mathf.Min(0, -(H - limit) / 2f + 22)); mark.text = from; bool right = m > W / 2; mark.alignment = right ? TextAnchor.UpperRight : TextAnchor.UpperLeft; mark.rectTransform.anchoredPosition = new Vector2(right ? m / 2f - 246 : m / 2f + 6, -H / 2f + 24);
        }

        public void Step(float dt, bool away) { if (left <= 0) return; left -= dt; if (left <= 0 || away) Close(); }
    }
}
