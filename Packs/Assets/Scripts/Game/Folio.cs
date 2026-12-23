using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>One page that fills the folio.</summary>
    public abstract class Leaf
    {
        protected readonly Folio Folio;
        public readonly RectTransform Root;
        protected Chronicle Chronicle => Folio.Game.Chronicle;

        protected Leaf(Folio folio, string name)
        {
            Folio = folio;
            Root = Quill.Box(folio.Page, name, 0, 0, 1600, 900);
        }

        public void Show(bool open) => Root.gameObject.SetActive(open);
        public virtual void Opened() { }
        /// <summary>dt is real time; moved is how much of the year went by, 0 when it stands still.</summary>
        public virtual void Frame(float dt, float moved) { }
    }

    /// <summary>The whole interface: the page, the leaves that can lie on it, and the note that can lie over them.</summary>
    public sealed class Folio : MonoBehaviour
    {
        public PackGame Game { get; private set; }
        public RectTransform Page { get; private set; }
        public Lute Lute { get; private set; }

        FieldPage field;
        RingsPage rings;
        HerbalPage herbal;
        Leaf open;

        GameObject note;
        Text noteTitle, noteText;
        Image noteArt;
        PlateButton noteButton;
        Action noteThen;

        public void Open(PackGame owner)
        {
            Game = owner;
            var cam = GetComponent<Camera>();
            if (cam) cam.backgroundColor = new Color32(0x23, 0x16, 0x0F, 255);
            Lute = gameObject.AddComponent<Lute>();
            Lute.Muted = Game.Chronicle.S.mute;

            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EventSystem.current?.gameObject.SetActive(true);

            var canvas = new GameObject("Folio", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Page = Quill.Box(canvas.transform, "Page", 0, 0, 1600, 900);
            Page.anchorMin = Page.anchorMax = new Vector2(0.5f, 0.5f);
            Page.anchoredPosition = Vector2.zero;
            Quill.Picture(Page, "page", 0, 0, 1600, 900);

            field = new FieldPage(this);
            rings = new RingsPage(this);
            herbal = new HerbalPage(this);
            BindNote();
            field.Show(false); rings.Show(false); herbal.Show(false);

            if (Game.Chronicle.S.inYear)
            {
                Turn(field);
                if (Game.Field.S.over) field.YearOver();
                else Say("The Year Has Waited", "It is " + Quill.Red(Field.SeasonNames[Game.Field.S.season].ToLowerInvariant()) + " in year " + Scribe.Roman(Game.Chronicle.S.years + 1)
                              + ", and nothing has moved\nsince you laid the book down.", "Go on");
            }
            else if (Game.Chronicle.S.years == 0) TheBeginning();
            else Turn(rings);
        }

        void BindNote()
        {
            var shade = Quill.Fill(Page, new Color(0.08f, 0.04f, 0.02f, 0.72f), -2000, -2000, 5600, 4900, true);
            note = shade.gameObject;
            var leaf = Quill.Picture(shade.transform, "leaf_page", 2000 + 370, 2000 + 150, 860, 600, 22);
            noteArt = Quill.Fill(leaf.transform, Color.white, 34, 30, 112, 112);
            noteArt.preserveAspect = true;
            noteTitle = Quill.Write(leaf.transform, Quill.Uncial, 42, Quill.Rubric, TextAnchor.MiddleCenter, 60, 44, 740, 60);
            noteText = Quill.Write(leaf.transform, Quill.Roman, 26, Quill.Ink, TextAnchor.MiddleCenter, 70, 128, 720, 360);
            noteText.lineSpacing = 1;
            noteButton = Quill.Button(leaf.transform, 280, 500, 300, 62, 28, () =>
            {
                note.SetActive(false);
                Game.Waiting = false;
                var then = noteThen;
                noteThen = null;
                Lute.Pluck(4);
                then?.Invoke();
            });
            note.SetActive(false);
        }

        /// <summary>Lays a note over the page. The year waits until it is put away.</summary>
        public void Say(string heading, string words, string button, Action then = null, string art = null)
        {
            noteTitle.text = heading;
            noteText.text = words;
            noteButton.Label.text = button;
            noteArt.enabled = art != null;
            if (art != null) noteArt.sprite = Quill.Art(art);
            noteThen = then;
            note.transform.SetAsLastSibling();
            note.SetActive(true);
            Game.Waiting = true;
        }

        public bool Reading => note.activeSelf;

        void Turn(Leaf to)
        {
            open?.Show(false);
            open = to;
            to.Show(true);
            to.Opened();
        }

        public void ToField() { Game.Waiting = false; Turn(field); }
        public void ToRings() { Game.Waiting = false; Turn(rings); }
        public void ToHerbal() { Game.Waiting = true; Turn(herbal); }
        public void BackFromHerbal() { if (Game.Chronicle.S.inYear) ToField(); else ToRings(); }

        void TheBeginning()
        {
            Game.Chronicle.Begin(PackGame.FreshSeed);
            Turn(field);
            Say("The Book of Seeds", "One pine seed has taken root on open ground.\nGrow an old wood around it.\n\n"
                                     + "Leaves turn " + Quill.Red("light") + " into " + Quill.Red("sugar") + ". Sugar buys sealed packets.\n"
                                     + "Sweep across a packet to open it,\nthen drag each card to where it should grow.\n\n"
                                     + "Creatures come out of both margins to eat the wood.\nIf the First Pine falls, the year is over.", "Begin the year", null, "card_squirrel");
        }

        public void BeginYear()
        {
            Game.Chronicle.Begin(PackGame.FreshSeed);
            Game.Save();
            field.Fresh();
            ToField();
            Lute.Turn();
        }

        public void TheEnd()
        {
            Game.Chronicle.S.ended = true;
            Game.Save();
            Say("An Old Growth Forest", "Nine old trees stand where there was one seed,\nand the wood now feeds and shelters itself.\n\nIt took "
                                        + Quill.Red(Scribe.Count(Game.Chronicle.S.years, "year")) + " of the wood\nand " + Quill.Red(Scribe.Duration(Game.Chronicle.S.played)) + " of your own.\n\nYou may go on for as long as you like.", "Amen", null, "margin_deer");
        }

        public void Mute()
        {
            Lute.Muted = Game.Chronicle.S.mute = !Game.Chronicle.S.mute;
            Game.Save();
        }

        public void Frame(float dt, float moved) => open?.Frame(dt, moved);
    }
}
