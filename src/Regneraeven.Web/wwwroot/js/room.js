// Regneræven – "Mit værelse": themes, the box and the shop around the room engine (js/room/engine.js).
// The engine draws the room and lets the child move, flip, turn and box things; this file buys things and saves the room.
(function () {
  'use strict';

  const esc = s => String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

  function init(root) {
    const V = window.Vaerelse;
    if (!root || !V) return;
    const data = JSON.parse(root.querySelector('[data-room-data]').textContent);
    const token = document.querySelector('meta[name="rr-token"]')?.content || '';
    const $ = s => root.querySelector(s);
    const stage = $('[data-stage]'), themesEl = $('[data-themes]'), tabsEl = $('[data-tabs]'), gridEl = $('[data-grid]');
    const toastEl = $('[data-toast]'), savedEl = $('[data-saved]'), nightBtn = $('[data-night]'), soundBtn = $('[data-sound]');
    const owned = new Set(data.owned);
    const price = id => data.prices[id] ?? 0;
    const thumbs = {}, thumb = id => thumbs[id] || (thumbs[id] = V.thumb(id));
    let gold = data.gold, muted = !!data.state.muted, busy = false, room = null;

    let toastTimer = 0;
    function toast(msg, bad) {
      toastEl.textContent = msg;
      toastEl.classList.toggle('bad', !!bad);
      clearTimeout(toastTimer);
      toastTimer = setTimeout(() => { toastEl.textContent = ''; }, 4500);
    }

    // ---------- saving: a moment after the last change ----------
    let saveTimer = 0;
    function save() {
      clearTimeout(saveTimer);
      savedEl.textContent = 'Gemmer …';
      saveTimer = setTimeout(async () => {
        try {
          const res = await fetch('/vaerelse/indret', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify({ v: 3, ...room.getState(), muted }),
          });
          savedEl.textContent = res.ok ? 'Gemt ✓' : 'Kunne ikke gemme';
        } catch (e) {
          savedEl.textContent = 'Kunne ikke gemme';
        }
      }, 700);
    }

    room = V.create(stage, {
      state: data.state,
      muted,
      onChange() { save(); render(); },
      onBox() { render(); },
      onNight(n) { nightBtn.textContent = n ? '☀️ Dag' : '🌙 Nat'; },
      onMessage(m) { toast(m, true); },
    });

    // ---------- buying ----------
    function showGold() {
      root.querySelectorAll('[data-room-gold]').forEach(e => { e.textContent = `🪙 ${gold} guld`; });
      document.querySelectorAll('.side-profile [data-gold]').forEach(e => { e.textContent = `🪙 ${gold}`; });
    }

    async function buy(id) {
      if (busy) return false;
      busy = true;
      try {
        const res = await fetch('/vaerelse/koeb', {
          method: 'POST',
          headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'Accept': 'application/json', 'RequestVerificationToken': token },
          body: new URLSearchParams({ id }),
        });
        const r = await res.json().catch(() => ({}));
        if (!res.ok) { toast(r.error || 'Det gik ikke. Prøv igen.', true); return false; }
        gold = r.gold;
        r.owned.forEach(x => owned.add(x));
        showGold();
        toast(r.message);
        return true;
      } catch (e) {
        toast('Det gik ikke. Prøv igen.', true);
        return false;
      } finally {
        busy = false;
      }
    }

    // ---------- putting things in the room ----------
    function put(id) {
      if (!room.place(id)) { toast('Der er ikke plads på væggen. Flyt noget, eller læg det i kassen først.', true); return; }
      stage.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }

    /** The theme with the child's own things from it at their usual places. Animals and their things stay. */
    function furnish(id) {
      const st = room.getState(), t = V.themes[id];
      const keep = st.items.filter(i => { const d = V.items[i.id]; return d && (d.pet || d.forPet); });
      const things = t.items.filter(d => owned.has(d.id) && d.start && !d.fox).map(d => ({ id: d.id }));
      const fox = t.items.find(d => d.fox && owned.has(d.id));
      room.setState({ ...st, theme: id, items: [...keep, ...things, ...(fox ? [{ id: fox.id }] : [])] });
      save();
      render();
      stage.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }

    // ---------- themes ----------
    const dots = colors => `<span class="dots">${colors.map(c => `<i style="background:${esc(c)}"></i>`).join('')}</span>`;
    const priceTag = p => `<span class="price">🪙 ${p}</span><span class="small muted">Mangler ${p - gold} guld</span>`;

    function renderThemes() {
      const cur = room.theme;
      themesEl.innerHTML = V.order.map(id => {
        const t = V.themes[id], own = owned.has(id), p = price(id);
        const main = id === cur ? '<span class="badge green">✓ I brug</span>'
          : own ? `<button type="button" class="btn secondary small" data-use="${id}">Brug temaet</button>`
          : gold >= p ? `<button type="button" class="btn small" data-buy="${id}">Køb for 🪙 ${p}</button>`
          : priceTag(p);
        const more = own ? `<button type="button" class="link-btn" data-furnish="${id}">Stil temaets ting frem</button>` : '';
        return `<div class="room-theme${id === cur ? ' on' : ''}">${dots(t.colors)}<b>${esc(t.name)}</b><small>${esc(t.desc)}</small><div class="foot">${main}${more}</div></div>`;
      }).join('');
    }

    // ---------- the box and the shop ----------
    const groups = () => [
      { id: 'box', name: '📦 Kassen' },
      ...V.order.map(id => ({ id, name: V.themes[id].name })),
      ...V.packOrder.map(id => ({ id, name: '🐾 ' + V.packs[id].name })),
    ];
    const inBox = () => { const placed = new Set(room.placedIds()); return Object.values(V.items).filter(d => owned.has(d.id) && !placed.has(d.id)); };
    let tab = inBox().length ? 'box' : room.theme;

    function renderTabs() {
      tabsEl.innerHTML = groups().map(g => `<button type="button" data-tab="${g.id}" class="${g.id === tab ? 'on' : ''}">${esc(g.name)}</button>`).join('');
    }

    function card(d, placed) {
      const own = owned.has(d.id), p = price(d.id), here = placed.has(d.id);
      const action = here ? '<span class="badge green">✓ I værelset</span>'
        : own ? `<button type="button" class="btn secondary small" data-put="${d.id}">Sæt ind</button>`
        : d.fox ? '<span class="small muted">Følger med temaet</span>'
        : gold >= p ? `<button type="button" class="btn small" data-buy="${d.id}">Køb for 🪙 ${p}</button>`
        : priceTag(p);
      const cls = here ? ' in-use' : !own && !d.fox && gold < p ? ' locked-s' : '';
      return `<div class="shop-item${cls}"><div class="thumb">${thumb(d.id)}</div><b>${esc(d.name)}</b>${action}</div>`;
    }

    function renderGrid() {
      const placed = new Set(room.placedIds());
      const list = tab === 'box' ? inBox() : (V.themes[tab] || V.packs[tab] || { items: [] }).items;
      gridEl.innerHTML = list.length ? list.map(d => card(d, placed)).join('')
        : '<p class="muted">Kassen er tom. Køb ting under temaerne, eller læg noget fra værelset i kassen.</p>';
    }

    function render() { renderThemes(); renderTabs(); renderGrid(); }

    root.addEventListener('click', async e => {
      const b = e.target.closest('[data-tab],[data-use],[data-furnish],[data-put],[data-buy]');
      if (!b || b.disabled) return;
      const d = b.dataset;
      if (d.tab) { tab = d.tab; renderTabs(); renderGrid(); }
      else if (d.use) { if (d.use !== room.theme) room.setTheme(d.use); }
      else if (d.furnish) furnish(d.furnish);
      else if (d.put) put(d.put);
      else if (d.buy) {
        b.disabled = true;
        if (await buy(d.buy)) { if (V.themes[d.buy]) room.setTheme(d.buy); else put(d.buy); }
        render();
      }
    });

    // ---------- night and sound ----------
    function showSound() {
      soundBtn.textContent = muted ? '🔇 Lyd fra' : '🔊 Lyd til';
      soundBtn.setAttribute('aria-pressed', String(!muted));
    }
    nightBtn.addEventListener('click', () => room.setNight(!room.night));
    soundBtn.addEventListener('click', () => { muted = !muted; room.setMuted(muted); showSound(); save(); });

    showSound();
    render();
  }

  window.rrRoom = { init };
})();
