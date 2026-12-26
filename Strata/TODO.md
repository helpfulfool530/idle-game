# Tasks for the local AI

Small jobs, one at a time, each with a way to see that it is done. "Notes" jobs write a file and leave the games alone.
Claude adds new ones at the end when it stops working on a game.

- [ ] **1. Proofread the cards (Liber Seminum, notes).** Read `Packs/Assets/Scripts/Core/Card.cs`. Look only at the texts
  players see: `Name`, `Does`, `Gloss`, `Second`, `Third`. Write `Strata/notes/card-texts.md`: a table with the card, the
  exact text now, what is wrong, and a better text. List only spelling mistakes, and sentences a new player would not
  understand. Done when every card was looked at; say how many.
- [ ] **2. Facts about river fish (Fishing, notes).** For steelhead, coho salmon, Chinook salmon, white sturgeon, smallmouth
  bass and sculpin in rivers of the Pacific Northwest, search the web and write `Strata/notes/river-fish.md`: usual and
  record length and weight, months they are in rivers, depth and current they like, what they bite on. Give a link beside
  every number, best from a state fish and wildlife agency. Leave a gap where you find nothing.
- [ ] **3. Other names for the bosses (Liber Seminum, notes).** Find the bosses in `Packs/Assets/Scripts/Core/Beast.cs`.
  Write `Strata/notes/boss-names.md`: for each boss the name now, what it does in one line, and three other names in the
  style of a medieval book. The person you talk to will pick.
- [ ] **4. Goals in plain words (Liber Silvae, notes).** Read `Assets/Scripts/Core/Tasks.cs` and the goals in
  `Assets/Scripts/Core/Grounds.cs`. Write `Strata/notes/goals.md`: each goal line as the player sees it, and whether a new
  player would know from it what to do and how much of it. Suggest a clearer line where not.
- [ ] **5. Mend spelling (Liber Seminum, code).** Only after task 1, and only the plain spelling mistakes from
  `Strata/notes/card-texts.md`, not the suggestions. Change them in `Card.cs`. Check: `bash Strata/check.sh seminum`.
- [ ] **6. Things to sell at the river (Fishing, notes).** Read how goods are named and described in
  `Fishing/Assets/Scripts/Core/Tackle.cs`. Write `Strata/notes/river-shop.md`: twelve common things and six special ones for
  river fishing (drift floats, split shot, spinners, spoons, roe, a wading staff, a long drift rod, a sturgeon set), each
  with an invented brand name and one line of description in the same style. No real brands. No prices.
