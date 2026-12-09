/* Regneræven – Mit værelse: fælles værelsesmotor (v2).
   Ingen afhængigheder. Temaer registreres med Vaerelse.registerTheme(...), andre pakker (fx kæledyr) med registerPack(...).
   Brug: const room = Vaerelse.create(element, { state, onChange(state){...} }); */
(function () {
  'use strict';
  const NS = 'http://www.w3.org/2000/svg';
  const V = window.Vaerelse = { themes: {}, packs: {}, items: {}, order: [], packOrder: [] };

  V.registerTheme = function (t) { V.themes[t.id] = t; V.order.push(t.id); for (const it of t.items) { it.theme = t.id; V.items[it.id] = it; } };
  V.registerPack = function (p) { V.packs[p.id] = p; V.packOrder.push(p.id); for (const it of p.items) { it.pack = p.id; V.items[it.id] = it; } };
  const allSources = () => [...V.order.map(id => V.themes[id]), ...V.packOrder.map(id => V.packs[id])];

  /* ---------- hjælpere til temaerne ---------- */
  V.util = {
    rnd(seed) { let s = seed; return () => (s = (s * 9301 + 49297) % 233280) / 233280; },
    floor({ bands, colors, seam, seamW = 2.5, gap = [170, 260], grain, rivets, seed = 7 }) {
      const r = V.util.rnd(seed); let h = '';
      for (let i = 0; i < bands.length - 1; i++) {
        const y = bands[i], hh = bands[i + 1] - y;
        h += `<rect x="0" y="${y}" width="1200" height="${hh}" fill="${colors[i % 2]}"/><rect x="0" y="${y}" width="1200" height="${seamW}" fill="${seam}"/>`;
        let x = -r() * gap[1];
        while (x < 1200) {
          x += gap[0] + r() * gap[1];
          h += `<rect x="${x.toFixed(0)}" y="${y}" width="${seamW}" height="${hh}" fill="${seam}"/>`;
          if (grain && r() < .6) { const gx = x + 30 + r() * 90; h += `<path d="M${gx.toFixed(0)} ${(y + hh * .5).toFixed(1)} q40 -3 80 0 t60 0" stroke="${grain}" stroke-width="2" fill="none"/>`; }
          if (rivets) { const d = Math.max(4, hh * .18); h += `<circle cx="${(x + 10).toFixed(0)}" cy="${(y + d).toFixed(1)}" r="${(1.5 + hh / 40).toFixed(1)}" fill="${rivets}"/><circle cx="${(x + 10).toFixed(0)}" cy="${(y + hh - d).toFixed(1)}" r="${(1.5 + hh / 40).toFixed(1)}" fill="${rivets}"/>`; }
        }
      }
      return h;
    },
    quad(p0, c, p1, t) { const a = (1 - t) * (1 - t), b = 2 * t * (1 - t), d = t * t; return [a * p0[0] + b * c[0] + d * p1[0], a * p0[1] + b * c[1] + d * p1[1]]; },
    /* flyt en tegning, så (cx,cy) bliver origo – bruges til vægting skåret ud af et rum */
    center(markup, cx, cy) { return `<g transform="translate(${-cx} ${-cy})">${markup}</g>`; }
  };

  const COMMON_DEFS = `
    <radialGradient id="vr-warm"><stop offset="0" stop-color="#FFE7A6" stop-opacity=".95"/><stop offset=".35" stop-color="#FFC86A" stop-opacity=".42"/><stop offset="1" stop-color="#FFB347" stop-opacity="0"/></radialGradient>
    <radialGradient id="vr-cool"><stop offset="0" stop-color="#CFF2E0" stop-opacity=".85"/><stop offset="1" stop-color="#9DE0D0" stop-opacity="0"/></radialGradient>
    <radialGradient id="vr-teal"><stop offset="0" stop-color="#9FF6FF" stop-opacity=".9"/><stop offset=".4" stop-color="#3FC1C9" stop-opacity=".4"/><stop offset="1" stop-color="#3FC1C9" stop-opacity="0"/></radialGradient>
    <radialGradient id="vr-purple"><stop offset="0" stop-color="#E7C8FF" stop-opacity=".9"/><stop offset=".4" stop-color="#A274F0" stop-opacity=".45"/><stop offset="1" stop-color="#8A6BE0" stop-opacity="0"/></radialGradient>
    <radialGradient id="vr-pink"><stop offset="0" stop-color="#FFD0E6" stop-opacity=".95"/><stop offset=".4" stop-color="#FF5FA2" stop-opacity=".45"/><stop offset="1" stop-color="#FF5FA2" stop-opacity="0"/></radialGradient>
    <radialGradient id="vr-white"><stop offset="0" stop-color="#FFFFFF" stop-opacity=".9"/><stop offset=".4" stop-color="#F2F6FF" stop-opacity=".35"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></radialGradient>
    <filter id="vr-blur6" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="6"/></filter>
    <filter id="vr-grain"><feTurbulence type="fractalNoise" baseFrequency=".9" numOctaves="2" stitchTiles="stitch"/><feColorMatrix values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  1.6 0 0 0 -.72"/></filter>
    <clipPath id="vr-floor"><polygon points="0,640 200,480 1200,480 1200,800 0,800"/></clipPath>
    <linearGradient id="vr-floorAO" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3A2614" stop-opacity=".28"/><stop offset="1" stop-color="#3A2614" stop-opacity="0"/></linearGradient>
    <linearGradient id="vr-corner" x1="0" x2="1"><stop offset="0" stop-color="#1E1A2E" stop-opacity=".18"/><stop offset="1" stop-color="#1E1A2E" stop-opacity="0"/></linearGradient>`;

  const CSS = `
  .vr{display:block;width:100%;height:auto;user-select:none;-webkit-user-select:none}
  .vr .item{cursor:grab;touch-action:none}.vr .lifted{cursor:grabbing}
  .vr .lift{transition:transform .22s cubic-bezier(.3,1.5,.5,1)}.vr .lifted .lift{transform:translateY(-18px)}
  .vr .wallitem .lift{transform-box:fill-box;transform-origin:center}.vr .wallitem.lifted .lift{transform:scale(1.06)}
  .vr .wallitem .body{filter:drop-shadow(3px 5px 0 rgba(30,20,40,.13));transform-origin:50% 50%}
  .vr .wallitem.lifted .body{filter:drop-shadow(8px 12px 2px rgba(30,20,40,.18))}
  .vr .wallitem.blocked .body{filter:drop-shadow(0 0 6px rgba(226,72,61,.9));opacity:.75}
  .vr .shadow{transform-box:fill-box;transform-origin:center;transition:transform .22s,opacity .22s}.vr .lifted .shadow{transform:scale(.72);opacity:.08}
  .vr .body{transform-box:fill-box;transform-origin:50% 100%}
  .vr .item[data-view=front] .v-side{display:none}.vr .item:not([data-view=front]) .v-front{display:none}
  .vr .flipped .noflip{transform:scaleX(-1);transform-box:fill-box;transform-origin:center}
  .vr .win,.vr .bgtap{cursor:pointer;outline:none}
  .vr .vr-room{transition:opacity .25s}.vr.swap .vr-room{opacity:0}
  .vr-night{opacity:0;transition:opacity .9s;mix-blend-mode:multiply}.vr.night .vr-night{opacity:var(--vr-night-op,.66)}
  .vr .dayOnly{transition:opacity .9s}.vr.night .dayOnly{opacity:0}
  .vr .nightOnly{opacity:0;transition:opacity .9s}.vr.night .nightOnly{opacity:1}
  .vr .vr-glows{mix-blend-mode:screen}.vr .ig{transition:opacity .3s}
  .vr .nightGlow{opacity:0;transition:opacity .9s}.vr.night .nightGlow{opacity:.9}
  .vr .breathe{transform-box:fill-box;transform-origin:50% 100%;animation:vr-breathe 3.4s ease-in-out infinite}
  @keyframes vr-breathe{50%{transform:scale(1.022,1.032)}}
  .vr .tail{transform-origin:22px -18px;animation:vr-wag 2.8s ease-in-out infinite}
  @keyframes vr-wag{0%,100%{transform:rotate(-4deg)}50%{transform:rotate(8deg)}}
  .vr .eye{transform-box:fill-box;transform-origin:center;transition:transform .07s}.vr .blinking .eye,.vr .sleeping .eye{transform:scaleY(.12)}
  .vr .eyes{transition:transform .25s}.vr .head{transform-origin:0px -96px}
  .vr .vr-ui .tool{cursor:pointer}.vr .vr-ui .tool:hover .face{fill:#fff}
  .vr .vr-ui text{font:600 14px Outfit,Nunito,"Segoe UI",sans-serif;fill:#2B2A33;stroke:#FBF9F5;stroke-width:4px;paint-order:stroke}
  @media (prefers-reduced-motion:reduce){.vr *{animation:none!important;transition:none!important}}`;

  const ICON = {
    flip: '<path d="M-1 -12 V12" stroke="#2B2A33" stroke-width="2.5" stroke-dasharray="3 3"/><path d="M-6 0 L-15 -8 V8Z M5 0 L14 -8 V8Z" fill="#2B2A33"/>',
    turn: '<path d="M9 -5 A11 11 0 1 0 10 5" stroke="#2B2A33" stroke-width="3" fill="none" stroke-linecap="round"/><path d="M4 -12 L13 -9 L9 0Z" fill="#2B2A33"/>',
    box: '<path d="M-12 -4 H12 V11 Q12 13 10 13 H-10 Q-12 13 -12 11Z" fill="#C29B6C"/><path d="M-14 -10 H14 V-3 H-14Z" fill="#A9845A"/><rect x="-4" y="1" width="8" height="3" rx="1.5" fill="#7A5A3C"/>'
  };
  const LABEL = { flip: 'Vend', turn: 'Drej', box: 'Kassen' };

  let cssDone = false;
  function injectCss() {
    if (cssDone) return; cssDone = true;
    const st = document.createElement('style');
    st.textContent = CSS + allSources().map(s => s.css || '').join('\n');
    document.head.appendChild(st);
  }

  /* vægge: bagvæg x 200–1200, sidevæg x 0–200 (skrå, hældning -0,5 pr. enhed) */
  const SIDE = { a: .62, b: -.5 };
  const BACK_BOTTOM = 452, sideBottom = x => 470 + (200 - x) * .8 - 18;

  V.create = function (host, opts = {}) {
    injectCss();
    const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;
    const defs = COMMON_DEFS + allSources().map(s => s.defs || '').join('');
    host.innerHTML = `<svg class="vr" viewBox="0 0 1200 800" role="img" aria-label="Mit værelse"><defs>${defs}</defs>
      <g class="vr-room"></g><g class="vr-wall"></g><g class="vr-items"></g>
      <rect class="vr-night" width="1200" height="800" pointer-events="none"/>
      <g class="vr-glows" pointer-events="none"><g class="vr-bgglows"></g><g class="vr-itemglows"></g></g>
      <rect class="vr-grain" width="1200" height="800" filter="url(#vr-grain)" opacity=".2" pointer-events="none" style="mix-blend-mode:multiply"/>
      <g class="vr-fx" pointer-events="none"></g><g class="vr-ui"></g></svg>`;
    const svg = host.querySelector('svg'), $ = s => svg.querySelector(s);
    const roomG = $('.vr-room'), wallG = $('.vr-wall'), itemsG = $('.vr-items'), fx = $('.vr-fx'), ui = $('.vr-ui'), bgGlows = $('.vr-bgglows'), itemGlows = $('.vr-itemglows'), nightR = $('.vr-night');

    let theme = null, night = false, muted = !!opts.muted, sel = null, drag = null;
    const placed = {};
    const scaleAt = y => .8 + .2 * (y - 480) / 320;
    const hw = it => (it.view === 'front' && it.def.wFront) || it.def.w;
    const list = () => Object.values(placed);

    /* ---------- lyd ---------- */
    let actx = null;
    function tone(f, d = .1, kind = 'pop', gain = .14) {
      if (muted) return;
      try {
        actx = actx || new (window.AudioContext || window.webkitAudioContext)();
        const o = actx.createOscillator(), g = actx.createGain(), t = actx.currentTime;
        o.type = kind === 'click' ? 'triangle' : kind === 'bark' ? 'sawtooth' : 'sine';
        o.frequency.setValueAtTime(f, t);
        const end = kind === 'up' ? f * 1.7 : kind === 'meow' ? f * 1.35 : kind === 'bark' ? f * .7 : f * .5;
        if (kind === 'meow') { o.frequency.linearRampToValueAtTime(end, t + d * .5); o.frequency.linearRampToValueAtTime(f * .9, t + d); }
        else o.frequency.exponentialRampToValueAtTime(end, t + d);
        g.gain.setValueAtTime(kind === 'bark' ? .07 : gain, t); g.gain.exponentialRampToValueAtTime(.001, t + d + .06);
        o.connect(g).connect(actx.destination); o.start(t); o.stop(t + d + .08);
      } catch (e) { }
    }
    const sound = tone;
    const tune = notes => notes.forEach((f, i) => setTimeout(() => tone(f, .12, 'click'), i * 110));
    const VOICE = {
      meow: () => tone(620, .45, 'meow', .1),
      bark: () => { tone(260, .09, 'bark'); setTimeout(() => tone(240, .1, 'bark'), 160); },
      squeak: () => { tone(1400, .06, 'up', .06); setTimeout(() => tone(1600, .05, 'up', .05), 90); },
      blub: () => { tone(500, .08, 'up', .08); setTimeout(() => tone(650, .07, 'up', .07), 110); }
    };

    /* ---------- animation ---------- */
    function anim(el, frames, o) { if (reduce || !el || !el.animate) return null; el.getAnimations().forEach(a => a.cancel()); return el.animate(frames, o); }
    const sq = (x, y) => ({ transform: `scale(${x},${y})` });
    function boing(it, k = 1, dur = 480) { anim(it.body, [sq(1, 1), sq(1 + .14 * k, 1 - .16 * k), sq(1 - .06 * k, 1 + .07 * k), sq(1 + .02 * k, 1 - .02 * k), sq(1, 1)], { duration: dur, easing: 'ease-out' }); }
    function spawn(tag, attrs) { const e = document.createElementNS(NS, tag); for (const a in attrs) e.setAttribute(a, attrs[a]); fx.appendChild(e); return e; }
    function fly(e, frames, dur) { if (reduce || !e.animate) { e.remove(); return; } e.animate(frames, { duration: dur, easing: 'cubic-bezier(.2,.7,.3,1)', fill: 'forwards' }).onfinish = () => e.remove(); }
    function puff(it, color = '#FBF9F5') {
      if (it.def.wall) return;
      const s = scaleAt(it.y), w = hw(it) * s;
      for (let i = 0; i < 8; i++) {
        const side = i % 2 ? 1 : -1, x = it.x + side * (w * .55 + Math.random() * w * .35), r = 5 + Math.random() * 7;
        const c = spawn('circle', { cx: x, cy: it.y - 4, r, fill: color, opacity: .85 });
        fly(c, [{ transform: 'translate(0,0) scale(1)', opacity: .85 }, { transform: `translate(${side * (18 + Math.random() * 26)}px,${-10 - Math.random() * 16}px) scale(.3)`, opacity: 0 }], 520 + Math.random() * 200);
      }
    }
    function floatUp(it, chars, h, color) {
      const s = it.def.wall ? 1 : scaleAt(it.y), top = it.def.wall ? it.y - it.def.h - 10 : it.y - h * s - (it.elev || 0);
      chars.forEach((ch, i) => {
        const e = spawn('text', { x: it.x - 40 * s + i * 26, y: top, 'font-family': 'Outfit, Fredoka, sans-serif', 'font-weight': 600, 'font-size': 26 + i * 4, fill: '#FBF9F5', stroke: color, 'stroke-width': 5, 'paint-order': 'stroke' });
        e.textContent = ch;
        setTimeout(() => fly(e, [{ transform: 'translate(0,0)', opacity: 0 }, { transform: 'translate(4px,-14px)', opacity: 1, offset: .2 }, { transform: `translate(${i % 2 ? 10 : -10}px,-70px)`, opacity: 0 }], 1200), i * 170);
      });
    }
    const api = { svg, sound, tune, voice: VOICE, anim, boing, puff, floatUp, spawn, fly, scaleAt, get night() { return night; }, items: () => list() };

    /* ---------- tryk-reaktioner ---------- */
    const TAP = {
      boing(it, a) { boing(it, a.k ?? .5); sound(a.f ?? 330, .1); },
      squish(it, a) { boing(it, a.k ?? 1.5, 700); puff(it); sound(140, .25); },
      wiggle(it, a) {
        const d = a.deg ?? 7;
        it.el.querySelectorAll(a.sel).forEach(el => anim(el, [{ transform: 'rotate(0)' }, { transform: `rotate(${-d}deg)` }, { transform: `rotate(${d * .7}deg)` }, { transform: `rotate(${-d * .4}deg)` }, { transform: `rotate(${d * .15}deg)` }, { transform: 'rotate(0)' }], { duration: a.dur ?? 900, easing: 'ease-out' }));
        sound(a.f ?? 620, .12);
      },
      spin(it) { anim(it.body, [{ transform: 'scaleX(1)' }, { transform: 'scaleX(-1)', offset: .5 }, { transform: 'scaleX(1)' }], { duration: 700, easing: 'ease-in-out' }); sound(380, .3, 'up'); },
      toggle(it, a) { it.on = !it.on; it.el.classList.toggle('on', it.on); updateGlows(it); sound(it.on ? (a.f ?? 900) : 500, .05, 'click'); boing(it, it.def.wall ? .1 : .25); save(); },
      float(it, a) { floatUp(it, a.chars, a.h ?? 160, a.color ?? '#7F98AE'); sound(a.f ?? 220, .25); },
      jump(it, a) {
        const hgt = a.hgt ?? 72;
        anim(it.lift, [{ transform: 'translateY(0)' }, { transform: 'translateY(0)', offset: .14 }, { transform: `translateY(${-hgt}px)`, offset: .45, easing: 'ease-in' }, { transform: 'translateY(0)', offset: .76 }, { transform: 'translateY(0)' }], { duration: 760, easing: 'ease-out' });
        anim(it.body, [sq(1, 1), sq(1.13, .86), sq(.9, 1.12), sq(.96, 1.04), sq(1.16, .84), sq(.96, 1.05), sq(1, 1)], { duration: 760, easing: 'ease-out' });
        if (it.shadow) anim(it.shadow, [{ transform: 'scale(1)', opacity: .22 }, { transform: 'scale(.55)', opacity: .08, offset: .45 }, { transform: 'scale(1)', opacity: .22, offset: .76 }, { transform: 'scale(1)', opacity: .22 }], { duration: 760 });
        const head = it.el.querySelector('.head');
        if (head && it.def.fox) anim(head, [{ transform: 'rotate(0)' }, { transform: 'rotate(-7deg)', offset: .3 }, { transform: 'rotate(6deg)', offset: .6 }, { transform: 'rotate(-3deg)', offset: .85 }, { transform: 'rotate(0)' }], { duration: 1100 });
        if (a.voice) VOICE[a.voice](); else if (a.tune) tune(a.tune); else sound(330, .3, 'up');
        if (a.chars) setTimeout(() => floatUp(it, a.chars, a.h ?? 220, a.color ?? '#FF6F61'), 280);
      },
      say(it, a) { if (a.voice) VOICE[a.voice](); floatUp(it, a.chars, a.h ?? 120, a.color ?? '#FF6F61'); boing(it, a.k ?? .4); },
      feed(it) { feed(it); },
      roll(it) { roll(it); },
      custom(it, a) { a.fn(it, api); }
    };

    /* ---------- ting ---------- */
    function make(def) {
      const el = document.createElementNS(NS, 'g');
      el.setAttribute('class', `item it-${def.id}${def.fox ? ' fox' : ''}${def.pet ? ' pet pet-' + def.pet : ''}${def.wall ? ' wallitem' : ''}`); el.dataset.id = def.id;
      el.innerHTML = (def.flat || def.wall ? '' : `<ellipse class="shadow" cx="${def.shadowX || 0}" cy="-2" rx="${def.shadow[0]}" ry="${def.shadow[1]}" fill="#3A2614" opacity=".2"/>`) +
        `<g class="lift"><g class="body">${def.wall ? `<rect x="${-def.w}" y="${-def.h}" width="${def.w * 2}" height="${def.h * 2}" fill="transparent"/>` : ''}<g class="v-side">${def.side}</g>${def.front ? `<g class="v-front">${def.front}</g>` : ''}</g></g>`;
      const it = { def, id: def.id, el, x: 600, y: 650, flip: false, view: 'side', on: false, elev: 0, body: el.querySelector('.body'), lift: el.querySelector('.lift'), shadow: el.querySelector('.shadow'), glows: [] };
      for (const g of def.glows || []) {
        const ge = document.createElementNS(NS, 'g'); ge.setAttribute('class', 'ig');
        ge.innerHTML = `<circle r="${g.r}" fill="url(#vr-${g.grad || 'warm'})"/>`; itemGlows.appendChild(ge); it.glows.push([ge, g]);
      }
      return it;
    }
    function updateGlows(it) {
      for (const [ge, g] of it.glows) {
        const when = g.when || 'on'; let o = 0;
        if (when === 'on') o = it.on ? (night ? 1 : (g.day ?? .35)) : 0;
        else if (when === 'night') o = night ? 1 : 0;
        else o = night ? 1 : (g.day ?? .25);
        ge.style.opacity = o;
      }
    }

    /* gulvting */
    function clampFloor(it) {
      const fr = it.view === 'front', f = it.def.flat;
      it.y = Math.max(f ? (fr ? 575 : 535) : 505, Math.min(f ? (fr ? 715 : 745) : 782, it.y));
      const s = scaleAt(it.y), w = hw(it) * s, wall = it.y < 640 ? (640 - it.y) * 1.25 : 0;
      it.x = Math.max(wall + w * .7, Math.min(1200 - w * .8, it.x));
    }

    /* vægting */
    const onSide = it => it.x < 200;
    function wallBox(it, x = it.x, y = it.y) {
      const w = it.def.w, h = it.def.h;
      if (x < 200) { const dx = w * SIDE.a, dy = h + Math.abs(SIDE.b) * w; return [x - dx, y - dy, x + dx, y + dy]; }
      return [x - w, y - h, x + w, y + h];
    }
    function clampWall(it) {
      const w = it.def.w, h = it.def.h;
      const sideMax = 200 - w * SIDE.a - 2, backMin = 200 + w + 2;
      if (it.x < 200 && it.x > sideMax) it.x = (it.x - sideMax) < (backMin - it.x) ? sideMax : backMin;
      else if (it.x >= 200 && it.x < backMin) it.x = (it.x - sideMax) < (backMin - it.x) ? sideMax : backMin;
      if (sideMax < w * SIDE.a + 4 && it.x < 200) it.x = backMin; /* for bred til sidevæggen */
      if (it.x < 200) {
        it.x = Math.max(w * SIDE.a + 4, it.x);
        const ext = h + Math.abs(SIDE.b) * w;
        it.y = Math.max(ext + 6, Math.min(sideBottom(it.x) - ext, it.y));
      } else {
        it.x = Math.min(1200 - w - 4, it.x);
        it.y = Math.max(h + 6, Math.min(BACK_BOTTOM - h, it.y));
      }
    }
    const hit = (a, b, m = 3) => a[0] < b[2] - m && a[2] > b[0] + m && a[1] < b[3] - m && a[3] > b[1] + m;
    function wallBlocked(it, x = it.x, y = it.y) {
      const box = wallBox(it, x, y);
      for (const b of (theme && theme.wallBlock) || []) if (hit(box, b)) return true;
      for (const o of list()) if (o !== it && o.def.wall && hit(box, wallBox(o))) return true;
      return false;
    }
    function findFreeWall(it) {
      const tries = [];
      if (it.def.start) tries.push(it.def.start);
      for (const y of [150, 230, 90, 300, 370]) for (let x = 260; x <= 1150; x += 30) tries.push([x, y]);
      for (const y of [200, 280, 140, 340]) for (const x of [70, 100, 130, 160]) tries.push([x, y]);
      for (const [x, y] of tries) { it.x = x; it.y = y; clampWall(it); if (!wallBlocked(it)) return true; }
      return false;
    }

    function place(it) {
      const f = it.flip ? -1 : 1;
      if (it.def.wall) {
        const tr = onSide(it) ? `translate(${it.x.toFixed(1)} ${it.y.toFixed(1)}) matrix(${(SIDE.a * f).toFixed(3)} ${(SIDE.b * f).toFixed(3)} 0 1 0 0)` : `translate(${it.x.toFixed(1)} ${it.y.toFixed(1)}) scale(${f} 1)`;
        it.el.setAttribute('transform', tr); it.el.classList.toggle('flipped', it.flip); it.el.classList.toggle('on', it.on);
        for (const [ge, g] of it.glows) ge.setAttribute('transform', `translate(${(it.x + (g.ox || 0) * f).toFixed(1)} ${(it.y + (g.oy || 0)).toFixed(1)})`);
        return;
      }
      const s = scaleAt(it.y), ey = it.y - (it.elev || 0);
      it.el.setAttribute('transform', `translate(${it.x.toFixed(1)} ${ey.toFixed(1)}) scale(${(s * f).toFixed(3)} ${s.toFixed(3)})`);
      it.el.dataset.view = it.view; it.el.classList.toggle('flipped', it.flip); it.el.classList.toggle('on', it.on);
      if (it.shadow) { it.shadow.setAttribute('rx', it.view === 'front' && it.def.shadowFront ? it.def.shadowFront : it.def.shadow[0]); it.shadow.style.display = it.elev > 2 ? 'none' : ''; }
      for (const [ge, g] of it.glows) {
        const oy = it.view === 'front' && g.oyFront != null ? g.oyFront : g.oy, ox = it.view === 'front' && g.oxFront != null ? g.oxFront : g.ox;
        ge.setAttribute('transform', `translate(${(it.x + ox * s * f).toFixed(1)} ${(ey + oy * s).toFixed(1)}) scale(${s.toFixed(3)})`);
      }
    }
    function sort() {
      const order = list().filter(i => !i.def.wall).sort((a, c) => (a.def.flat ? -1 : a.y + (a.elev ? .5 : 0)) - (c.def.flat ? -1 : c.y + (c.elev ? .5 : 0)));
      const cur = [...itemsG.children];
      if (order.length !== cur.length || order.some((it, i) => cur[i] !== it.el)) order.forEach(it => itemsG.appendChild(it.el));
    }
    function put(id, st = {}) {
      const def = V.items[id]; if (!def || placed[id]) return null;
      if (def.fox) for (const k in placed) if (placed[k].def.fox) remove(k, true);
      const it = make(def);
      const s0 = def.start || [600, 660];
      Object.assign(it, { x: st.x ?? s0[0], y: st.y ?? s0[1], flip: st.flip ?? !!def.startFlip, view: st.view === 'front' && def.front ? 'front' : 'side', on: st.on ?? !!def.startOn });
      if (def.wall) {
        clampWall(it);
        if (wallBlocked(it) && !findFreeWall(it)) return null;
        it.lastGood = [it.x, it.y]; wallG.appendChild(it.el);
      } else { clampFloor(it); itemsG.appendChild(it.el); }
      placed[id] = it; place(it); updateGlows(it); sort();
      if (def.pet) it.nextAt = performance.now() + 1500 + Math.random() * 3000;
      return it;
    }
    function remove(id, quiet) {
      const it = placed[id]; if (!it) return;
      it.walking = null;
      it.el.remove(); it.glows.forEach(([ge]) => ge.remove()); delete placed[id];
      if (sel === it) hideTools();
      if (!quiet) { sound(260, .15); save(); }
    }

    /* ---------- kæledyr ---------- */
    const pets = () => list().filter(i => i.def.pet && i.def.pet !== 'fish');
    const gear = (pet, use) => list().find(i => i.def.use === use && (i.def.forPet === pet || i.def.forPet === 'any'));
    function setSleep(it, z) { it.sleeping = z; it.el.classList.toggle('sleeping', z); }
    function walkTo(it, tx, ty, done) {
      it.walking = null; it.elev = 0; setSleep(it, false);
      const tmp = { ...it, x: tx, y: ty }; clampFloor(tmp); tx = tmp.x; ty = tmp.y;
      const x0 = it.x, y0 = it.y, dist = Math.hypot(tx - x0, ty - y0);
      if (dist < 4) { place(it); done && done(); return; }
      const speed = it.def.speed || 110, dur = Math.max(500, dist / speed * 1000), t0 = performance.now();
      if (Math.abs(tx - x0) > 3) it.flip = tx < x0;
      const token = {}; it.walking = token; it.el.classList.add('walking');
      const step = now => {
        if (it.walking !== token || !placed[it.id]) { it.el.classList.remove('walking'); return; }
        const t = Math.min(1, (now - t0) / dur), e = t < .5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2;
        it.x = x0 + (tx - x0) * e; it.y = y0 + (ty - y0) * e; place(it); sort();
        if (t < 1) requestAnimationFrame(step);
        else { it.walking = null; it.el.classList.remove('walking'); done && done(); }
      };
      if (reduce) { it.x = tx; it.y = ty; it.walking = null; it.el.classList.remove('walking'); place(it); sort(); done && done(); }
      else requestAnimationFrame(step);
    }
    function goToGear(it, g, done) {
      const s = scaleAt(g.y);
      if (g.def.use === 'bowl' || g.def.use === 'toy') {
        const side = it.x < g.x ? -1 : 1, dx = (hw(g) + (it.def.w * .8)) * s * side;
        walkTo(it, g.x + dx, g.y + 3, () => { it.flip = g.x < it.x; place(it); done && done(); });
      } else walkTo(it, g.x, g.y + 2, () => { it.elev = (g.def.seatY || 0) * s; place(it); sort(); done && done(); });
    }
    function petDecide(it) {
      if (night) {
        const bed = gear(it.def.pet, 'bed');
        if (bed && !(Math.abs(it.x - bed.x) < 3 && Math.abs(it.y - bed.y - 2) < 3)) goToGear(it, bed, () => { setSleep(it, true); });
        else setSleep(it, true);
        return;
      }
      if (it.sleeping) { setSleep(it, false); it.elev = 0; place(it); }
      const perch = gear(it.def.pet, 'perch'), toy = gear(it.def.pet, 'toy');
      if (perch && Math.random() < .35) return goToGear(it, perch, () => { floatUp(it, ['♥'], 110, '#FF9EC4'); });
      if (toy && Math.random() < .3) return goToGear(it, toy, () => { boing(it, .4); if (it.def.voice) VOICE[it.def.voice](); });
      const r = it.def.range || 320;
      walkTo(it, it.x + (Math.random() - .5) * r, it.y + (Math.random() - .5) * 120);
    }
    function petTick() {
      const now = performance.now();
      for (const it of pets()) {
        if ((drag && drag.it === it) || it.walking || it.busy) continue;
        if (now < (it.nextAt || 0)) continue;
        it.nextAt = now + (night ? 5000 : 5000 + Math.random() * 7000);
        if (night && it.sleeping) { if (Math.random() < .4) floatUp(it, ['z'], 90, '#7F98AE'); continue; }
        petDecide(it);
      }
    }
    const petTimer = setInterval(petTick, 500);
    function feed(bowl) {
      if (bowl.on) { boing(bowl, .3); return; }
      bowl.on = true; bowl.el.classList.add('on'); sound(700, .1, 'click'); boing(bowl, .4);
      const eaters = pets().filter(p => bowl.def.forPet === 'any' || p.def.pet === bowl.def.forPet).sort((a, b) => Math.hypot(a.x - bowl.x, a.y - bowl.y) - Math.hypot(b.x - bowl.x, b.y - bowl.y));
      const p = eaters[0]; if (!p) { save(); return; }
      p.busy = true;
      goToGear(p, bowl, () => {
        p.el.classList.add('eating'); tone(300, .05, 'click');
        setTimeout(() => {
          p.el.classList.remove('eating'); bowl.on = false; bowl.el.classList.remove('on'); p.busy = false;
          floatUp(p, ['♥'], 110, '#FF6F61'); if (p.def.voice) VOICE[p.def.voice]();
          p.nextAt = performance.now() + 3000; save();
        }, 2600);
      });
      save();
    }
    function roll(ball) {
      const tx = ball.x + (Math.random() - .5) * 420, ty = ball.y + (Math.random() - .5) * 160;
      const spin = ball.el.querySelector('.roll');
      if (spin) anim(spin, [{ transform: 'rotate(0)' }, { transform: `rotate(${tx > ball.x ? 720 : -720}deg)` }], { duration: 900, easing: 'ease-out' });
      sound(400, .12, 'up');
      const save0 = ball.def.speed; ball.def.speed = 480;
      walkTo(ball, tx, ty, () => {
        ball.def.speed = save0; save();
        const p = pets().find(x => ball.def.forPet === 'any' || x.def.pet === ball.def.forPet);
        if (p) { p.busy = true; goToGear(p, ball, () => { p.busy = false; boing(p, .4); if (p.def.voice) VOICE[p.def.voice](); floatUp(p, ['!'], 110, '#E2483D'); p.nextAt = performance.now() + 3000; }); }
      });
    }

    /* ---------- værktøjsknapper ---------- */
    function hideTools() { sel = null; ui.innerHTML = ''; }
    function showTools(it) {
      sel = it; const d = it.def, keys = [];
      if (d.flip !== false) keys.push('flip');
      if (d.front) keys.push('turn');
      if (opts.box !== false) keys.push('box');
      let top;
      if (d.wall) top = wallBox(it)[1] - 34;
      else { const s = scaleAt(it.y), bb = it.body.getBBox(); top = it.y - (it.elev || 0) + bb.y * s - 40; }
      top = Math.max(40, top);
      ui.innerHTML = keys.map((k, i) => {
        const x = Math.max(40, Math.min(1160, it.x + (i - (keys.length - 1) / 2) * 72));
        return `<g class="tool" data-k="${k}" role="button" aria-label="${LABEL[k]}" transform="translate(${x.toFixed(1)} ${top.toFixed(1)})"><circle r="24" cy="3" fill="#3A2614" opacity=".18"/><circle class="face" r="24" fill="#FBF9F5"/>${ICON[k]}<text y="44" text-anchor="middle">${LABEL[k]}</text></g>`;
      }).join('');
    }
    function turnAnim(it, k) {
      if (k === 'box') {
        const done = () => { remove(it.id); opts.onBox && opts.onBox(it.id); };
        const a = anim(it.body, [sq(1, 1), sq(1.1, .9), sq(.2, .2)], { duration: 220, easing: 'ease-in', fill: 'forwards' });
        hideTools(); if (a) a.onfinish = done; else done(); return;
      }
      sound(k === 'flip' ? 460 : 600, .12, 'up');
      const done = () => {
        if (k === 'flip') it.flip = !it.flip; else it.view = it.view === 'front' ? 'side' : 'front';
        if (it.def.wall) clampWall(it); else clampFloor(it);
        place(it); sort();
        anim(it.body, [{ transform: 'scaleX(.05)' }, { transform: 'scaleX(1.1)' }, { transform: 'scaleX(1)' }], { duration: 260, easing: 'ease-out' });
        showTools(it); save();
      };
      const a = anim(it.body, [{ transform: 'scaleX(1)' }, { transform: 'scaleX(.05)' }], { duration: 130, easing: 'ease-in', fill: 'forwards' });
      if (a) a.onfinish = done; else done();
    }
    ui.addEventListener('pointerdown', e => e.stopPropagation());
    ui.addEventListener('click', e => { const t = e.target.closest('.tool'); if (t && sel) turnAnim(sel, t.dataset.k); });

    /* ---------- træk ---------- */
    const pt = svg.createSVGPoint();
    const sp = e => { pt.x = e.clientX; pt.y = e.clientY; return pt.matrixTransform(svg.getScreenCTM().inverse()); };
    svg.addEventListener('pointerdown', e => {
      if (e.target.closest('.vr-ui')) return;
      const el = e.target.closest('.item');
      if (!el) { hideTools(); return; }
      const it = placed[el.dataset.id], p = sp(e);
      drag = { it, dx: it.x - p.x, dy: it.y - p.y, sx: e.clientX, sy: e.clientY, moved: false };
      try { svg.setPointerCapture(e.pointerId); } catch (_) { }
      e.preventDefault();
    });
    svg.addEventListener('pointermove', e => {
      if (!drag) return; const it = drag.it;
      if (!drag.moved) {
        if (Math.hypot(e.clientX - drag.sx, e.clientY - drag.sy) < 6) return;
        drag.moved = true; hideTools(); it.el.classList.add('lifted');
        if (it.def.pet) { it.walking = null; it.busy = false; it.el.classList.remove('eating'); setSleep(it, false); }
        if (it.elev) { it.elev = 0; drag.dy = drag.dy; }
        if (!it.def.wall) anim(it.body, [sq(1, 1), sq(.93, 1.08), sq(.97, 1.03)], { duration: 260, easing: 'ease-out', fill: 'forwards' });
        sound(420, .08, 'up');
        if (it.def.pet && it.def.voice) VOICE[it.def.voice]();
      }
      const p = sp(e); it.x = p.x + drag.dx; it.y = p.y + drag.dy;
      if (it.def.wall) {
        clampWall(it); const b = wallBlocked(it); it.el.classList.toggle('blocked', b);
        if (!b) it.lastGood = [it.x, it.y];
        if (onSide(it) !== it.wasSide) { it.wasSide = onSide(it); }
      } else clampFloor(it);
      place(it); sort();
      const fox = list().find(x => x.def.fox);
      if (fox && fox !== it) {
        const eyes = fox.el.querySelector('.eyes');
        if (eyes) eyes.style.transform = `translate(${((fox.flip ? -1 : 1) * Math.max(-4, Math.min(4, (it.x - fox.x) / 40))).toFixed(1)}px,${Math.max(-2, Math.min(2, (it.y - fox.y) / 60)).toFixed(1)}px)`;
      }
    });
    function end() {
      if (!drag) return; const { it, moved } = drag; drag = null;
      svg.querySelectorAll('.eyes').forEach(e => e.style.transform = '');
      if (moved) {
        it.el.classList.remove('lifted');
        if (it.def.wall && it.el.classList.contains('blocked')) {
          it.el.classList.remove('blocked'); [it.x, it.y] = it.lastGood; place(it);
          anim(it.body, [{ transform: 'translateX(0)' }, { transform: 'translateX(-6px)' }, { transform: 'translateX(5px)' }, { transform: 'translateX(-3px)' }, { transform: 'translateX(0)' }], { duration: 320 });
          sound(160, .2); opts.onMessage && opts.onMessage('Der er ikke plads – tingene på væggen må ikke overlappe.');
          return;
        }
        if (it.def.wall) { boing(it, .15); sound(300, .08, 'click'); }
        else { boing(it, .9); puff(it); sound(180, .12); }
        if (it.def.pet) it.nextAt = performance.now() + 4000;
        save();
      } else {
        if (it.def.pet && it.sleeping) { setSleep(it, false); it.nextAt = performance.now() + 4000; }
        for (const a of it.def.tap || [{ kind: 'boing' }]) TAP[a.kind](it, a);
        showTools(it);
      }
    }
    svg.addEventListener('pointerup', end); svg.addEventListener('pointercancel', end);

    /* ---------- tema og nat ---------- */
    function bindRoom() {
      roomG.querySelectorAll('.win').forEach(w => {
        w.setAttribute('role', 'button'); w.setAttribute('tabindex', '0'); w.setAttribute('aria-label', 'Vindue: skift mellem dag og nat');
        w.addEventListener('click', () => setNight(!night));
        w.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); setNight(!night); } });
      });
      roomG.querySelectorAll('.bgtap').forEach(b => b.addEventListener('click', () => { const f = theme.bgTaps && theme.bgTaps[b.dataset.tap]; if (f) f(b, api); }));
    }
    function fixWalls() {
      for (const it of list()) if (it.def.wall && wallBlocked(it)) { if (findFreeWall(it)) { it.lastGood = [it.x, it.y]; place(it); } else { remove(it.id, true); opts.onBox && opts.onBox(it.id); } }
    }
    function setTheme(id, quiet) {
      const t = V.themes[id]; if (!t) return;
      const apply = () => {
        theme = t; roomG.innerHTML = t.room; bgGlows.innerHTML = t.bgGlows || '';
        svg.setAttribute('data-theme', t.id);
        nightR.setAttribute('fill', t.night?.color || '#232A58'); svg.style.setProperty('--vr-night-op', t.night?.opacity ?? .66);
        bindRoom(); fixWalls(); svg.classList.remove('swap');
        if (!quiet) save();
      };
      if (quiet || !theme || reduce) apply(); else { svg.classList.add('swap'); setTimeout(apply, 220); sound(520, .2, 'up'); }
    }
    function setNight(n, quiet) {
      night = !!n; svg.classList.toggle('night', night);
      list().forEach(updateGlows);
      const now = performance.now();
      for (const p of pets()) { p.nextAt = now + 300 + Math.random() * 1500; if (!night && p.sleeping) { setSleep(p, false); p.elev = 0; place(p); } }
      if (!quiet) { sound(night ? 240 : 520, .3, night ? 'pop' : 'up'); save(); }
      opts.onNight && opts.onNight(night);
    }

    (function blink() {
      if (!reduce) svg.querySelectorAll('.item.fox:not(.sleeping), .item.pet:not(.sleeping)').forEach(f => { if (Math.random() < .7) { f.classList.add('blinking'); setTimeout(() => f.classList.remove('blinking'), 130); } });
      setTimeout(blink, 2400 + Math.random() * 2800);
    })();

    /* ---------- tilstand ---------- */
    function getState() {
      const items = list().map(it => ({ id: it.id, x: Math.round(it.x), y: Math.round(it.y), flip: it.flip, view: it.view, on: it.def.use === 'bowl' ? false : it.on }));
      return { theme: theme && theme.id, night, items };
    }
    let loading = false;
    function save() { if (!loading && opts.onChange) opts.onChange(getState()); }
    function setState(st) {
      loading = true;
      for (const id in placed) remove(id, true);
      setTheme((st && V.themes[st.theme]) ? st.theme : (opts.defaultTheme || V.order[0]), true);
      for (const i of (st && st.items) || []) put(i.id, i);
      setNight(!!(st && st.night), true); hideTools();
      loading = false;
    }
    function furnish(themeId) {
      for (const id in placed) if (!placed[id].def.pet && !placed[id].def.forPet) remove(id, true);
      const t = V.themes[themeId];
      for (const def of t.items) if (def.start && !def.fox) put(def.id);
      const fox = (t.items.find(d => d.fox) || {}).id; if (fox) put(fox);
      save();
    }

    setState(opts.state);
    return {
      svg, getState, setState, setTheme, setNight, furnish,
      get theme() { return theme && theme.id; }, get night() { return night; },
      placedIds: () => Object.keys(placed),
      place(id) { const it = put(id); if (it) { if (!it.def.wall) { boing(it, 1); puff(it); } else boing(it, .2); sound(300, .15, 'up'); showTools(it); save(); } return !!it; },
      remove(id) { remove(id); },
      setMuted(m) { muted = !!m; },
      destroy() { clearInterval(petTimer); }
    };
  };

  V.thumb = function (id) {
    const def = V.items[id]; if (!def) return '';
    let probe = document.getElementById('vr-probe');
    if (!probe) { probe = document.createElementNS(NS, 'svg'); probe.id = 'vr-probe'; probe.setAttribute('style', 'position:absolute;width:0;height:0;overflow:hidden'); document.body.appendChild(probe); }
    probe.innerHTML = `<g>${def.side}</g>`;
    const b = probe.firstChild.getBBox(), pad = 8;
    probe.innerHTML = '';
    return `<svg viewBox="${(b.x - pad).toFixed(0)} ${(b.y - pad).toFixed(0)} ${(b.width + pad * 2).toFixed(0)} ${(b.height + pad * 2).toFixed(0)}" aria-hidden="true">${def.side}</svg>`;
  };
})();
