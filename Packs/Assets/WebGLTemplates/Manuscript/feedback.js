// The feedback form, for any of the games and for feedback.html. It is plain page, not drawn by Unity, so that a phone's keyboard, a screen
// reader and copy and paste work. How it is kept safe is told in Feedback/README.md. Nothing in this file is secret.
//   <script src="feedback.js" data-game="seminum"></script>       data-sample: shows the form, sends nothing
//   Feedback.open({ place: 'The Clearing, year 2, summer' }, () => { /* it was closed */ });
(() => {
  // Where it goes, and the public half of the robot check (Cloudflare Turnstile). While they are empty the game shows no button.
  const ENDPOINT = '', SITEKEY = '';

  const own = document.currentScript.dataset, sample = 'sample' in own;
  const MOST = 2000, DRAFT = 'feedback_draft';
  const version = document.getElementById('version')?.textContent.match(/(\d{1,6}\+?)\s*$/)?.[1] || '';
  const KINDS = [
    ['bug', 'Something is broken', 'What happened, and what did you expect?'],
    ['idea', 'An idea', 'What would make the game better?'],
    ['praise', 'Something I like', 'What should stay just as it is?'],
    ['other', 'Something else', 'What is on your mind?'],
  ];
  const TROUBLE = {
    'too fast': 'That was quick. Wait a minute, then press Send again.',
    'enough for today': 'You have sent a lot today, thank you. Send the rest tomorrow.',
    'full for today': 'The box is full for today. Try again tomorrow.',
    'robot check': 'The robot check did not pass. Do it again, then press Send.',
  };
  const LOOK = `
    .fb { box-sizing: border-box; width: min(620px, 100vw - 20px); max-height: calc(100dvh - 20px); margin: auto; padding: 0; overflow: auto; overscroll-behavior: contain;
      border: 2px solid #a8302a; outline: 1px solid #d9a83a; outline-offset: -7px; border-radius: 6px; background: #f6e9c6; color: #2a1a10;
      font: 17px/1.45 Georgia, 'Times New Roman', serif; -webkit-user-select: text; user-select: text; -webkit-touch-callout: default; }
    .fb::backdrop { background: rgba(35, 22, 15, .74); }
    .fb * { box-sizing: border-box; }
    .fb form, .fb .fb-end { display: grid; gap: 16px; padding: 24px 26px 22px; }
    .fb h2 { margin: 0; font: 34px/1.1 'Uncial Antiqua', Georgia, serif; color: #9c2620; }
    .fb p { margin: 0; }
    .fb .fb-small { font-size: 14.5px; color: #5e4530; }
    .fb fieldset { min-width: 0; margin: 0; padding: 0; border: 0; }
    .fb legend, .fb .fb-name { display: block; margin-bottom: 6px; padding: 0; font-weight: bold; }
    .fb .fb-opt { font-weight: normal; color: #5e4530; }
    .fb .fb-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(128px, 1fr)); gap: 8px; }
    .fb .fb-rate { display: flex; align-items: center; gap: 8px; }
    .fb .fb-pick { position: relative; display: grid; place-items: center; min-height: 44px; padding: 6px 8px; border: 1px solid #b08d4f; border-radius: 5px; background: #fdf6e0; text-align: center; line-height: 1.2; cursor: pointer; }
    .fb .fb-rate .fb-pick { flex: 0 1 46px; }
    .fb .fb-pick input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0; opacity: 0; cursor: pointer; }
    .fb .fb-pick:has(:checked) { border-color: #9c2620; background: #9c2620; color: #fdf6e0; }
    .fb .fb-pick:has(:focus-visible), .fb textarea:focus-visible, .fb .fb-line:focus-visible, .fb button:focus-visible { outline: 3px solid #27448c; outline-offset: 2px; }
    .fb textarea, .fb .fb-line { display: block; width: 100%; padding: 10px 12px; border: 1px solid #b08d4f; border-radius: 5px; background: #fffaf0; color: inherit; font: inherit; }
    .fb textarea { min-height: 130px; resize: vertical; }
    .fb ::placeholder { color: #7a6248; opacity: 1; }
    .fb .fb-count { margin-top: 4px; text-align: right; font-variant-numeric: tabular-nums; }
    .fb .fb-check { min-height: 65px; }
    .fb .fb-check:empty { display: none; }
    .fb .fb-said:empty { display: none; }
    .fb .fb-said { padding: 10px 12px; border-left: 4px solid #9c2620; background: #fbdcc8; }
    .fb .fb-foot { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 10px; }
    .fb button { min-height: 46px; padding: 8px 24px; border: 2px solid #a8302a; border-radius: 6px; background: #e6bd55; color: #2a1a10; font: 18px Georgia, serif; cursor: pointer; }
    .fb button.fb-quiet { border-color: #b08d4f; background: transparent; }
    .fb button:disabled { opacity: .55; cursor: default; }
    @media (max-width: 480px) { .fb form, .fb .fb-end { padding: 20px 18px 18px; } .fb .fb-foot button { flex: 1; } .fb .fb-row { grid-template-columns: 1fr 1fr; } }
  `;

  /** Builds a piece of the page. Words always go in as words, never as code. */
  function make(tag, set = {}, ...within) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(set)) if (k in e && k !== 'list') e[k] = v; else e.setAttribute(k, v);
    e.append(...within);
    return e;
  }

  let robots; // the robot check's own script, fetched from Cloudflare when the form is first opened
  const fetchRobots = () => robots ??= new Promise((yes, no) => {
    document.head.append(make('script', { src: 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit', async: true, onload: yes, onerror: () => { robots = null; no(); } }));
  });

  function kept() { try { return JSON.parse(localStorage.getItem(DRAFT)) || {}; } catch { return {}; } }
  function keep(draft) { try { draft ? localStorage.setItem(DRAFT, JSON.stringify(draft)) : localStorage.removeItem(DRAFT); } catch { } }

  let styled = false, shown = null;

  function open(about = {}, closed = () => { }) {
    if (shown) return;
    if (!styled) { styled = true; document.head.append(make('style', { textContent: LOOK })); }
    const draft = kept();
    const revision = /^\d{1,6}\+?$/.test(about.revision || '') ? about.revision : version;
    const screen = /^\d{2,5}x\d{2,5}$/.test(about.screen || '') ? about.screen : innerWidth + 'x' + innerHeight;
    const place = String(about.place || '').slice(0, 80);
    const game = own.game || 'seminum';

    const pick = (name, value, label, on, more = {}) => make('label', { className: 'fb-pick' }, make('input', { type: 'radio', name, value, checked: on, ...more }), make('span', { textContent: label }));
    const kinds = make('div', { className: 'fb-row' }, ...KINDS.map(([value, label]) => pick('kind', value, label, (draft.kind || 'bug') === value)));
    const rates = make('div', { className: 'fb-rate' }, make('span', { className: 'fb-small', textContent: 'Poor' }),
      ...[1, 2, 3, 4, 5].map(n => pick('rating', n, n, draft.rating === n, { ariaLabel: n + ' of 5' })), make('span', { className: 'fb-small', textContent: 'Great' }));
    const message = make('textarea', { name: 'message', id: 'fb-message', maxLength: MOST, required: true, value: draft.message || '' });
    const count = make('div', { className: 'fb-small fb-count' });
    const contact = make('input', { className: 'fb-line', type: 'text', name: 'contact', id: 'fb-contact', maxLength: 80, autocomplete: 'off', value: draft.contact || '' });
    const check = make('div', { className: 'fb-check' });
    const said = make('p', { className: 'fb-said', role: 'alert' });
    const send = make('button', { type: 'submit', textContent: 'Send' });
    const form = make('form', { noValidate: true },
      make('h2', { id: 'fb-title', textContent: 'Feedback' }),
      make('p', { textContent: 'What you write goes straight to the makers of this game.' }),
      make('fieldset', {}, make('legend', { textContent: 'What is it about?' }), kinds),
      make('div', {}, make('label', { className: 'fb-name', htmlFor: 'fb-message', textContent: 'Your message' }), message, count),
      make('fieldset', {}, make('legend', {}, 'How do you like the game so far? ', make('span', { className: 'fb-opt', textContent: '(optional)' })), rates),
      make('div', {}, make('label', { className: 'fb-name', htmlFor: 'fb-contact' }, 'Your name, or how to reach you ', make('span', { className: 'fb-opt', textContent: '(optional)' })), contact),
      make('p', { className: 'fb-small', textContent: 'Sent along with it: ' + [revision && 'revision ' + revision, place, 'screen ' + screen].filter(Boolean).join(' · ') + '. Your internet address is not kept. Please leave out passwords and anything private.' }),
      check, said,
      make('div', { className: 'fb-foot' }, make('button', { type: 'button', className: 'fb-quiet', textContent: 'Back to the game', onclick: () => dialog.close() }), send));
    const dialog = make('dialog', { className: 'fb' }, form);
    dialog.setAttribute('aria-labelledby', 'fb-title');

    const now = () => ({ kind: form.elements.kind.value, rating: Number(form.elements.rating.value) || null, message: message.value, contact: contact.value });
    const tell = () => {
      message.placeholder = KINDS.find(k => k[0] === form.elements.kind.value)[2];
      count.textContent = message.value.length + ' of ' + MOST;
    };
    // A chosen rating can be taken back by pressing it again.
    let was = draft.rating || null;
    rates.addEventListener('click', e => { if (e.target.type !== 'radio') return; const n = Number(e.target.value); if (was === n) { e.target.checked = false; was = null; keep(now()); } else was = n; });
    form.addEventListener('input', () => { tell(); keep(now()); said.textContent = ''; });
    for (const kind of ['keydown', 'keyup', 'keypress']) dialog.addEventListener(kind, e => e.stopPropagation()); // the game does not hear them
    tell();

    let pass = '', robot = null;
    const putAway = () => { if (robot !== null) window.turnstile.remove(robot); robot = null; };
    const again = () => { pass = ''; if (robot !== null) window.turnstile.reset(robot); };
    if (!sample) fetchRobots().then(() => {
      if (!dialog.isConnected) return;
      robot = window.turnstile.render(check, { sitekey: SITEKEY, action: 'feedback', theme: 'light', size: 'flexible',
        callback: p => { pass = p; said.textContent = ''; }, 'expired-callback': again, 'timeout-callback': again, 'error-callback': () => { pass = ''; said.textContent = 'The robot check could not run. Check your connection, or turn off a blocker for this page.'; return true; } });
    }).catch(() => { said.textContent = 'The robot check could not be loaded. Check your connection, or turn off a blocker for this page. Your words are kept.'; });

    form.addEventListener('submit', async e => {
      e.preventDefault();
      if (message.value.trim().length < 3) { said.textContent = 'Write a few words first.'; message.focus(); return; }
      if (!sample && !pass) { said.textContent = 'Wait for the robot check to finish, then press Send.'; return; }
      send.disabled = true; send.textContent = 'Sending'; said.textContent = '';
      try {
        if (!sample) {
          const reply = await fetch(ENDPOINT, { method: 'POST', credentials: 'omit', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ game, ...now(), revision, place, screen, pass }) });
          if (!reply.ok) throw (await reply.json().catch(() => ({}))).error;
        }
        keep(null);
        const end = make('div', { className: 'fb-end' }, make('h2', { id: 'fb-title', textContent: 'Thank you' }),
          make('p', { role: 'status', textContent: sample ? 'This is only a sample, so nothing was sent.' : 'Your message has arrived, and it will be read.' }),
          make('div', { className: 'fb-foot' }, make('button', { type: 'button', textContent: 'Back to the game', autofocus: true, onclick: () => dialog.close() })));
        putAway();
        form.replaceWith(end);
        end.querySelector('button').focus();
      } catch (why) {
        said.textContent = TROUBLE[why] || 'It could not be sent. Check your connection and try again. Your words are kept here.';
        send.disabled = false; send.textContent = 'Send';
        said.scrollIntoView({ block: 'nearest' }); // on a phone it may stand below the edge
        again(); // a pass is good for one try only
      }
    });

    dialog.addEventListener('close', () => { putAway(); dialog.remove(); shown = null; closed(); });
    document.body.append(dialog);
    shown = dialog;
    dialog.showModal();
    if (!matchMedia('(pointer: coarse)').matches) message.focus(); // on a phone the keyboard would hide the rest
  }

  window.Feedback = { ready: sample || !!(ENDPOINT && SITEKEY), open };
})();
