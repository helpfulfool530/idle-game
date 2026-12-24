using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>One card on parchment. It can be hovered, pressed and dragged when it is given something to do.</summary>
    public sealed class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const float W = 112, H = 158;

        public int Card { get; private set; } = -1;
        public Action<CardView> Pressed, Lifted, Entered, Left;
        public Action<CardView, Vector2> Carried, Dropped;
        public RectTransform Rt { get; private set; }
        /// <summary>For a card on a page that scrolls: a drag moves the page.</summary>
        public bool PassDrags;

        Image back, frame, art, gold, badge;
        Text title, foot;
        GameObject face, reverse;

        public static CardView Make(Transform parent, float x, float y)
        {
            var back = Quill.Picture(parent, "card", x, y, W, H, 0, true);
            var v = back.gameObject.AddComponent<CardView>();
            v.back = back;
            v.Rt = back.rectTransform;
            v.reverse = Quill.Picture(back.transform, "card_back", 0, 0, W, H).gameObject;
            v.reverse.SetActive(false);
            v.face = Quill.Box(back.transform, "Face", 0, 0, W, H).gameObject;
            v.frame = Quill.Picture(v.face.transform, "card_edge", 0, 0, W, H);
            v.art = Quill.Fill(v.face.transform, Color.white, 11, 12, W - 22, 88);
            v.art.preserveAspect = true;
            v.gold = Quill.Picture(v.face.transform, "card_gold", 0, 0, W, H);
            v.badge = Quill.Picture(v.face.transform, "role_attack", 5, 5, 30, 30);
            v.title = Quill.Write(v.face.transform, Quill.Roman, 19, Quill.Ink, TextAnchor.MiddleCenter, 12, 102, W - 24, 24);
            v.title.resizeTextForBestFit = true;
            v.title.resizeTextMinSize = 10;
            v.title.resizeTextMaxSize = 20;
            v.title.verticalOverflow = VerticalWrapMode.Truncate;
            v.foot = Quill.Write(v.face.transform, Quill.Italic, 15, Quill.FadedInk, TextAnchor.MiddleCenter, 5, 126, W - 10, 22);
            return v;
        }

        public static Color Edge(Sort s) => s == Sort.Tree ? Quill.Green : s == Sort.Helper ? Quill.Rubric : s == Sort.Sky ? Quill.Blue : (Color)new Color32(0xB0, 0x76, 0x1C, 255);
        public static string Badge(Card c) => "role_" + LiberSeminum.Card.RoleNames[(int)c.Role].ToLowerInvariant();
        public static string Picture(int card) => LiberSeminum.Card.All[card].IsTree ? TreeArt(card, 2, 1) : "card_" + LiberSeminum.Card.All[card].Id;

        /// <summary>The picture of a tree at a stage and season, or the nearest there is.</summary>
        public static string TreeArt(int card, int stage, int season)
        {
            string stem = "tree_" + LiberSeminum.Card.All[card].Id + "_" + stage;
            string full = stem + (season == 2 ? "_autumn" : season == 3 ? "_winter" : "");
            return Quill.Has(full) ? full : stem;
        }

        public void Show(int card, bool gilt, bool known = true)
        {
            Card = card;
            var c = LiberSeminum.Card.All[card];
            frame.color = Edge(c.Sort);
            art.sprite = Quill.Art(Picture(card));
            art.color = known ? Color.white : new Color(0.16f, 0.1f, 0.06f, 0.35f);
            title.text = known ? c.Name : "";
            foot.text = !known ? "" : c.Sort == Sort.Sky ? "use at once" : LiberSeminum.Card.RoleNames[(int)c.Role].ToLowerInvariant() + (c.IsTree ? " tree" : c.Sort == Sort.Helper ? " helper" : " root");
            badge.enabled = known;
            badge.sprite = Quill.Art(Badge(c));
            gold.enabled = gilt;
            FaceUp(true);
            back.color = gilt ? new Color(1, 0.93f, 0.7f) : Color.white;
        }

        /// <summary>Turns the card face down, for the flip as it comes out of its packet.</summary>
        public void FaceUp(bool up) { face.SetActive(up); reverse.SetActive(!up); }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!PassDrags) { Lifted?.Invoke(this); return; }
            var page = GetComponentInParent<ScrollRect>();
            e.pointerDrag = page.gameObject;
            page.OnInitializePotentialDrag(e);
            page.OnBeginDrag(e);
        }
        public void OnDrag(PointerEventData e) => Carried?.Invoke(this, e.position);
        public void OnEndDrag(PointerEventData e) => Dropped?.Invoke(this, e.position);
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) Pressed?.Invoke(this); }
        public void OnPointerEnter(PointerEventData e) => Entered?.Invoke(this);
        public void OnPointerExit(PointerEventData e) => Left?.Invoke(this);
    }

    /// <summary>Tells where the pointer is over something.</summary>
    public sealed class Touch : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerEnterHandler, IPointerClickHandler, IPointerDownHandler, IDragHandler
    {
        public Action<Vector2> Moved, Pressed;
        public Action Left;
        public void OnPointerEnter(PointerEventData e) => Moved?.Invoke(e.position);
        public void OnPointerMove(PointerEventData e) => Moved?.Invoke(e.position);
        public void OnDrag(PointerEventData e) => Moved?.Invoke(e.position);
        public void OnPointerDown(PointerEventData e) => Moved?.Invoke(e.position);
        public void OnPointerExit(PointerEventData e) => Left?.Invoke();
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) Pressed?.Invoke(e.position); }
    }
}
