// Tabeller → "Øv en tabel": type the answers or say them into the microphone. A finished table gives XP,
// and tables in a row give bonus gold (the server decides both – see Core.Progress.TablePractice).
(function () {
  'use strict';

  // ---------------------------------------------------------------- Danish numbers in what was heard
  const UNITS = new Map(Object.entries({
    nul: 0, en: 1, et: 1, 'én': 1, 'ét': 1, to: 2, tre: 3, fire: 4, fem: 5, seks: 6, syv: 7, otte: 8, ni: 9, ti: 10,
    elleve: 11, tolv: 12, tretten: 13, fjorten: 14, femten: 15, seksten: 16, sytten: 17, atten: 18, nitten: 19,
  }));
  const TENS = new Map(Object.entries({
    tyve: 20, tredive: 30, fyrre: 40, fyrretyve: 40, halvtreds: 50, halvtredsindstyve: 50, tres: 60, tresindstyve: 60,
    halvfjerds: 70, halvfjerdsindstyve: 70, firs: 80, firsindstyve: 80, halvfems: 90, halvfemsindstyve: 90,
  }));

  /** "femogtyve" → 25, "tyve" → 20, "syv" → 7, anything else → null. */
  function wordValue(w) {
    if (UNITS.has(w)) return UNITS.get(w);
    if (TENS.has(w)) return TENS.get(w);
    const og = w.indexOf('og');
    if (og > 0) {
      const a = UNITS.get(w.slice(0, og)), b = TENS.get(w.slice(og + 2));
      if (a > 0 && a < 10 && b) return a + b;
    }
    return null;
  }

  /** The whole numbers in dictated text, as digits or Danish words: "7, 14 og enogtyve" → [7, 14, 21]. */
  function numbersIn(text) {
    const tokens = String(text || '').toLowerCase().match(/\d+|[a-zæøåé]+/g) || [];
    const out = [];
    for (let i = 0; i < tokens.length;) {
      if (/^\d/.test(tokens[i])) { out.push(parseInt(tokens[i], 10)); i++; continue; }
      let value = 0, any = false, small = false, j = i;
      while (j < tokens.length) {
        const w = tokens[j];
        if (w === 'og' && any && j + 1 < tokens.length && wordValue(tokens[j + 1]) !== null) { j++; continue; }
        if (w === 'hundrede' || w === 'hundred') {
          // "et hundrede", "to hundrede" – but "halvfems hundrede" is 90 and then 100.
          if (any && !(value >= 1 && value <= 9)) break;
          value = (value || 1) * 100; any = true; small = false; j++; continue;
        }
        const v = wordValue(w);
        if (v === null) break;
        // "to tre" is two numbers, but "fem og tyve" is 25 and "hundrede og otte" is 108.
        const tensAfterOg = j > i && tokens[j - 1] === 'og' && TENS.has(w) && value % 100 < 10;
        if (small && !tensAfterOg) break;
        value += v; any = true; small = true; j++;
      }
      if (any) { out.push(value); i = j; } else i++;
    }
    return out;
  }

  // ---------------------------------------------------------------- practise one table
  function practice(root) {
    if (!root) return;
    const data = JSON.parse(document.querySelector('[data-tables-data]')?.textContent || '{}');
    const bonuses = data.bonuses || [];
    const pick = root.querySelector('#practice-pick');
    const wrap = root.querySelector('#practice');
    const rows = root.querySelector('#practice-rows');
    const score = root.querySelector('#practice-score');
    const runEl = root.querySelector('[data-run]');
    const result = root.querySelector('[data-practice-result]');
    const micBtn = root.querySelector('[data-mic]');
    const micStatus = root.querySelector('[data-mic-status]');
    const heardBox = root.querySelector('[data-heard-box]');
    const heard = root.querySelector('[data-heard]');

    let table = 0, startedAt = 0, sent = false;
    let inARow = data.inARow || 0, bonusesToday = data.bonusesToday || [], xpTablesToday = data.xpTablesToday || 0;

    // ---- tables in a row
    function drawRun() {
      const last = Math.max(...bonuses.map(b => b.inARow));
      let dots = '';
      for (let k = 1; k <= last; k++) {
        const b = bonuses.find(x => x.inARow === k);
        const label = b ? (bonusesToday.includes(k) ? '✓' : '🪙') : k;
        dots += `<span class="run-dot${k <= inARow ? ' on' : ''}${b ? ' bonus' : ''}" title="${b ? `${k} i træk: ${b.gold} guld i bonus` : `${k} i træk`}">${label}</span>`;
      }
      const next = bonuses.find(b => b.inARow > inARow && !bonusesToday.includes(b.inARow));
      let text;
      if (next) {
        const left = next.inARow - inARow;
        text = `Øv ${left} ${left === 1 ? 'tabel' : 'tabeller'} mere i træk, så får du <b>${next.gold} 🪙</b> i bonus.`;
      } else if (bonuses.every(b => bonusesToday.includes(b.inARow))) {
        text = 'Du har fået dagens bonusguld for tabeller i træk. Flot! 🦊';
      } else {
        text = 'Godt gået – bliv ved!';
      }
      const xpText = xpTablesToday < data.xpTablesPerDay
        ? `Hver tabel giver <b>+${data.xp} XP</b> (${data.xpTablesPerDay - xpTablesToday} tabeller mere i dag).`
        : `Du har fået XP for ${data.xpTablesPerDay} tabeller i dag – øv gerne videre for bonusguldets skyld.`;
      runEl.innerHTML = `<div class="run-head"><b>🔥 ${inARow} i træk</b><span class="run-dots">${dots}</span></div>
        <div class="small muted">${text} ${xpText} Holder du mere end ${data.breakMinutes} minutters pause, starter du forfra.</div>`;
    }

    // ---- the table
    const inputs = () => [...rows.querySelectorAll('input')];
    const isRight = i => i.value.trim() === i.dataset.ans;

    function render(n, shuffle, withMic) {
      stopListening();
      table = n; sent = false; startedAt = Date.now();
      pick.querySelectorAll('button').forEach(x => x.classList.toggle('on', +x.dataset.n === n));
      let order = Array.from({ length: 10 }, (_, i) => i + 1);
      if (shuffle) order = order.sort(() => Math.random() - .5);
      rows.innerHTML = order.map(i =>
        `<label class="row" style="gap:6px">${i} · ${n} = <input type="text" inputmode="numeric" autocomplete="off" data-i="${i}" data-ans="${i * n}" style="width:70px;padding:6px;text-align:center"></label>`).join('');
      result.innerHTML = '';
      wrap.classList.remove('hidden');
      update();
      if (withMic && micBtn && !micBtn.classList.contains('hidden')) startListening(true);
      else rows.querySelector('input')?.focus();
    }

    /** Green when right; red when wrong (while typing, only once it can't become right any more). */
    function mark(input, spoken) {
      const v = input.value.trim();
      input.style.background = !v ? '' : v === input.dataset.ans ? 'var(--green-soft)'
        : (!spoken && input.dataset.ans.startsWith(v) ? '' : 'var(--red-soft)');
    }

    function update() {
      const all = inputs();
      const ok = all.filter(isRight).length;
      score.textContent = ok === all.length ? `🎉 Alle ${ok} rigtige!` : `${ok} af ${all.length} rigtige`;
      if (all.length && ok === all.length) done(all);
    }

    async function done(all) {
      if (sent) return;
      sent = true;
      const spoken = all.some(i => i.dataset.spoken);
      stopListening();
      rr.confetti();
      const answers = all.map(i => [+i.dataset.i, +i.value.trim()]).sort((a, b) => a[0] - b[0]).map(a => a[1]);
      const before = inARow;
      const n = table;
      try {
        const r = await rr.post('/tabeller/oevet', { table: n, answers, seconds: (Date.now() - startedAt) / 1000, spoken });
        inARow = r.inARow; bonusesToday = r.bonusesToday; xpTablesToday = r.xpTablesToday;
        drawRun();
        const tableGold = r.goldAwarded - r.bonusGold;
        let html = `🎉 Flot! Du kan ${n}-tabellen${spoken ? ' – og du sagde den højt' : ''}. `;
        html += r.xp > 0
          ? `<span class="xp-pop">+${r.xp} XP</span>${tableGold > 0 ? ` <span class="xp-pop gold-pop">+${tableGold} 🪙</span>` : ''}`
          : `<span class="muted">(Ingen XP – du har fået XP for ${data.xpTablesPerDay} tabeller i dag.)</span>`;
        if (r.bonusGold > 0) html += `<br>🔥 ${r.inARow} tabeller i træk! Bonus: <span class="xp-pop gold-pop">+${r.bonusGold} 🪙</span>`;
        else if (before > 0 && r.inARow === 1) html += `<br><span class="muted">Pausen blev længere end ${data.breakMinutes} minutter, så du starter forfra på 1 i træk.</span>`;
        const nextUp = n < 12 ? n + 1 : 2;
        result.innerHTML = `<div class="feedback ok mt">${html}</div>
          <div class="row mt">
            <button type="button" class="btn" data-again="${nextUp}">➡️ Øv ${nextUp}-tabellen</button>
            <button type="button" class="btn secondary" data-again="${n}" data-shuffle>🔀 ${n}-tabellen igen, blandet</button>
          </div>`;
        result.querySelectorAll('[data-again]').forEach(b => b.addEventListener('click', () =>
          render(+b.dataset.again, b.hasAttribute('data-shuffle'), spoken)));
        rr.updateSidebar(r);
        if (r.levelUp) setTimeout(() => rr.levelUpDialog(r.levelUp), 600);
      } catch (err) {
        result.innerHTML = `<div class="feedback no mt">${rr.esc(err.message)}</div>`;
      }
    }

    rows.addEventListener('input', e => {
      const i = e.target;
      delete i.dataset.spoken;
      mark(i, false);
      update();
      if (isRight(i) && !listening) {
        const all = inputs();
        all.slice(all.indexOf(i) + 1).find(x => !isRight(x))?.focus();
      }
    });
    pick.addEventListener('click', e => {
      const b = e.target.closest('button[data-n]'); if (b) render(+b.dataset.n, false, listening);
    });
    root.querySelector('#practice-shuffle')?.addEventListener('click', () => table && render(table, true, listening));

    // ---- saying the answers (🎤)
    // In a browser: its own speech recognition (Chrome, Edge, Safari). In the Windows program: Windows' voice
    // typing (Win + H) types what is said into a text box, and the numbers are read from there.
    const host = window.chrome && window.chrome.webview;
    const SR = window.SpeechRecognition || window.webkitSpeechRecognition;
    let listening = false, rec = null, used = {}, quietStarts = 0;
    if (micBtn && (host || SR)) micBtn.classList.remove('hidden');

    const say = html => { micStatus.innerHTML = html; micStatus.classList.remove('hidden'); };

    /**
     * One number that was heard. The answer for the first field that isn't right → green. Numbers from the
     * question itself ("tre gange syv er enogtyve") are skipped. Anything else → shown in red. Until the
     * recognizer is sure of what it heard, only right answers are used.
     */
    function hear(num, sure) {
      const t = inputs().find(i => !isRight(i));
      if (!t) return 'done';
      if (num === +t.dataset.ans) { t.value = num; t.dataset.spoken = '1'; mark(t, true); update(); return 'ok'; }
      if (!sure) return 'wait';
      if (num === +t.dataset.i || num === table) return 'skip';
      t.value = num; delete t.dataset.spoken; mark(t, true); update(); return 'wrong';
    }

    /** Feeds the numbers of one piece of heard text that haven't been used yet. */
    function feed(key, text, sure) {
      const nums = numbersIn(text);
      if ((used[key] || 0) > nums.length) used[key] = nums.length;
      used[key] = used[key] || 0;
      while (used[key] < nums.length && !sent) {
        const r = hear(nums[used[key]], sure);
        if (r === 'wait' || r === 'done') break;
        used[key]++;
      }
    }

    function startBrowser() {
      used = {};
      rec = new SR();
      rec.lang = 'da-DK';
      rec.continuous = true;
      rec.interimResults = true;
      rec.onresult = e => {
        quietStarts = 0;
        let text = '';
        for (let k = 0; k < e.results.length; k++) {
          const r = e.results[k];
          text += r[0].transcript + ' ';
          if (k >= e.resultIndex) feed(k, r[0].transcript, r.isFinal);
        }
        if (listening) say(`🎤 Jeg lytter … <span class="muted">Jeg hørte: »${rr.esc(text.trim().slice(-80))}«</span>`);
      };
      rec.onerror = e => {
        if (e.error === 'not-allowed' || e.error === 'service-not-allowed') {
          stopListening();
          say('🎤 Mikrofonen er ikke tilladt. Tillad den i browseren (ikonet i adresselinjen), og prøv igen.');
        } else if (e.error === 'network' || e.error === 'audio-capture' || e.error === 'language-not-supported') {
          stopListening();
          say(e.error === 'audio-capture' ? '🎤 Jeg kan ikke finde en mikrofon.' : '🎤 Talegenkendelsen virker ikke lige nu. Skriv svarene i stedet.');
        }
      };
      // The browser stops listening after a pause – start again until the table is done or Stop is pressed.
      rec.onend = () => {
        rec = null;
        if (!listening || sent) return;
        if (++quietStarts > 4) { stopListening(); say('🎤 Jeg kunne ikke høre noget. Tryk på 🎤 for at prøve igen.'); return; }
        try { startBrowser(); } catch { stopListening(); }
      };
      rec.start();
    }

    /** again = the next table right after one that was said; Windows' voice typing is probably still on then. */
    function startListening(again) {
      if (listening || !table || sent) return;
      listening = true;
      quietStarts = 0;
      micBtn.classList.add('listening');
      micBtn.textContent = '⏹ Stop';
      if (host) {
        used = {};
        heard.value = '';
        heardBox.classList.remove('hidden');
        heard.focus();
        // Win + H switches voice typing on – or off, if it is on. So only press it when starting fresh.
        if (!again) host.postMessage({ type: 'dictate' });
        say("🎤 Sig svarene nu, fx »syv, fjorten, enogtyve«. Windows' stemmeskrivning skriver dem i feltet herunder. " +
            (again ? 'Er mikrofonen i Windows-bjælken slukket, så tryk <b>Win + H</b>.' : 'Tryk på mikrofonen i Windows-bjælken (eller <b>Win + H</b>) for at stoppe.') +
            '<br><span class="muted">Virker det ikke? Tjek at stemmeskrivning er sat til <b>dansk</b> i Windows.</span>');
        return;
      }
      say('🎤 Jeg lytter … Sig svarene i rækkefølge, fx »syv, fjorten, enogtyve« – eller hele stykket: »en gange syv er syv«.');
      try { startBrowser(); } catch { stopListening(); say('🎤 Talegenkendelsen virker ikke lige nu. Skriv svarene i stedet.'); }
    }

    function stopListening() {
      if (!listening) return;
      listening = false;
      micBtn.classList.remove('listening');
      micBtn.textContent = '🎤 Sig svarene';
      if (rec) { const r = rec; rec = null; try { r.stop(); } catch { /* already stopped */ } }
      micStatus.classList.add('hidden');
      heardBox.classList.add('hidden'); // also moves focus away, so Windows' voice typing stops writing here
    }

    micBtn?.addEventListener('click', () => listening ? stopListening() : startListening(false));
    // Windows' voice typing writes into the text box; while it is still guessing (composition), only right answers count.
    heard?.addEventListener('input', e => { if (listening) feed('host', heard.value, !e.isComposing); });
    heard?.addEventListener('compositionend', () => { if (listening) feed('host', heard.value, true); });

    drawRun();
  }

  window.rrTables = { practice, numbersIn };
})();
