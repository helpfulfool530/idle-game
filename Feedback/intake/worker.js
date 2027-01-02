// Takes feedback from the games. Everyone can reach this, so it trusts nothing that it is sent:
// every entry needs a fresh pass from Turnstile (the robot check), is held to the limits below, and is checked field by field.
// It can only add. Nothing here reads feedback back; that is the desk's work, behind a sign-in.

const MOST_BYTES = 8192;
const GAMES = ['seminum', 'silvae', 'hollow'];
const KINDS = ['bug', 'idea', 'praise', 'other'];
const FIELDS = ['game', 'kind', 'rating', 'message', 'contact', 'revision', 'place', 'screen', 'pass'];

class Refused extends Error { constructor(status, why) { super(why); this.status = status; } }

export default {
  async fetch(request, env, ctx) {
    const origins = (env.ORIGINS || '').split(',').map(o => o.trim()).filter(Boolean);
    const from = request.headers.get('origin') || '';
    const known = origins.includes(from);
    const answer = (status, body) => new Response(body ? JSON.stringify(body) : null, {
      status,
      headers: {
        'content-type': 'application/json; charset=utf-8', 'cache-control': 'no-store', 'x-content-type-options': 'nosniff', vary: 'Origin',
        ...(known && { 'access-control-allow-origin': from, 'access-control-allow-methods': 'POST', 'access-control-allow-headers': 'content-type', 'access-control-max-age': '86400' }),
      },
    });
    try {
      if (new URL(request.url).pathname !== '/feedback') throw new Refused(404, 'nothing here');
      if (!known) throw new Refused(403, 'not from the game');
      if (request.method === 'OPTIONS') return answer(204);
      if (request.method !== 'POST') throw new Refused(405, 'only post');
      if (!/^application\/json\b/i.test(request.headers.get('content-type') || '')) throw new Refused(415, 'only json');
      if (!env.TURNSTILE_SECRET || !env.SALT || !env.QUICK) throw new Error('not set up'); // better shut than open

      const address = place(request.headers.get('cf-connecting-ip') || '');
      if (!(await env.QUICK.limit({ key: address })).success) throw new Refused(429, 'too fast');

      const entry = check(await read(request));
      await human(entry.pass, env, origins);

      // Counted only after the robot check, so that robots cannot use up the day for everyone.
      const day = new Date().toISOString().slice(0, 10);
      const who = await code(env.SALT, day + ' ' + address);
      if (await count(env.DB, day, who) > Number(env.PER_VISITOR || 20)) throw new Refused(429, 'enough for today');
      if (await count(env.DB, day, '*') > Number(env.PER_DAY || 500)) throw new Refused(429, 'full for today');

      await env.DB.prepare('INSERT INTO feedback (at, game, kind, rating, message, contact, revision, place, screen) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)')
        .bind(new Date().toISOString(), entry.game, entry.kind, entry.rating, entry.message, entry.contact, entry.revision, entry.place, entry.screen).run();
      ctx.waitUntil(env.DB.prepare('DELETE FROM visits WHERE day < ?').bind(day).run());
      return answer(200, { ok: true });
    } catch (e) {
      if (e instanceof Refused) return answer(e.status, { error: e.message });
      console.error(e.message);
      return answer(503, { error: 'not now' });
    }
  },
};

/** One visitor: a whole address of the old kind, or the network half of a new one, since a single home holds countless of those. */
function place(ip) {
  if (!ip.includes(':')) return ip;
  const [head, tail = ''] = ip.split('::'), a = head.split(':').filter(Boolean), b = tail.split(':').filter(Boolean);
  const all = ip.includes('::') ? [...a, ...Array(Math.max(0, 8 - a.length - b.length)).fill('0'), ...b] : a;
  return all.slice(0, 4).map(p => p.toLowerCase().replace(/^0+(?=.)/, '')).join(':');
}

/** Reads no more than is allowed, whatever the sender says about the size. */
async function read(request) {
  if (Number(request.headers.get('content-length')) > MOST_BYTES) throw new Refused(413, 'too long');
  if (!request.body) throw new Refused(400, 'empty');
  const parts = [], reader = request.body.getReader();
  let size = 0;
  for (let next; !(next = await reader.read()).done;) {
    if ((size += next.value.byteLength) > MOST_BYTES) { await reader.cancel(); throw new Refused(413, 'too long'); }
    parts.push(next.value);
  }
  try { return JSON.parse(await new Blob(parts).text()); } catch { throw new Refused(400, 'not json'); }
}

/** Words as they were written, without control signs and without the marks that turn the direction of a line around to mislead. */
function words(value, name, least, most, lines) {
  if (value === undefined) value = '';
  if (typeof value !== 'string') throw new Refused(400, name);
  value = value.toWellFormed().normalize('NFC').replace(/\r\n?/g, '\n').replace(/\t/g, ' ')
    .replace(/[\u0000-\u0009\u000B-\u001F\u007F-\u009F\u200E\u200F\u2028-\u202E\u2066-\u2069\uFEFF]/g, '');
  if (!lines) value = value.replace(/\n/g, ' ');
  value = value.trim();
  const long = [...value].length;
  if (long < least || long > most) throw new Refused(400, name);
  return value;
}

function check(sent) {
  if (!sent || typeof sent !== 'object' || Array.isArray(sent)) throw new Refused(400, 'not an entry');
  for (const key of Object.keys(sent)) if (!FIELDS.includes(key)) throw new Refused(400, 'unknown field');
  const { game, kind, rating = null, revision = '', screen = '', pass } = sent;
  if (!GAMES.includes(game)) throw new Refused(400, 'game');
  if (!KINDS.includes(kind)) throw new Refused(400, 'kind');
  if (rating !== null && !(Number.isInteger(rating) && rating >= 1 && rating <= 5)) throw new Refused(400, 'rating');
  if (typeof revision !== 'string' || !/^(\d{1,6}\+?)?$/.test(revision)) throw new Refused(400, 'revision');
  if (typeof screen !== 'string' || !/^(\d{2,5}x\d{2,5})?$/.test(screen)) throw new Refused(400, 'screen');
  if (typeof pass !== 'string' || !pass || pass.length > 2048) throw new Refused(400, 'pass');
  return { game, kind, rating, revision, screen, pass, message: words(sent.message, 'message', 3, 2000, true), contact: words(sent.contact, 'contact', 0, 80), place: words(sent.place, 'place', 0, 80) };
}

/** Asks Cloudflare whether the pass is real, unused, and was given on one of our own pages for this form. */
async function human(pass, env, origins) {
  const reply = await fetch(env.VERIFY || 'https://challenges.cloudflare.com/turnstile/v0/siteverify', {
    method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ secret: env.TURNSTILE_SECRET, response: pass }),
  });
  const said = await reply.json();
  const ours = origins.map(o => new URL(o).hostname);
  if (said.success !== true || said.action !== 'feedback' || !ours.includes(said.hostname)) throw new Refused(403, 'robot check');
}

async function code(salt, text) {
  const key = await crypto.subtle.importKey('raw', new TextEncoder().encode(salt), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']);
  const mark = new Uint8Array(await crypto.subtle.sign('HMAC', key, new TextEncoder().encode(text)));
  return [...mark.slice(0, 12)].map(b => b.toString(16).padStart(2, '0')).join('');
}

async function count(db, day, who) {
  return (await db.prepare('INSERT INTO visits (day, who, n) VALUES (?, ?, 1) ON CONFLICT (day, who) DO UPDATE SET n = n + 1 RETURNING n').bind(day, who).first()).n;
}
