// The page on which the feedback is read. Whoever has not shown the key gets a page that asks for it, and nothing else at all.
import page from './page.html';
import door from './door.html';

const KINDS = ['bug', 'idea', 'praise', 'other'];
const PAGE = 50;

export default {
  async fetch(request, env) {
    try {
      const url = new URL(request.url), path = request.method + ' ' + url.pathname;
      // Another site open in the same browser could send a request in the owner's name. It cannot send one with these two on it.
      const ours = request.headers.get('origin') === url.origin && request.headers.get('x-desk') === '1';
      if (request.method === 'POST' && !ours) return say(403, 'Not from this page.');
      if (path === 'POST /enter') return enter(request, env);
      if (!(await owner(request, env))) return path === 'GET /' ? show(door) : say(403, 'Not for you.');
      if (path === 'GET /') return show(page);
      if (path === 'POST /leave') return pass('', 0);
      if (path === 'GET /list') return json(await list(env.DB, url.searchParams));
      if (path === 'GET /export.csv') return sheet(env.DB, url.searchParams);
      if (path === 'POST /seen' || path === 'POST /delete') {
        const { id, seen } = await request.json().catch(() => ({})) ?? {};
        if (!Number.isSafeInteger(id) || id < 1) return say(400, 'Which one?');
        const done = path === 'POST /delete'
          ? await env.DB.prepare('DELETE FROM feedback WHERE id = ?').bind(id).run()
          : await env.DB.prepare('UPDATE feedback SET seen = ? WHERE id = ?').bind(seen === true ? 1 : 0, id).run();
        return json({ changed: done.meta.changes });
      }
      return say(404, 'Nothing here.');
    } catch (e) {
      console.error(e.message);
      return say(503, 'Not now. Try again in a little while.');
    }
  },
};

// ---------- who is asking ----------

// The desk has one key: a long random text that only the owner has. It is far too long to be guessed. Whoever shows it gets a signed cookie
// for this browser. The signature is made with the key, so a new key puts every browser out at once.
const COOKIE = '__Host-desk', DAYS = 30;
const text = words => new TextEncoder().encode(words);

async function sign(key, words) {
  const k = await crypto.subtle.importKey('raw', text('session ' + key), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']);
  return btoa(String.fromCharCode(...new Uint8Array(await crypto.subtle.sign('HMAC', k, text(words))))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

/** Compares without telling by the time it takes how much was right. */
async function same(a, b) {
  const [x, y] = (await Promise.all([a, b].map(v => crypto.subtle.digest('SHA-256', text(v))))).map(d => new Uint8Array(d));
  let off = 0;
  for (let i = 0; i < x.length; i++) off |= x[i] ^ y[i];
  return off === 0;
}

const keyOf = env => typeof env.DESK_KEY === 'string' && env.DESK_KEY.length >= 40 ? env.DESK_KEY : null; // without a good key nobody gets in

async function owner(request, env) {
  const key = keyOf(env);
  const note = (request.headers.get('cookie') || '').split(/;\s*/).find(c => c.startsWith(COOKIE + '='))?.slice(COOKIE.length + 1) || '';
  const [until, mark, more] = note.split('.');
  if (!key || !mark || more !== undefined || !/^\d{10}$/.test(until)) return false;
  return await same(mark, await sign(key, until)) && Number(until) > Date.now() / 1000;
}

async function enter(request, env) {
  if (!env.QUICK || !(await env.QUICK.limit({ key: 'enter ' + (request.headers.get('cf-connecting-ip') || '') })).success) return say(429, 'Too many tries. Wait a minute.');
  const key = keyOf(env), { key: shown } = await request.json().catch(() => ({})) ?? {};
  if (!key || typeof shown !== 'string' || shown.length > 200 || !(await same(shown.trim(), key))) return say(403, 'That is not the key.');
  const until = String(Math.floor(Date.now() / 1000) + DAYS * 86400);
  return pass(`${until}.${await sign(key, until)}`, DAYS * 86400);
}
const pass = (note, seconds) => new Response('{}', { headers: { ...SAFE, 'content-type': 'application/json; charset=utf-8', 'set-cookie': `${COOKIE}=${note}; Path=/; Max-Age=${seconds}; Secure; HttpOnly; SameSite=Strict` } });

// ---------- what is asked for ----------

function asked(q) {
  const where = [], with_ = [];
  const add = (sql, ...values) => { where.push(sql); with_.push(...values); };
  if (KINDS.includes(q.get('kind'))) add('kind = ?', q.get('kind'));
  if (/^[1-5]$/.test(q.get('rating'))) add('rating = ?', Number(q.get('rating')));
  if (q.get('revision')) add('revision = ?', q.get('revision').slice(0, 12));
  if (q.get('game')) add('game = ?', q.get('game').slice(0, 20));
  if (q.get('seen') === '0') add('seen = 0');
  if (q.get('find')) { const find = q.get('find').slice(0, 100).toLowerCase(); add('(instr(lower(message), ?) > 0 OR instr(lower(contact), ?) > 0 OR instr(lower(place), ?) > 0)', find, find, find); }
  return { add, sql: () => where.length ? ' WHERE ' + where.join(' AND ') : '', with_ };
}

async function list(db, q) {
  const all = asked(q), some = asked(q), before = Number(q.get('before'));
  if (Number.isSafeInteger(before) && before > 0) some.add('id < ?', before);
  const [rows, sums, revisions, games] = await db.batch([
    db.prepare('SELECT * FROM feedback' + some.sql() + ' ORDER BY id DESC LIMIT ' + (PAGE + 1)).bind(...some.with_),
    db.prepare("SELECT COUNT(*) AS n, COALESCE(SUM(seen = 0), 0) AS fresh, COALESCE(SUM(kind = 'bug'), 0) AS bugs, AVG(rating) AS rating FROM feedback" + all.sql()).bind(...all.with_),
    db.prepare('SELECT DISTINCT revision FROM feedback ORDER BY CAST(revision AS INTEGER) DESC LIMIT 100'),
    db.prepare('SELECT DISTINCT game FROM feedback ORDER BY game'),
  ]);
  return { rows: rows.results.slice(0, PAGE), more: rows.results.length > PAGE, ...sums.results[0], revisions: revisions.results.map(r => r.revision), games: games.results.map(r => r.game) };
}

/** A spreadsheet takes a cell that begins with one of these signs for a formula and runs it, so such a cell gets a ' in front. */
const cell = v => { let s = String(v ?? ''); if (/^\s*[=+\-@\t\r]/.test(s)) s = "'" + s; return '"' + s.replace(/"/g, '""') + '"'; };

async function sheet(db, q) {
  const a = asked(q), columns = ['id', 'at', 'game', 'kind', 'rating', 'message', 'contact', 'revision', 'place', 'screen', 'seen'];
  const { results } = await db.prepare('SELECT * FROM feedback' + a.sql() + ' ORDER BY id DESC LIMIT 10000').bind(...a.with_).all();
  const text = '\uFEFF' + [columns.join(','), ...results.map(r => columns.map(c => cell(r[c])).join(','))].join('\r\n') + '\r\n';
  return new Response(text, { headers: { ...SAFE, 'content-type': 'text/csv; charset=utf-8', 'content-disposition': 'attachment; filename="feedback.csv"' } });
}

// ---------- answers ----------

const SAFE = {
  'cache-control': 'no-store', 'x-content-type-options': 'nosniff', 'x-frame-options': 'DENY', 'referrer-policy': 'no-referrer',
  'cross-origin-opener-policy': 'same-origin', 'cross-origin-resource-policy': 'same-origin', 'content-security-policy': "default-src 'none'; frame-ancestors 'none'",
};
const say = (status, words) => new Response(words, { status, headers: { ...SAFE, 'content-type': 'text/plain; charset=utf-8' } });
const json = body => new Response(JSON.stringify(body), { headers: { ...SAFE, 'content-type': 'application/json; charset=utf-8' } });

/** Only the script and the style that carry this answer's own number run. Should words of a stranger ever get into the page as code, they would not. */
function show(what) {
  const once = crypto.randomUUID();
  return new Response(what.replaceAll('{{once}}', once), { headers: {
    ...SAFE, 'content-type': 'text/html; charset=utf-8',
    'content-security-policy': `default-src 'none'; script-src 'nonce-${once}'; style-src 'nonce-${once}'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'`,
  } });
}
