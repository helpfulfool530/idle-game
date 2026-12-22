using UnityEngine;

namespace LiberSilvae
{
    /// <summary>One right-hand page of the book.</summary>
    public abstract class Page
    {
        /// <summary>The column of writing, in page units.</summary>
        protected const float X = Book.ColX, W = Book.ColW;

        protected readonly Book Book;
        protected readonly Transform Leaf;
        protected Grove Grove => Book.Grove;

        protected Page(Book book, string name)
        {
            Book = book;
            Leaf = Quill.Box(book.Spread, name, 0, 0, 1600, 900);
        }

        public void Show(bool open) => Leaf.gameObject.SetActive(open);

        /// <summary>Called when the page is turned to.</summary>
        public virtual void Opened() { }
        /// <summary>Called ten times a second while the page is open.</summary>
        public abstract void Refresh();

        protected static string An(string noun) => ("AEIOU".IndexOf(noun[0]) >= 0 ? "an " : "a ") + noun;
        protected static string Seeds(int n) => Scribe.Count(n, "seed");
        protected static string Red(string words) => "<color=#9C2620>" + words + "</color>";
    }
}
