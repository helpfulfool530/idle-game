using System.Collections.Generic;

namespace LiberSeminum
{
    /// <summary>What the villagers called their old trees, and what the scribe wrote in the margin.</summary>
    public static class Names
    {
        static readonly string[] Trees =
        {
            "Old Hob", "The Leaning Widow", "Gallows Tom", "Dame Marjory", "The King's Elbow", "Nine Men's Shade", "The Deaf Bishop", "Seven Pigs",
            "Wat's Last Pint", "Mother Crabbe", "Tinker's Mistake", "The Sleeping Reeve", "The Parson's Pig", "The Owl's Court", "Perkin's Pledge",
            "Perkin's Folly", "Bent Perkin", "Alys's Watch", "Joan's Jest", "Joan's Lost Hound", "Barefoot Joan", "Hodge's Spite", "Gib's Ghost",
            "Hob's Hollow", "Old Wat's Bench", "Long Agnes", "Stolen Agnes", "Mortgage Maud", "Dame Elinor", "Mistress Pippin", "Widow Wren",
            "The Red Grudge", "The Wager", "The Debt", "The Stolen Crown", "The Stolen Penny", "The Broken Spade", "The Iron Hook",
            "The Blind Squire", "The Blind Pedlar", "The Lean Abbot", "The Fat Friar", "The Crooked Clerk", "The Red Mole", "Four Crows",
            "Five Hares", "The Wandering Cow", "Sawyer's Ghost", "Grim Griselda", "Tall Tilda", "Thin Thaddeus", "Old Guts", "The Stiff Leg",
            "The Stubborn Stump", "The Stump's Wife", "The Thief's Halt", "Smuggler's Mark", "Granny Midge", "Goody Pudding", "Goody Nell",
            "Old Titch", "Old Leaner", "Old Mumbler", "The Leaning Giant", "Swindler's Stump", "Rogue's Reach", "Scoundrel's Stool", "Outlaw's Eye",
            "The Gravel Tongue", "The Shorn Stag", "Shinbone Sally", "Nosebleed Ned", "Knee Deep Jane", "Five Brides' Bough", "Three Crowns' Shade",
            "Six Cows' Shadow", "Bridget's Bench", "The Dyer's Chair", "Quarrel's End", "King's Lost Coin", "Beggar's Empty Bowl",
            "Jester's Last Laugh", "Crossbow John", "Drovers' Rest", "Bleak Watch", "Lion's Jaw", "Kettle Betty", "Spoon John", "Witch's Kettle",
            "Wife's Ladder", "Thunderfoot Tom", "Frostbite Jenny",
        };

        static readonly string[] Margin =
        {
            "The cat has walked on this page. It is staying.",
            "That snail was not here yesterday.",
            "I have drawn four hundred leaves. The tree has more.",
            "The hare has a sword now. I did not draw the sword.",
            "If a word is missing, you did not need it.",
            "My hand is cold. The other hand is no help.",
            "Brother Anselm is humming again. It is the same hum.",
            "The painter says he is nearly done. He said so at Easter.",
            "The goose is at the window. It wants this quill back.",
            "The abbot wants this by spring. He did not say which.",
            "I spelled badger three ways. One of them is right.",
            "You have skipped ahead. I can tell.",
            "This is only volume one. Nobody told me.",
            "There was a hole here, so I gave it a face.",
            "I fell asleep here. That explains the line.",
            "My chair has one short leg. So does my handwriting.",
            "I asked for a day off and got a bigger book.",
            "I scraped out a leaf. It is still there.",
            "The new boy sharpened the quills at the wrong end.",
            "The painter has spent four days on one squirrel.",
            "The cat sits on the line I must copy next.",
            "The snail crosses the desk, slow but sure. I am behind.",
            "The snail I drew is finer than the king's face.",
            "A drop of ink froze mid-sentence. It looks like a comma.",
            "The ink is brown, but all call it black.",
            "There is ink on my sleeve, my nose, and my supper.",
            "The hares have a trumpet now. It makes no sense.",
            "One hare is missing. The others are not sad.",
            "The fox is missing from chapter three.",
            "A line is missing. The book will never notice.",
            "I've filled pages with oak leaves since Tuesday.",
            "I tried to draw a tree. It looked like a chair.",
            "Supper is turnips again. I have eaten them all before.",
            "A drop of beer fell here. I call it a storm.",
            "Brother Anselm has eaten the cheese and blames the mouse.",
            "The mouse has begun chapter two. It licks the ink.",
            "The painter used all the blue. No sky left to paint.",
            "This page used to be a sheep and still smells like it.",
            "The candle will not last as long as this chapter.",
        };

        /// <summary>A name no old tree has yet.</summary>
        public static string Next(List<OldTree> old)
        {
            var dice = new System.Random();
            for (int i = 0; i < 50; i++)
            {
                string n = Trees[dice.Next(Trees.Length)];
                if (!old.Exists(o => o.name == n)) return n;
            }
            return "Old " + Scribe.Roman(old.Count + 1);
        }

        public static string Remark(int n) => Margin[(n % Margin.Length + Margin.Length) % Margin.Length];
    }
}
