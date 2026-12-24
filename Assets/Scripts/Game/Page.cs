using UnityEngine;

namespace LiberSilvae
{
    /// <summary>One spread of the book: the wood, the pages that last, the discoveries, or the trial garden.</summary>
    public abstract class Page
    {
        protected readonly Book Book;
        protected readonly Transform Leaf;
        protected Codex Codex => Book.Codex;
        protected Wood Wood => Book.Codex.Wood;

        protected Page(Book book, string name, string paper)
        {
            Book = book;
            Leaf = Quill.Box(book.Spread, name, 0, 0, Sheet.W, Sheet.H);
            Quill.Picture(Leaf, Sheet.Tall ? "page_tall" : paper, 0, 0, Sheet.W, Sheet.H);
        }

        public void Show(bool open) => Leaf.gameObject.SetActive(open);

        /// <summary>Called when the page is turned to.</summary>
        public virtual void Opened() { }
        /// <summary>Called ten times a second while the page is open.</summary>
        public abstract void Refresh();
        public virtual void Frame(float dt) { }

        protected static string Red(string words) => "<color=#9C2620>" + words + "</color>";
        protected static string Cap(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
