// The page on which the feedback is read. Cloudflare Access asks for a sign-in before a request comes this far. This program does not
// rely on that: it checks the signed note that Access sends along, and whoever has none, or another's, gets nothing at all.
import page from './page.html';

const KINDS = ['bug', 'idea', 'praise', 'other'];
const PAGE = 50;

export default {
  async fetch(request, env) {
    try {
      if (!(await owner(request, env))) return say(403, 'Not for you.');
      const url = new URL(request.url), path = request.method + ' ' + url.pathname;
      if (path === 'GET /') return show();
      if (path === 'GET /list') return json(await list(env.DB, url.searchParams));
      if (path === 'GET /export.csv') return sheet(env.DB, url.searchParams);
      if (path === 'POST /seen' || path === 'POST /delete') {
        // Another site open in the same browser could send a request with the owner's sign-in on it. It cannot send this one.
        if (request.headers.get('origin') !== url.origin || request.headers.get('x-desk') !== '1') return say(403, 'Not from this page.');
        const { id, seen } = await request.json().catch(() => ({}));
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

let keys = [], keysFrom = '', fetched = 0;

async function key(team, kid) {
  const find = () => keysFrom === team && keys.find(k => k.kid === kid);
  // Cloudflare changes its keys every few weeks. An unknown one is looked up, but not more than once in ten seconds.
  if ((!find() || Date.now() - fetched > 3600e3) && (keysFrom !== team || Date.now() - fetched > 10e3)) {
    const reply = await fetch(team + '/cdn-cgi/access/certs');
    if (!reply.ok) throw new Error('no keys from Access');
    keys = (await reply.json()).keys; keysFrom = team; fetched = Date.now();
  }
  return find();
}

const bytes = text => Uint8Array.from(atob(text.replace(/-/g, '+').replace(/_/g, '/')), c => c.charCodeAt(0));
const part = text => JSON.parse(new TextDecoder().decode(bytes(text)));

async function owner(request, env) {
  const owners = (env.OWNERS || '').toLowerCase().split(',').map(o => o.trim()).filter(Boolean);
  if (!env.TEAM || !env.AUD || !owners.length) return false;
  try {
    const note = (request.headers.get('cf-access-jwt-assertion') || '').split('.');
    if (note.length !== 3) return false;
    const head = part(note[0]), claims = part(note[1]), now = Date.now() / 1000;
    if (head.alg !== 'RS256' || typeof head.kid !== 'string') return false;
    const found = await key(env.TEAM, head.kid);
    if (!found) return false;
    const k = await crypto.subtle.importKey('jwk', { kty: 'RSA', n: found.n, e: found.e }, { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, false, ['verify']);
    if (!(await crypto.subtle.verify('RSASSA-PKCS1-v1_5', k, bytes(note[2]), new TextEncoder().encode(note[0] + '.' + note[1])))) return false;
    return claims.iss === env.TEAM && [].concat(claims.aud).includes(env.AUD) && claims.exp > now && !(claims.nbf > now + 60)
      && typeof claims.email === 'string' && owners.includes(claims.email.toLowerCase());
  } catch (e) { console.error(e.message); return false; }
}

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
function show() {
  const once = crypto.randomUUID();
  return new Response(page.replaceAll('{{once}}', once), { headers: {
    ...SAFE, 'content-type': 'text/html; charset=utf-8',
    'content-security-policy': `default-src 'none'; script-src 'nonce-${once}'; style-src 'nonce-${once}'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'`,
  } });
}
