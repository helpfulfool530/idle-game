using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LiberSilvae
{
    /// <summary>The picture itself: press to gather light, or hold to keep gathering.</summary>
    public sealed class PicturePad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float HoldPeriod = 0.22f;

        public Action<Vector2, Camera> Gathered;
        PointerEventData held;
        float wait;

        public void OnPointerDown(PointerEventData e)
        {
            held = e;
            wait = HoldPeriod * 1.6f;
            Gathered?.Invoke(e.position, e.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData e) => held = null;
        public void OnPointerExit(PointerEventData e) => held = null;
        void OnDisable() => held = null;

        void Update()
        {
            if (held == null || (wait -= Time.unscaledDeltaTime) > 0) return;
            wait = HoldPeriod;
            Gathered?.Invoke(held.position, held.pressEventCamera);
        }
    }
}
