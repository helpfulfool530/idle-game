using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>Short-lived things that move across the page: drops of sugar, resin, birds, torn seals and words.</summary>
    public sealed class Flourish
    {
        sealed class Piece { public Image Img; public Text Words; public Outline Rim; public float Age, Life; public Action<Piece, float> Move; public Action Done; public RectTransform Rt; }

        readonly Transform parent;
        readonly float width, grow;
        readonly List<Piece> live = new List<Piece>();
        readonly Stack<Piece> images = new Stack<Piece>(), texts = new Stack<Piece>();
        public int Count => live.Count;

        /// <summary>grow makes the words larger, for a place that is drawn small.</summary>
        public Flourish(Transform parent, float width, float grow = 1) { this.parent = parent; this.width = width; this.grow = grow; }

        Piece Take(bool words)
        {
            var pool = words ? texts : images;
            Piece p;
            if (pool.Count > 0) p = pool.Pop();
            else
            {
                p = new Piece();
                if (words) { p.Words = Quill.Write(parent, Quill.Roman, 24, Quill.Ink, TextAnchor.MiddleCenter, 0, 0, 360 * grow, 40); p.Rt = p.Words.rectTransform; p.Rim = p.Words.gameObject.AddComponent<Outline>(); p.Rim.effectDistance = new Vector2(1.9f, 1.9f); }
                else { p.Img = Quill.Fill(parent, Color.white, 0, 0, 10, 10); p.Img.preserveAspect = true; p.Rt = p.Img.rectTransform; }
            }
            p.Rt.gameObject.SetActive(true);
            p.Rt.SetAsLastSibling();
            p.Rt.localScale = Vector3.one;
            p.Rt.localRotation = Quaternion.identity;
            p.Age = 0;
            p.Done = null;
            live.Add(p);
            return p;
        }

        public static readonly Color DarkRim = new Color(0.12f, 0.06f, 0.03f, 1);

        static Vector2 On(Vector2 v) => new Vector2(v.x, -v.y);

        /// <summary>Sends a picture from one place to another. rise lifts the middle of its path; spin is in turns.</summary>
        public void Fly(string art, Vector2 from, Vector2 to, float seconds, float size, float rise = 0, float spin = 0, Color? tint = null, Action done = null, bool back = false)
        {
            var p = Take(false);
            p.Img.sprite = Quill.Art(art);
            p.Img.color = tint ?? Color.white;
            p.Rt.sizeDelta = new Vector2(size, size);
            p.Life = seconds;
            p.Done = done;
            bool left = to.x < from.x;
            p.Move = (q, t) =>
            {
                float s = back ? 1 - Mathf.Abs(1 - 2 * t) : t;
                q.Rt.anchoredPosition = On(Vector2.Lerp(from, to, s) + new Vector2(0, -rise * 4 * t * (1 - t)));
                if (spin != 0) q.Rt.localRotation = Quaternion.Euler(0, 0, spin * 360 * t);
                if (rise == 0 && spin == 0 || back) q.Rt.localScale = new Vector3((left ^ (back && t > 0.5f)) ? -1 : 1, 1, 1);
            };
            p.Move(p, 0);
        }

        /// <summary>A picture that swells and fades where it stands.</summary>
        public void Puff(string art, Vector2 at, float seconds, float from, float to, Color tint)
        {
            var p = Take(false);
            p.Img.sprite = Quill.Art(art);
            p.Rt.anchoredPosition = On(at);
            p.Life = seconds;
            p.Move = (q, t) =>
            {
                float s = Mathf.Lerp(from, to, 1 - (1 - t) * (1 - t));
                q.Rt.sizeDelta = new Vector2(s, s);
                q.Img.color = new Color(tint.r, tint.g, tint.b, tint.a * (1 - t));
            };
            p.Move(p, 0);
        }

        /// <summary>A piece thrown up that falls away.</summary>
        public void Toss(string art, Vector2 at, Vector2 speed, float seconds, float size, float spin, Color? tint = null)
        {
            var p = Take(false);
            p.Img.sprite = Quill.Art(art);
            p.Rt.sizeDelta = new Vector2(size, size);
            var c = tint ?? Color.white;
            p.Life = seconds;
            p.Move = (q, t) =>
            {
                float s = t * seconds;
                q.Rt.anchoredPosition = On(at + speed * s + new Vector2(0, 500 * s * s));
                q.Rt.localRotation = Quaternion.Euler(0, 0, spin * 360 * t);
                q.Img.color = new Color(c.r, c.g, c.b, c.a * Mathf.Min(1, (1 - t) * 3));
            };
            p.Move(p, 0);
        }

        public void Say(string words, Vector2 at, Color colour, int size = 24, float seconds = 1.1f, float rise = 34, Color? rim = null)
        {
            var p = Take(true);
            p.Rim.effectColor = rim ?? DarkRim;
            p.Words.text = words;
            p.Words.fontSize = Mathf.RoundToInt(size * grow);
            p.Life = seconds;
            // Words near a margin are moved in, so that none are cut off.
            float half = Mathf.Min(p.Words.preferredWidth, 360 * grow) / 2 + 8;
            at.x = Mathf.Clamp(at.x, half, width - half);
            p.Move = (q, t) =>
            {
                q.Rt.anchoredPosition = On(at - new Vector2(0, rise * t));
                q.Words.color = new Color(colour.r, colour.g, colour.b, Mathf.Min(1, (1 - t) * 2.5f));
            };
            p.Move(p, 0);
        }

        public void Frame(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.Age += dt;
                if (p.Age < p.Life) { p.Move(p, p.Age / p.Life); continue; }
                live.RemoveAt(i);
                p.Rt.gameObject.SetActive(false);
                (p.Words ? texts : images).Push(p);
                p.Done?.Invoke();
            }
        }

        public void Clear()
        {
            foreach (var p in live) { p.Rt.gameObject.SetActive(false); (p.Words ? texts : images).Push(p); }
            live.Clear();
        }
    }
}
