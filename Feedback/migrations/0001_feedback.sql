-- What playtesters wrote. The checks repeat what the intake tests, so that nothing else can get in by another way either.
CREATE TABLE feedback (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  at TEXT NOT NULL,
  game TEXT NOT NULL CHECK (length(game) <= 20),
  kind TEXT NOT NULL CHECK (kind IN ('bug', 'idea', 'praise', 'other')),
  rating INTEGER CHECK (rating BETWEEN 1 AND 5),
  message TEXT NOT NULL CHECK (length(message) BETWEEN 3 AND 2000),
  contact TEXT NOT NULL DEFAULT '' CHECK (length(contact) <= 80),
  revision TEXT NOT NULL DEFAULT '' CHECK (length(revision) <= 12),
  place TEXT NOT NULL DEFAULT '' CHECK (length(place) <= 80),
  screen TEXT NOT NULL DEFAULT '' CHECK (length(screen) <= 12),
  seen INTEGER NOT NULL DEFAULT 0 CHECK (seen IN (0, 1))
);

-- How many came today, in all ('*') and from each visitor. A visitor is a code that is made anew each day and cannot be turned back
-- into an address. Older days are deleted.
CREATE TABLE visits (
  day TEXT NOT NULL,
  who TEXT NOT NULL,
  n INTEGER NOT NULL,
  PRIMARY KEY (day, who)
) WITHOUT ROWID;
