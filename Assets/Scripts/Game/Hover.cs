using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSilvae
{
    /// <summary>Tells when the pointer rests on something.</summary>
    public sealed class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> Over;
        public void OnPointerEnter(PointerEventData e) => Over?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Over?.Invoke(false);
    }

    /// <summary>A long picture behind a window, which knows whether a finger has hold of it.</summary>
    public sealed class Reel : ScrollRect
    {
        public bool Held { get; private set; }
        public override void OnBeginDrag(PointerEventData e) { Held = true; base.OnBeginDrag(e); }
        public override void OnEndDrag(PointerEventData e) { Held = false; base.OnEndDrag(e); }
        protected override void OnDisable() { Held = false; base.OnDisable(); }
    }
}
