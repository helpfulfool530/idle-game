# Start here (for the local AI)

You work on three Unity games in this folder. The person you talk to is the boss, not a programmer: use plain, short
sentences. When Claude is back, it reads what you did and finishes it.

| Game | Folder | What it is |
|---|---|---|
| Liber Silvae | `Assets/`, `Tools/` | a forest that grows, painted like a medieval book |
| Liber Seminum | `Packs/` | the same forest as a card game with seed packets |
| Cedar Hollow Fishing | `Fishing/` | a first-person fishing simulator |

Rules of a game are in `.../Scripts/Core/`, what is drawn is in `.../Scripts/Game/` or `.../Scripts/View/`.

## How to work
1. Open `Strata/TODO.md`. Take the first task that has `[ ]`, or the one the boss names. Do only that one.
2. Read only the files the task names. Look for a word with a search first; do not read whole large files.
3. Make the smallest change that does the task. Follow the style of the lines around it.
4. If you changed code, run the check that the task names. If it fails, mend your own change. After three failed tries,
   undo your change with `git checkout -- <file>` and write down what went wrong.
5. Mark the task `[x]` in `Strata/TODO.md` and add three lines at the end of `Strata/DONE.md`: what you did, which files,
   what the check said. If you are unsure of something, write that too.
6. Save with `git add -A && git commit -m "Strata: <what you did>"`. Then stop and tell the boss in two sentences.

## Never
- Never change, move or delete anything outside this folder. Other folders hold unfinished work of others.
- Never use `git push`, `git reset --hard`, `git clean`, `rm -r` or `sudo`, and never install anything.
- Never change saved games, prices, balance numbers or the order of lists, unless the task says so.
- Never make up a fact, a source or a test result. "I could not find out" is a good answer.

## Checks
- `bash Strata/check.sh seminum` or `bash Strata/check.sh silvae`: the rules of a game. It must end with "PASSED".
- `bash Strata/play.sh seminum` or `bash Strata/play.sh silvae`: builds the game and gives an address where the boss can
  play it. It takes some minutes and much memory. Run it only when the boss asks.
