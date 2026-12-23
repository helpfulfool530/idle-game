using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LiberSilvae
{
    /// <summary>Tells when the pointer rests on something.</summary>
    public sealed class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> Over;
        public void OnPointerEnter(PointerEventData e) => Over?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Over?.Invoke(false);
    }
}
