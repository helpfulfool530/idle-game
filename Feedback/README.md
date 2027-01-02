# Feedback from playtesters

A button in the game, a form, a database, and a page to read it all on. It runs on Cloudflare's free plan.

| Part | What it does | Who can reach it |
|---|---|---|
| `Packs/Assets/WebGLTemplates/Manuscript/feedback.js` | The form. `feedback.html` is the same form on a page of its own, for versions that do not run in a browser | everyone |
| `intake/` | Takes entries and adds them. It cannot give any out | everyone, through the locks below |
| `desk/` | The reading page: filter, search, mark as read, delete, download as a spreadsheet | only whoever has the key |
| `migrations/` | The database (D1) | only the two programs above |

## What keeps it safe

- **Robots:** every entry needs a fresh pass from Turnstile. The intake has Cloudflare confirm that the pass is unused and was given on our own page for this form.
- **Floods:** five posts a minute and twenty entries a day from one address, 500 entries a day in all, 8 KB each. Only entries that passed the robot check count toward the day. On the free plan a large flood can use up the day's requests; the form then says so and keeps the words, and nothing costs money.
- **Forged entries:** every field is checked against a list or a pattern, and an unknown field refuses the whole entry. Control signs and signs that turn text around are taken out.
- **Code in messages:** it stays words. The database gets values apart from its commands. The reading page puts words in with `textContent`, and its content policy runs only its own script. Cells that a spreadsheet would run as a formula are disarmed.
- **Reading:** the desk has one key, a long random text that only the owner has. Whoever shows it gets a signed cookie for thirty days that scripts and other sites cannot use. A new key puts every browser out at once. Five tries a minute. Without a proper key set, nobody gets in. Changing anything needs a header that no other site can send. (Cloudflare Access could stand in front of it as a second lock; its free plan asks for a payment card.)
- **Privacy:** no address is stored. To count a visitor's entries of the day, the address is turned into a code with a secret and the date; yesterday's codes are deleted. Neither program keeps logs.
- **Secrets** are set with `wrangler secret put` and are never in this repository, which is public. The Turnstile site key in `feedback.js` is meant to be seen.

## Testing

`npm install && npm test` in this folder (Node 22.19 or newer) runs both programs with a database of their own and tries about a hundred ways in. `npm run sample` leaves them running with invented entries to look at.

## Setting it up

1. `npx wrangler login`, then `npx wrangler d1 create feedback`. Put the `database_id` into both `wrangler.jsonc`.
2. `npx wrangler d1 migrations apply feedback --remote -c intake/wrangler.jsonc`
3. `npx wrangler turnstile widget create ...` for `helpfulfool530.github.io`, or in the dashboard under Turnstile. The site key goes into `feedback.js`, the secret into `TURNSTILE_SECRET`.
4. `npx wrangler deploy -c intake/wrangler.jsonc`, then `npx wrangler secret put TURNSTILE_SECRET` and `SALT` (any long random text) with the same `-c`. The address of the intake with `/feedback` behind it goes into `feedback.js` and, as `connect-src`, into `feedback.html`.
5. `npx wrangler deploy -c desk/wrangler.jsonc`, then `npx wrangler secret put DESK_KEY` with the same `-c`: 32 random bytes as text, as from `openssl rand -base64 32`. Keep the key in a password manager. To change it, put a new one.

## Using it for another game

Load `feedback.js` with `data-game="silvae"` or `"hollow"` and call `Feedback.open({ place })`. If the game lives on another site, add that site to `ORIGINS` and to the Turnstile widget. A game outside the browser opens `feedback.html?place=...&revision=...&screen=...`.
