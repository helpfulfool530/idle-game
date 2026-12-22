using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>A slider from 0 to 1. Press anywhere along it, or drag.</summary>
    public sealed class Slide : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Action<float> Moved;
        RectTransform rect, fill, knob;
        const float Pad = 22;

        public static Slide Make(Transform parent, float x, float y, float w, Action<float> moved)
        {
            // An unseen, taller strip makes it easy to take hold of.
            var strip = Quill.Fill(parent, Color.clear, x, y, w, 44, true);
            var s = strip.gameObject.AddComponent<Slide>();
            s.rect = strip.rectTransform;
            s.Moved = moved;
            Quill.Fill(strip.transform, Quill.Ink, Pad - 2, 15, w - 2 * Pad + 4, 14);
            Quill.Fill(strip.transform, new Color32(0xD8, 0xC2, 0x90, 255), Pad, 17, w - 2 * Pad, 10);
            s.fill = Quill.Fill(strip.transform, new Color32(0x5F, 0x86, 0xC4, 255), Pad, 17, 1, 10).rectTransform;
            s.fill.pivot = new Vector2(0, 0.5f);
            s.fill.anchoredPosition = new Vector2(Pad, -22);
            s.knob = Quill.Picture(strip.transform, "knob", 0, 0, 44, 44).rectTransform;
            return s;
        }

        public void Show(float v)
        {
            float span = rect.sizeDelta.x - 2 * Pad;
            fill.sizeDelta = new Vector2(span * v, 10);
            knob.anchoredPosition = new Vector2(Pad + span * v, -22);
        }

        public void OnPointerDown(PointerEventData e) => Take(e);
        public void OnDrag(PointerEventData e) => Take(e);

        void Take(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var p);
            float span = rect.sizeDelta.x - 2 * Pad;
            Moved?.Invoke(Mathf.Clamp01(p.x / span + 0.5f));
        }
    }
}
