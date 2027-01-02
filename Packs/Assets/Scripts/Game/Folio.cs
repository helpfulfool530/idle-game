using System;
using System.Text.RegularExpressions;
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
            Root = Quill.Box(folio.Page, name, 0, 0, Sheet.W, Sheet.H);
        }

        PlateButton hearing;
        /// <summary>The button that turns off the music, then all sound. In the program it opens the menu instead, where both can be set.</summary>
        protected void BindHearing(Transform on, float x, float y, float w, float h, int size) =>
            hearing = Quill.Button(on, x, y, w, h, size, () => { Folio.Mute(); ShowHearing(); });
        protected void ShowHearing() => hearing.Choose(Folio.Hearing, !Chronicle.S.mute);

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
        public Sounds Sounds { get; private set; }
        /// <summary>The title page, the settings and the rest. There is none in a browser.</summary>
        public Menu Menu { get; private set; }

        FieldPage field;
        RingsPage rings;
        HerbalPage herbal;
        ValleyPage valley;
        Leaf open;
        Minstrels minstrels;

        GameObject note, canvas;
        RectTransform noteLeaf;
        Text noteTitle, noteText;
        string noteArtName;
        float misfit;
        Image noteArt;
        PlateButton noteButton;
        Action noteThen;

        public void Open(PackGame owner)
        {
            Game = owner;
            var cam = GetComponent<Camera>();
            if (cam) cam.backgroundColor = new Color32(0x23, 0x16, 0x0F, 255);
            Sounds = gameObject.AddComponent<Sounds>();
            Sounds.Minstrels = minstrels = gameObject.AddComponent<Minstrels>();
            if (Game.Shelf != null) Menu = new Menu(this);

            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EventSystem.current?.gameObject.SetActive(true);
            if (Menu != null) ToTitle(); else Begin();
        }

        public void ToTitle()
        {
            Menu.Show();
            Clear();
        }

        /// <summary>Everything is laid out anew, for a book that was just opened or closed.</summary>
        void Clear()
        {
            open = null;
            told = prologue = false;
            misfit = 0;
            Game.Waiting = false;
            Sheet.Fit();
            Lay();
            Hear();
        }

        /// <summary>Opens the book where it was left.</summary>
        public void Begin()
        {
            Menu?.Hide();
            Clear();
            if (Game.Chronicle.S.inYear)
            {
                Turn(field);
                if (Game.Field.S.over) field.YearOver();
                else Say("The Year Has Waited", Flow("It is " + Quill.Red(Field.SeasonNames[Game.Field.S.season].ToLowerInvariant()) + " in year " + Scribe.Roman(Game.Chronicle.S.woodYears + 1)
                              + " of " + ValleyPage.The(Game.Chronicle.Wood.Name) + ",\nand nothing has moved since you laid the book down."), "Go on", TheBookHasGrown);
            }
            else if (Game.Chronicle.S.years == 0) TheBeginning();
            else if (Game.Chronicle.S.wood < 0 && !Game.Chronicle.S.mayKeep) Turn(valley);
            else { Turn(rings); TheBookHasGrown(); }
        }

        /// <summary>Lays out every page for the window as it is now.</summary>
        void Lay()
        {
            if (canvas)
            {
                canvas.SetActive(false);
                Destroy(canvas);
            }
            if (EventSystem.current) EventSystem.current.pixelDragThreshold = Sheet.Slip;
            canvas = new GameObject("Folio", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Sheet.W, Sheet.H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Page = Quill.Box(canvas.transform, "Page", 0, 0, Sheet.W, Sheet.H);
            Page.anchorMin = Page.anchorMax = new Vector2(0.5f, 0.5f);
            Page.anchoredPosition = Vector2.zero;
            Quill.Picture(Page, Sheet.Tall ? "page_tall" : "page", 0, 0, Sheet.W, Sheet.H).preserveAspect = false;

            field = new FieldPage(this);
            rings = new RingsPage(this);
            herbal = new HerbalPage(this);
            valley = new ValleyPage(this);
            BindNote();
            field.Show(false); rings.Show(false); herbal.Show(false); valley.Show(false);
            Menu?.Lay(canvas.transform);
        }

        /// <summary>The window has changed its shape, as when a phone is turned: the same page is laid out anew.</summary>
        void LayAgain()
        {
            var lastField = field;
            var lastRings = rings;
            var lastHerbal = herbal;
            var lastValley = valley;
            var last = open;
            bool said = Reading, waits = Game.Waiting;
            string heading = noteTitle.text, words = noteText.text, button = noteButton.Label.text, art = noteArtName;
            var then = noteThen;
            Sheet.Fit();
            Lay();
            open = null;
            if (last == null) return; // the title page lies over pages that no one has opened
            field.GoOnFrom(lastField);
            Turn(last == lastField ? field : last == lastRings ? rings : last == lastValley ? (Leaf)valley : herbal);
            rings.GoOnFrom(lastRings);
            herbal.GoOnFrom(lastHerbal);
            valley.GoOnFrom(lastValley);
            if (said && last == lastField && Game.Field.S.over) field.YearOver(); // what follows it belongs to the new page
            else if (said) Say(heading, words, button, then, art);
            Game.Waiting = waits;
        }

        /// <summary>Lines that are broken for a wide note run on in a narrow one. Empty lines stay.</summary>
        static string Flow(string words) => Sheet.Tall ? Regex.Replace(words, "(?<!\n)\n(?!\n)", " ") : words;

        void BindNote()
        {
            var shade = Quill.Fill(Page, new Color(0.08f, 0.04f, 0.02f, 0.72f), -2000, -2000, 5600, 4900 + Sheet.H - 900, true);
            note = shade.gameObject;
            var leaf = Quill.Picture(shade.transform, "leaf_page", 2000 + 370, 2000 + 150, 860, 600, 22);
            noteLeaf = leaf.rectTransform;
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
                prologue = false;
                Sounds.Play("page");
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
            noteArtName = art;
            noteThen = then;
            note.transform.SetAsLastSibling();
            note.SetActive(true);
            if (Sheet.Tall) FitNote(art != null);
            Game.Waiting = true;
        }

        /// <summary>On an upright page the note is as tall as its words, with the picture above them.</summary>
        void FitNote(bool art)
        {
            const float W = 688, In = 46;
            float y = 44;
            if (art) { Quill.Place(noteArt.rectTransform, W / 2 - 75, y, 150, 150); y += 166; }
            void Down(Text t, float gap) { Quill.Place(t.rectTransform, In, y, W - 2 * In, 10); float h = t.preferredHeight; Quill.Place(t.rectTransform, In, y, W - 2 * In, h); y += h + gap; }
            Down(noteTitle, 26);
            Down(noteText, 34);
            Quill.Place((RectTransform)noteButton.transform, (W - 420) / 2, y, 420, 82);
            y += 82 + 42;
            Quill.Place(noteLeaf, 2000 + (Sheet.W - W) / 2, 2000 + (Sheet.H - y) / 2, W, y);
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
        public void ToValley() { Game.Waiting = false; Turn(valley); }
        public void BackFromHerbal()
        {
            var s = Game.Chronicle.S;
            if (s.inYear) ToField();
            else if (s.wood < 0 && !s.mayKeep) ToValley();
            else ToRings();
        }

        void TheBeginning()
        {
            Game.Chronicle.Begin(PackGame.FreshSeed);
            Turn(field);
            prologue = true;
            Say("The Book of Seeds", Flow("One pine seed has taken root on open ground.\nGrow an old wood around it.\n\n"
                                     + "Leaves turn " + Quill.Red("light") + " into " + Quill.Red("sugar") + ". Sugar buys sealed packets.\n"
                                     + (Sheet.Tall ? "Press" : "Sweep across") + " a packet to open it,\nthen drag each card to where it should grow.\n\n"
                                     + "Creatures come out of both margins to eat the wood.\nIf the First Pine falls, the year is over."), "Begin the year", null, "card_squirrel");
        }

        public void BeginYear()
        {
            Game.Chronicle.Begin(PackGame.FreshSeed);
            Game.Save();
            field.Fresh();
            ToField();
            Sounds.Play("begin");
        }

        /// <summary>For a book that was begun before there was a valley around its wood.</summary>
        void TheBookHasGrown()
        {
            if (told || !Game.Chronicle.FromBefore) return;
            told = true;
            Say("The Book Has Grown", Flow("Your wood is now the first of nine in a valley.\nIt is called " + Quill.Red("the Clearing") + ", and nothing in it is lost.\n\nOnce "
                                           + Quill.Red(Scribe.Count(Wood.All[0].Old, "old tree")) + " stand in it, one last year finishes it.\nThen the valley lies open, and you take one boon\nalong to every wood after it."), "Good", null, "tree_oak_3");
        }
        bool told;

        /// <summary>The old trees of this wood have all come to stay.</summary>
        public void TheLastYear()
        {
            var wood = Game.Chronicle.Wood;
            Say("The Old Trees Stand", Flow(Words(wood.Old) + " old trees are here for ever,\nas many as " + ValleyPage.The(wood.Name) + " asks for.\n\nThe coming year is its last. The great beasts are\na quarter stronger, for they know it too.\nCome through winter, and the wood is done.\n\nIf the First Pine falls, you may try again."), "So be it", null, "tree_oak_3");
        }

        /// <summary>A wood has come through its last year, and stays on the map.</summary>
        public void WoodGrown(int which)
        {
            var c = Game.Chronicle;
            var wood = Wood.All[which];
            bool again = c.S.ended && which != Wood.Heart;
            var grown = c.S.grown.Find(g => g.wood == which);
            string words = Words(wood.Old) + " old trees stand where there was one seed,\nand the wood now feeds and shelters itself.\n" + (grown == null || again ? "" : "It took " + Quill.Red(Scribe.Count(grown.years, "year")) + ".\n");
            if (wood.Finds != "" && !again) words += "\nA new card, " + Quill.Red(Card.All[Card.Find(wood.Finds)].Name) + ", now lies in the packets\nof " + ValleyPage.The(Packet.All[Card.All[Card.Find(wood.Finds)].Packet].Name) + "." + (which == 0 ? " And the packets of the High Wood\nare for sale at last." : "") + "\n";
            if (c.S.mayKeep) words += "\nChoose one boon from its trunk to keep for ever.";
            Sounds.Play("grown");
            if (which == Wood.Heart) ToValley(); else if (c.S.mayKeep) ToRings(); else ToValley();
            Say(wood.Name + " Is Grown", Flow(words), "Amen", which == Wood.Heart && !again ? TheEnd : (Action)null, wood.Finds == "" ? "tree_oak_3" : CardView.Picture(Card.Find(wood.Finds)));
        }

        static string Words(int n) => n < numbers.Length ? numbers[n] : n.ToString();
        static readonly string[] numbers = { "No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine" };

        void TheEnd()
        {
            var s = Game.Chronicle.S;
            Say("The Book Is Full", Flow("The whole valley is old growth forest again,\nand every wood of it began as one seed.\n\nIt took " + Quill.Red(Scribe.Count(s.years, "year")) + " of the valley\nand " + Quill.Red(Scribe.Duration(s.played))
                                         + " of your own.\n\nYou may grow any wood once more,\nfor as long as you like."), "Amen", null, "margin_deer");
        }

        /// <summary>First the music goes, then the rest, then all of it is back.</summary>
        public void Mute()
        {
            if (Menu != null) { OpenMenu(); return; }
            var s = Game.Chronicle.S;
            if (s.mute) s.mute = s.quiet = false;
            else if (s.quiet) s.mute = true;
            else s.quiet = true;
            Hear();
            Game.Save();
        }

        /// <summary>Lays the menu over a book that is open. Everything stands still until it is put away.</summary>
        void OpenMenu()
        {
            Game.Save(true);
            Sounds.Play("page");
            Menu.Show();
        }

        /// <summary>Esc was pressed.</summary>
        public void Escape()
        {
            if (Menu == null) return;
            if (Menu.Open) Menu.Back();
            else if (!Input.GetMouseButton(0)) OpenMenu(); // not while a card is being carried
        }

        public void Hear()
        {
            if (Menu != null)
            {
                Sounds.Volume = Game.Settings.sounds / 10f;
                minstrels.Volume = Game.Settings.music / 10f;
                minstrels.Silent = Game.Settings.music == 0;
                return;
            }
            var s = Game.Chronicle.S;
            Sounds.Muted = s.mute;
            minstrels.Silent = s.mute || s.quiet;
        }

        /// <summary>What the button for the sound says.</summary>
        public string Hearing => Menu != null ? "Menu" : Game.Chronicle.S.mute ? "Sound is off" : Game.Chronicle.S.quiet ? "Music is off" : "Sound is on";

        /// <summary>A wood has its own piece while a year runs in it. Everywhere else the book lies open in the tavern.</summary>
        string Piece()
        {
            var s = Game.Chronicle.S;
            return s.inYear && !prologue && !Game.Field.S.over ? Wood.All[Mathf.Max(0, s.wood)].Id : "tavern";
        }
        bool prologue;

        public void Frame(float dt, float moved)
        {
            misfit = Sheet.Misfits ? misfit + dt : 0;
            if (misfit > 0.25f) { misfit = 0; LayAgain(); } // once the window has come to rest
            if (Menu != null && Menu.Open) Menu.Frame(dt); else open?.Frame(dt, moved);
            minstrels.Play(Piece());
        }
    }
}
