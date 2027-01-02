// Runs the intake and the desk on this computer with a database of their own, and tries to get past every lock.
//   npm install; npm test            prints what does not hold, and how many things do
//   npm run sample                   leaves it all running with invented entries, to look at: see the addresses it prints
// Cloudflare's robot check is played by a small server in here, so that forged answers can be tried too.
import { spawn, execFileSync } from 'child_process';
import { createServer } from 'http';
import { createHmac } from 'crypto';
import { readFileSync, writeFileSync, rmSync, mkdirSync } from 'fs';
import { fileURLToPath } from 'url';
import path from 'path';

const here = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), work = path.join(here, '.test'), stay = process.argv[2] === 'stay';
const GAME = process.env.GAME || 'http://127.0.0.1:18800'; // where the game is served when the form is tried in it
const PORT = { intake: 18787, strict: 18788, desk: 18789, fake: 18790, shut: 18791 };
const at = p => 'http://127.0.0.1:' + PORT[p], KEY = 'test-key-'.repeat(6);
rmSync(work, { recursive: true, force: true }); mkdirSync(work, { recursive: true });

// ---------- the small server that plays Cloudflare ----------

/** A cookie as the desk makes it, or a forged one. */
const soon = () => Math.floor(Date.now() / 1000) + 3600;
const note = (until = soon(), key = KEY) => '__Host-desk=' + until + '.' + createHmac('sha256', 'session ' + key).update(String(until)).digest('base64url');
const used = new Set();
const fake = createServer(async (q, r) => {
  const send = o => { r.setHeader('content-type', 'application/json'); r.end(JSON.stringify(o)); };
  let text = ''; for await (const c of q) text += c;
  const { secret, response: pass } = JSON.parse(text || '{}');
  // XXXX.DUMMY.TOKEN.XXXX is what Cloudflare's own test key gives in a real browser.
  const good = secret === 'test-secret' && (/^good-/.test(pass) ? !used.has(pass) : /^(elsewhere|login)-/.test(pass) || pass === 'XXXX.DUMMY.TOKEN.XXXX');
  if (/^good-/.test(pass)) used.add(pass);
  send({ success: good, hostname: /^elsewhere-/.test(pass) ? 'evil.example' : '127.0.0.1', action: /^login-/.test(pass) ? 'login' : 'feedback' });
}).listen(PORT.fake, '127.0.0.1');

// ---------- the two programs ----------

const wrangler = path.join(here, 'node_modules', 'wrangler', 'bin', 'wrangler.js'), running = [];
function settings(name, folder, vars, more = {}) {
  const set = JSON.parse(readFileSync(path.join(here, folder, 'wrangler.jsonc'), 'utf8').replace(/^\s*\/\/.*$/gm, ''));
  Object.assign(set, { name, main: path.join(here, folder, 'worker.js'), vars: { ...set.vars, ...vars } }, more);
  set.d1_databases[0].migrations_dir = path.join(here, 'migrations');
  const file = path.join(work, name + '.json'); writeFileSync(file, JSON.stringify(set, null, 1)); return file;
}
const safe = { TURNSTILE_SECRET: 'test-secret', SALT: 'test-salt', VERIFY: at('fake') + '/siteverify', ORIGINS: GAME };
const files = {
  intake: settings('intake', 'intake', { ...safe, PER_VISITOR: '100000', PER_DAY: '100000' }, { ratelimits: [{ name: 'QUICK', namespace_id: '1', simple: { limit: 100000, period: 60 } }] }),
  strict: settings('strict', 'intake', { ...safe, SALT: 'other-salt', PER_VISITOR: '3' }),
  desk: settings('desk', 'desk', { DESK_KEY: KEY }),
  // With a count of its own: under the same number the tries at the desk would be counted here too, and hide whether the key was refused.
  shut: settings('shut', 'desk', { DESK_KEY: 'short' }, { ratelimits: [{ name: 'QUICK', namespace_id: '2', simple: { limit: 5, period: 60 } }] }),
};
const env = { ...process.env, CI: '1', WRANGLER_SEND_METRICS: 'false' };
const d1 = (...a) => execFileSync(process.execPath, [wrangler, 'd1', ...a, '--local', '--persist-to', path.join(work, 'state'), '--config', files.desk], { cwd: work, env, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
const rows = sql => JSON.parse(d1('execute', 'feedback', '--json', '--command', sql))[0].results;
const end = code => { for (const r of running) { try { process.kill(-r.pid); } catch { } } fake.close(); process.exit(code); };
process.on('SIGINT', () => end(0)); process.on('SIGTERM', () => end(0));
d1('migrations', 'apply', 'feedback');
for (const name of Object.keys(files)) {
  const p = spawn(process.execPath, [wrangler, 'dev', '--config', files[name], '--port', PORT[name], '--ip', '127.0.0.1', '--inspector-port', '0', '--persist-to', path.join(work, 'state')], { cwd: work, env, detached: true, stdio: ['ignore', 'pipe', 'pipe'] });
  running.push(p); let log = ''; for (const s of [p.stdout, p.stderr]) s.on('data', d => { log += d; writeFileSync(path.join(work, name + '.log'), log); });
  for (let i = 0; ; i++) { try { await fetch(at(name)); break; } catch { } if (i > 240) { console.log(name + ' did not start, see .test/' + name + '.log'); end(1); } await new Promise(r => setTimeout(r, 250)); }
}

// ---------- trying the locks ----------

let held = 0, failed = 0, n = 0;
const must = (what, so, more = '') => { if (so) held++; else { failed++; console.log('NOT SO: ' + what + (more === '' ? '' : ' (' + more + ')')); } };
const fresh = () => 'good-' + ++n, entry = (o = {}) => ({ game: 'seminum', kind: 'bug', rating: 4, message: 'The snail stands still.', contact: '', revision: '104', place: 'The Clearing, year 1, spring', screen: '1600x900', pass: fresh(), ...o });
const post = (body, { to = 'intake', headers = {}, ...more } = {}) => fetch(at(to) + '/feedback', { method: 'POST', headers: { origin: GAME, 'content-type': 'application/json', ...headers }, body: typeof body === 'string' || body instanceof ReadableStream ? body : JSON.stringify(body), ...more });
const desk = (p, { as = note(), ...more } = {}) => fetch(at('desk') + p, { ...more, headers: { ...(as && { cookie: as }), ...more.headers } });
const all = async () => (await (await desk('/list')).json()).n;

async function refused(what, status, reply) { const r = await reply; must(what, r.status === status, r.status); await r.arrayBuffer(); }

let r = await post(entry({ contact: 'Ann' }));
must('a good entry is taken', r.status === 200 && (await r.json()).ok === true, r.status);
must('the game may read the answer', r.headers.get('access-control-allow-origin') === GAME);
let got = await (await desk('/list')).json();
must('and it is on the desk, unread, with all that was sent', got.n === 1 && got.fresh === 1 && got.rows[0].message === 'The snail stands still.' && got.rows[0].contact === 'Ann' && got.rows[0].rating === 4 && got.rows[0].place.startsWith('The Clearing'));
await refused('an entry without rating and name is taken', 200, post(entry({ rating: null, contact: undefined })));

const before = await all();
await refused('another site is turned away', 403, post(entry(), { headers: { origin: 'https://evil.example' } }));
await refused('a site whose name only begins like ours is turned away', 403, post(entry(), { headers: { origin: GAME + '.evil.example' } }));
await refused('a sender without a site is turned away', 403, post(entry(), { headers: { origin: 'null' } }));
await refused('a failed robot check is turned away', 403, post(entry({ pass: 'bad' })));
await refused('a pass from another site is turned away', 403, post(entry({ pass: 'elsewhere-1' })));
await refused('a pass for another form is turned away', 403, post(entry({ pass: 'login-1' })));
const once = fresh(); await (await post(entry({ pass: once }))).arrayBuffer();
await refused('a pass works only once', 403, post(entry({ pass: once })));
for (const [what, o] of Object.entries({ 'no pass': { pass: undefined }, 'a pass that is no text': { pass: { a: 1 } }, 'an unknown kind': { kind: 'admin' }, 'a kind that is a list': { kind: ['bug'] }, 'rating 6': { rating: 6 }, 'rating 0': { rating: 0 }, 'rating 1.5': { rating: 1.5 }, 'a rating as text': { rating: '5' },
  'an unknown game': { game: 'x' }, 'a made-up field': { seen: 1 }, 'a made-up number': { id: 1 }, 'an empty message': { message: ' \n ' }, 'a message of control signs': { message: '\u0000\u0001\u202E\u200F' }, 'a message that is no text': { message: { $gt: '' } }, 'a message that is too long': { message: 'a'.repeat(2001) },
  'a name that is too long': { contact: 'a'.repeat(81) }, 'a revision with code in it': { revision: '<b>1' }, 'a screen with code in it': { screen: '1x1;' }, 'a place that is too long': { place: 'a'.repeat(81) } })) await refused(what + ' is refused', 400, post(entry(o)));
for (const text of ['', 'not json', '[]', 'null', '5', '"bug"', '{"__proto__":{"game":"seminum"}}']) await refused('this is refused: ' + (text || 'nothing'), 400, post(text));
await refused('a large entry is refused', 413, post(entry({ message: 'a'.repeat(9000) })));
const flood = new ReadableStream({ start(c) { for (let i = 0; i < 40; i++) c.enqueue(new TextEncoder().encode('a'.repeat(1000))); c.close(); } });
await refused('so is one that does not tell its size', 413, post(flood, { duplex: 'half' }));
await refused('a form from a plain page is refused', 415, post('a=b', { headers: { 'content-type': 'text/plain' } }));
for (const method of ['GET', 'PUT', 'DELETE']) await refused('the intake gives nothing out: ' + method, 405, fetch(at('intake') + '/feedback', { method, headers: { origin: GAME } }));
for (const p of ['/', '/list', '/export.csv', '/.env', '/feedback/1']) await refused('the intake has nothing at ' + p, 404, fetch(at('intake') + p, { headers: { origin: GAME } }));
r = await fetch(at('intake') + '/feedback', { method: 'OPTIONS', headers: { origin: 'https://evil.example', 'access-control-request-method': 'POST' } });
must('another site gets no leave to send', r.status === 403 && !r.headers.get('access-control-allow-origin'));
must('none of that left anything behind but the one good entry', await all() === before + 1, await all() - before);

const wild = `<script>alert(1)</script><img src=x onerror=alert(2)>'); DROP TABLE feedback; --`;
await refused('code is taken as words', 200, post(entry({ message: wild, contact: '=HYPERLINK("http://evil.example")', place: 'a\u202Eb\nc' })));
got = await (await desk('/list?find=' + encodeURIComponent('DROP TABLE'))).json();
must('and is found again just as it was written', got.n === 1 && got.rows[0].message === wild && got.rows[0].place === 'ab c', JSON.stringify(got.rows[0]));
must('a search with code in it finds nothing and harms nothing', (await (await desk('/list?find=' + encodeURIComponent("' OR 1=1 --"))).json()).n === 0 && (await (await desk('/list?kind=' + encodeURIComponent("bug' OR '1'='1") + '&before=1%20OR%201')).json()).n === before + 2);
const sheet = await (await desk('/export.csv')).text();
must('a formula in the spreadsheet is made harmless', sheet.includes(`"'=HYPERLINK(""http://evil.example"")"`) && !/(^|,)"?=/m.test(sheet));

const day = soon();
for (const [what, as] of Object.entries({ 'nobody': null, 'an empty cookie': '__Host-desk=', 'a made-up cookie': '__Host-desk=9999999999.abc', 'a cookie made with another key': note(day, 'x'.repeat(54)), 'an old cookie': note(day - 7200), 'a cookie that was made to last longer': note(day).replace(String(day), String(day + 9999)),
  'a cookie with the key in it': '__Host-desk=' + KEY, 'a cookie with too much in it': note(day) + '.1', 'a cookie for ever': note('99999999999'), 'a cookie that is no number': note('1e9'), 'a cookie under another name': note(day).replace('__Host-desk', 'desk') })) {
  for (const p of ['/list', '/export.csv']) await refused(`${what} gets nothing from the desk at ${p}`, 403, desk(p, { as }));
  must(`${what} is asked for the key`, !(await (await desk('/', { as })).text()).includes('id="list"'));
  await refused(`${what} deletes nothing`, 403, desk('/delete', { as, method: 'POST', headers: { origin: at('desk'), 'x-desk': '1' }, body: '{"id":1}' }));
}
const enter = (key, { to = 'desk', headers = {} } = {}) => fetch(at(to) + '/enter', { method: 'POST', headers: { origin: at(to), 'x-desk': '1', 'content-type': 'application/json', ...headers }, body: typeof key === 'string' ? JSON.stringify({ key }) : JSON.stringify(key) });
await refused('another site cannot try keys', 403, enter(KEY, { headers: { origin: 'https://evil.example' } }));
r = await enter(KEY + '\n'); const given = r.headers.get('set-cookie') || '';
must('the key opens the desk', r.status === 200 && (await desk('/list', { as: given.split(';')[0] })).status === 200, r.status);
must('its cookie is kept from scripts, from other sites and from plain http', /; Secure; HttpOnly; SameSite=Strict$/.test(given) && /^__Host-desk=\d{10}\.[\w-]{43}; Path=\//.test(given), given);
for (const key of ['', KEY.slice(1), { key: [KEY] }, null]) await refused('a wrong key does not: ' + JSON.stringify(key).slice(0, 20), 403, enter(key));
await refused('after five tries the door stays shut for a while, even to the key', 429, enter(KEY));
await refused('a desk without a proper key lets nobody in', 403, enter('short', { to: 'shut' }));
await refused('not even with a cookie made from it', 403, fetch(at('shut') + '/list', { headers: { cookie: note(soon(), 'short') } }));
r = await desk('/leave', { method: 'POST', headers: { origin: at('desk'), 'x-desk': '1' }, body: '{}' });
must('signing out takes the cookie away', r.status === 200 && /^__Host-desk=; Path=\/; Max-Age=0;/.test(r.headers.get('set-cookie')));
await refused('another site cannot delete with the owner\'s sign-in', 403, desk('/delete', { method: 'POST', headers: { origin: 'https://evil.example', 'x-desk': '1' }, body: '{"id":1}' }));
await refused('nor a plain form', 403, desk('/delete', { method: 'POST', headers: { origin: at('desk') }, body: '{"id":1}' }));
await refused('a delete needs a number', 400, desk('/delete', { method: 'POST', headers: { origin: at('desk'), 'x-desk': '1' }, body: '{"id":"1 OR 1=1"}' }));
const mine = { method: 'POST', headers: { origin: at('desk'), 'x-desk': '1' } };
await refused('the owner marks one as read', 200, desk('/seen', { ...mine, body: '{"id":1,"seen":true}' }));
must('and it is read', (await (await desk('/list?seen=0')).json()).n === before + 1);
const had = await all(); await refused('the owner deletes one', 200, desk('/delete', { ...mine, body: '{"id":1}' })); must('and only that one is gone', await all() === had - 1);
r = await desk('/'); const csp = r.headers.get('content-security-policy') || '', text = await r.text(), number = csp.match(/script-src 'nonce-([^']+)'/)?.[1];
must('the desk runs only its own script', r.status === 200 && number && !csp.includes('unsafe') && text.includes(`<script nonce="${number}">`) && !text.includes('{{once}}') && (await desk('/')).headers.get('content-security-policy') !== csp);
must('no other page can hold the desk in a frame', csp.includes("frame-ancestors 'none'") && r.headers.get('x-frame-options') === 'DENY');

const quick = []; for (let i = 0; i < 9; i++) quick.push((await post(entry(), { to: 'strict' })).status);
must('a visitor gets three in, as set for this test, and no more', quick.filter(s => s === 200).length === 3 && quick.filter(s => s === 429).length === 6, quick.join(' '));
const robots = []; for (let i = 0; i < 9; i++) robots.push((await post(entry({ pass: 'bad' }), { to: 'strict' })).status);
must('a flood is stopped before the robot check', robots.includes(429) && !robots.includes(200), robots.join(' '));
const visits = JSON.stringify(rows('SELECT * FROM visits')), stored = visits + JSON.stringify(rows('SELECT * FROM feedback'));
must('no address is stored', !/127\.0\.0\.1|::1|"0:0/.test(stored) && /"who":"[0-9a-f]{24}"/.test(visits), visits);
const counted = rows("SELECT n FROM visits WHERE who = '*'")[0].n, real = rows('SELECT COUNT(*) AS n FROM feedback')[0].n;
must('robots do not use up the day', counted === real + 1, counted + ' counted, ' + real + ' kept and one deleted');

console.log(failed ? `${failed} of ${held + failed} do not hold` : `all ${held} hold`);
if (!stay) end(failed ? 1 : 0);

// ---------- something to look at ----------

rows('DELETE FROM feedback');
const some = [['praise', 5, 'I love opening the packets. The little drawings in the margins made me laugh.', 'Sample tester 1', 'The Clearing, year 2, summer'], ['bug', 2, 'The sound went away after I turned my phone sideways.\n\nIt came back when I reloaded the page.', '', 'The Stream Bank, year 1, winter, The Beaver Abbot'],
  ['idea', 4, 'Could the map show which boss waits in each wood before I choose where to go?', 'Sample tester 2', 'The valley map'], ['bug', null, wild, '', 'The Clearing, year 1, spring, The Great Snail'], ['other', 3, 'How long is a whole game meant to take? I have played for two hours and I am in the second wood.', '', 'The Stream Bank, year 3, autumn'], ['praise', 5, 'The snail with the castle on its back!', '', 'The Clearing, year 1, spring, The Great Snail']];
for (const [kind, rating, message, contact, place] of some) await post(entry({ kind, rating, message, contact, place }));
console.log(`The reading page: ${at('desk')}/  Its key: ${KEY}\nThe form sends to: ${at('intake')}/feedback from ${GAME}. Put that and Cloudflare's test key 1x00000000000000000000AA into the built feedback.js.\nCtrl+C ends it.`);
