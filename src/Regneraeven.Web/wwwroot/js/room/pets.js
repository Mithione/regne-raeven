/* Regneræven – Mit værelse: kæledyr og udstyr (pakke, ikke et tema) */
(function () {
  const css = `
  .vr .pet .leg{transform-box:fill-box;transform-origin:50% 0%}
  .vr .pet.walking .leg.a{animation:pt-step .32s ease-in-out infinite alternate}
  .vr .pet.walking .leg.b{animation:pt-step .32s ease-in-out infinite alternate-reverse}
  @keyframes pt-step{from{transform:rotate(-16deg)}to{transform:rotate(16deg)}}
  .vr .pet .bob{transform-box:fill-box;transform-origin:50% 100%}
  .vr .pet.walking .bob{animation:pt-bob .32s ease-in-out infinite alternate}
  @keyframes pt-bob{to{transform:translateY(-3px)}}
  .vr .pet-rabbit.walking .bob{animation:pt-hop .42s ease-out infinite}
  @keyframes pt-hop{0%,100%{transform:translateY(0) scale(1.05,.95)}40%{transform:translateY(-16px) scale(.95,1.05)}}
  .vr .pet .ptail{transform-box:fill-box}
  .vr .pet-dog .ptail{transform-origin:100% 100%;animation:pt-wag .35s ease-in-out infinite alternate}
  @keyframes pt-wag{from{transform:rotate(-14deg)}to{transform:rotate(14deg)}}
  .vr .pet-cat .ptail{transform-origin:100% 100%;animation:pt-sway 2.6s ease-in-out infinite alternate}
  @keyframes pt-sway{from{transform:rotate(-8deg)}to{transform:rotate(10deg)}}
  .vr .pet.sleeping .ptail{animation-duration:6s}
  .vr .pet .phead{transform-box:fill-box;transform-origin:20% 90%}
  .vr .pet.eating .phead{animation:pt-eat .3s ease-in-out infinite alternate}
  @keyframes pt-eat{from{transform:rotate(0)}to{transform:rotate(22deg)}}
  .vr .pet.sleeping .breathe{animation-duration:5s}
  .vr .pet-rabbit .nose{transform-box:fill-box;transform-origin:center;animation:pt-nose 1.4s steps(2) infinite}
  @keyframes pt-nose{50%{transform:scale(1.25,.8)}}
  .vr .food{opacity:0;transition:opacity .3s}.vr .item.on .food{opacity:1}
  .vr .fish{animation:pt-swim 9s linear infinite}
  .vr .fish.f2{animation-duration:12s;animation-delay:-5s}
  .vr .fish.f3{animation-duration:7s;animation-delay:-2s}
  @keyframes pt-swim{0%{transform:translateX(-40px) scaleX(1)}45%{transform:translateX(40px) scaleX(1)}50%{transform:translateX(40px) scaleX(-1)}95%{transform:translateX(-40px) scaleX(-1)}100%{transform:translateX(-40px) scaleX(1)}}
  .vr .fish>g{transform-box:fill-box;transform-origin:center}
  .vr .bubble{animation:pt-bubble 3s ease-in infinite;opacity:0}
  @keyframes pt-bubble{0%{opacity:0;transform:translateY(0)}20%{opacity:.8}100%{opacity:0;transform:translateY(-80px)}}
  .vr .weed{transform-box:fill-box;transform-origin:50% 100%;animation:pt-weed 3.5s ease-in-out infinite alternate}
  @keyframes pt-weed{from{transform:skewX(-6deg)}to{transform:skewX(6deg)}}
  .vr .pompom{transform-origin:-14px -120px;animation:pt-pom 2.2s ease-in-out infinite alternate}
  @keyframes pt-pom{from{transform:rotate(-10deg)}to{transform:rotate(10deg)}}`;

  /* ---------- hund (ser mod højre) ---------- */
  const dog = `
    <g class="bob">
      <g class="ptail"><path d="M-44 -64 Q-66 -82 -60 -104" stroke="#C08850" stroke-width="10" fill="none" stroke-linecap="round"/><circle cx="-60" cy="-104" r="5" fill="#FFF6EA"/></g>
      <rect class="leg b" x="-40" y="-56" width="13" height="52" rx="6" fill="#B87E48"/>
      <rect class="leg b" x="24" y="-56" width="13" height="52" rx="6" fill="#B87E48"/>
      <ellipse cx="-4" cy="-64" rx="52" ry="28" fill="#D9A066"/>
      <path d="M-56 -60 Q-4 -30 48 -62 Q40 -38 -4 -36 Q-46 -38 -56 -60Z" fill="#C08850"/>
      <ellipse cx="-18" cy="-80" rx="22" ry="10" fill="#8A5A34" opacity=".55"/>
      <rect class="leg a" x="-30" y="-56" width="13" height="52" rx="6" fill="#D9A066"/>
      <rect class="leg a" x="32" y="-56" width="13" height="52" rx="6" fill="#D9A066"/>
      <ellipse cx="-23" cy="-4" rx="9" ry="5" fill="#FFF6EA"/><ellipse cx="39" cy="-4" rx="9" ry="5" fill="#FFF6EA"/>
      <ellipse cx="34" cy="-60" rx="16" ry="20" fill="#FFF6EA"/>
      <g class="phead">
        <path d="M30 -88 L46 -78" stroke="#E2483D" stroke-width="9" stroke-linecap="round"/><circle cx="40" cy="-74" r="5" fill="#F4C542"/>
        <circle cx="50" cy="-100" r="26" fill="#D9A066"/>
        <ellipse cx="72" cy="-90" rx="18" ry="13" fill="#F1C893"/>
        <ellipse cx="87" cy="-95" rx="7" ry="5.5" fill="#2B2340"/><circle cx="85" cy="-97" r="1.8" fill="#FFFFFF"/>
        <path d="M74 -82 Q80 -78 86 -82" stroke="#2B2340" stroke-width="2.5" fill="none" stroke-linecap="round"/>
        <g class="eye"><ellipse cx="58" cy="-106" rx="4.5" ry="5.5" fill="#2B2340"/><circle cx="59.5" cy="-108" r="1.6" fill="#FFFFFF"/></g>
        <path d="M36 -122 Q22 -120 22 -100 Q22 -80 32 -76 Q42 -80 42 -100 Q42 -118 36 -122Z" fill="#8A5A34"/>
      </g>
    </g>`;

  /* ---------- kat (ser mod højre) ---------- */
  const cat = `
    <g class="bob">
      <g class="ptail"><path d="M-40 -52 Q-78 -62 -74 -104 Q-72 -120 -60 -116" stroke="#8C93A8" stroke-width="9" fill="none" stroke-linecap="round"/><path d="M-76 -90 l8 -2 M-77 -102 l8 0" stroke="#6E7590" stroke-width="3"/></g>
      <rect class="leg b" x="-34" y="-46" width="10" height="44" rx="5" fill="#7E8599"/>
      <rect class="leg b" x="20" y="-46" width="10" height="44" rx="5" fill="#7E8599"/>
      <ellipse cx="-4" cy="-52" rx="42" ry="20" fill="#9AA1B5"/>
      <path d="M-44 -50 Q-4 -28 36 -50 Q30 -34 -4 -32 Q-38 -34 -44 -50Z" fill="#868DA2"/>
      <path d="M-26 -70 q4 10 0 16 M-12 -72 q4 10 0 16 M2 -72 q4 10 0 16" stroke="#6E7590" stroke-width="4" fill="none" stroke-linecap="round"/>
      <rect class="leg a" x="-26" y="-46" width="10" height="44" rx="5" fill="#9AA1B5"/>
      <rect class="leg a" x="28" y="-46" width="10" height="44" rx="5" fill="#9AA1B5"/>
      <ellipse cx="-21" cy="-3" rx="7" ry="4" fill="#F7F4EF"/><ellipse cx="33" cy="-3" rx="7" ry="4" fill="#F7F4EF"/>
      <g class="phead">
        <path d="M24 -88 L20 -114 L40 -96Z" fill="#9AA1B5"/><path d="M26 -94 L24 -108 L35 -97Z" fill="#F6B8CC"/>
        <path d="M46 -96 L60 -114 L60 -88Z" fill="#868DA2"/><path d="M50 -95 L58 -106 L58 -92Z" fill="#F6B8CC"/>
        <circle cx="42" cy="-76" r="23" fill="#9AA1B5"/>
        <path d="M30 -96 q4 6 0 10 M42 -98 v8" stroke="#6E7590" stroke-width="3" fill="none" stroke-linecap="round"/>
        <ellipse cx="52" cy="-66" rx="13" ry="10" fill="#F7F4EF"/>
        <path d="M51 -71 L57 -71 L54 -67Z" fill="#F08AA8"/>
        <path d="M54 -67 v3 M54 -64 q-4 3 -7 0 M54 -64 q4 3 7 0" stroke="#5A6075" stroke-width="1.8" fill="none" stroke-linecap="round"/>
        <path d="M60 -68 l16 -3 M60 -65 l16 2 M44 -68 l-14 -3" stroke="#E6E8EE" stroke-width="1.5"/>
        <g class="eye"><ellipse cx="38" cy="-80" rx="5" ry="6" fill="#8FD07A"/><ellipse cx="38.5" cy="-80" rx="1.8" ry="5" fill="#2B2340"/></g>
        <g class="eye"><ellipse cx="54" cy="-81" rx="4.5" ry="5.5" fill="#8FD07A"/><ellipse cx="54.5" cy="-81" rx="1.6" ry="4.6" fill="#2B2340"/></g>
      </g>
    </g>`;

  /* ---------- kanin (ser mod højre) ---------- */
  const rabbit = `
    <g class="bob">
      <circle cx="-38" cy="-40" r="11" fill="#FFFFFF"/>
      <ellipse cx="-6" cy="-36" rx="36" ry="30" fill="#F7F1E8"/>
      <path d="M-42 -30 Q-6 -2 30 -30 Q26 -8 -6 -6 Q-36 -8 -42 -30Z" fill="#E6DCCE"/>
      <ellipse cx="-14" cy="-6" rx="22" ry="7" fill="#E6DCCE"/><ellipse cx="20" cy="-5" rx="9" ry="5" fill="#F7F1E8"/>
      <g class="phead">
        <g transform="rotate(-12 18 -84)"><ellipse cx="18" cy="-100" rx="8" ry="26" fill="#F7F1E8"/><ellipse cx="18" cy="-100" rx="4" ry="19" fill="#F6B8CC"/></g>
        <g transform="rotate(10 32 -84)"><ellipse cx="32" cy="-100" rx="8" ry="26" fill="#EDE5D9"/><ellipse cx="32" cy="-100" rx="4" ry="19" fill="#F0A8BE"/></g>
        <circle cx="28" cy="-62" r="21" fill="#F7F1E8"/>
        <g class="eye"><circle cx="36" cy="-66" r="4.5" fill="#2B2340"/><circle cx="37.5" cy="-67.5" r="1.5" fill="#FFFFFF"/></g>
        <ellipse cx="34" cy="-54" rx="6" ry="4" fill="#F6B8CC" opacity=".7"/>
        <ellipse class="nose" cx="47" cy="-60" rx="3.5" ry="2.6" fill="#F08AA8"/>
        <path d="M47 -58 q-2 4 -5 3 M47 -58 q2 4 5 3" stroke="#B9A99A" stroke-width="1.5" fill="none"/>
      </g>
    </g>`;

  /* ---------- akvarium med fisk ---------- */
  const fishG = (cls, y, body, fin, s = 1) => `<g class="fish ${cls}"><g transform="translate(0 ${y}) scale(${s})"><path d="M-14 0 L-24 -8 V8Z" fill="${fin}"/><ellipse cx="0" cy="0" rx="14" ry="8" fill="${body}"/><circle cx="7" cy="-2" r="2" fill="#2B2340"/><path d="M-2 -7 Q2 -12 6 -7" fill="${fin}"/></g></g>`;
  const aquarium = `
    <rect x="-72" y="-74" width="144" height="74" rx="4" fill="#D8B58A"/><rect x="40" y="-74" width="32" height="74" rx="4" fill="#C29B6C"/>
    <path d="M-62 -64 H-4 V-8 H-62Z M4 -64 H62 V-8 H4Z" fill="none" stroke="#C29B6C" stroke-width="3"/>
    <circle cx="-10" cy="-36" r="3" fill="#A9845A"/><circle cx="10" cy="-36" r="3" fill="#A9845A"/>
    <rect x="-68" y="-186" width="136" height="112" rx="6" fill="#7FC6E8"/>
    <rect x="-68" y="-186" width="136" height="14" rx="6" fill="#A9DCF2"/>
    <rect x="-68" y="-92" width="136" height="18" fill="#E8C9A0"/>
    <g fill="#D2AE80"><circle cx="-50" cy="-84" r="3"/><circle cx="-30" cy="-80" r="2.5"/><circle cx="20" cy="-83" r="3"/><circle cx="46" cy="-79" r="2.5"/></g>
    <path class="weed" d="M-46 -90 Q-54 -110 -46 -126 Q-40 -110 -46 -90Z M-36 -90 Q-30 -116 -40 -140 Q-24 -116 -30 -90Z" fill="#4CB86B"/>
    <path class="weed" d="M44 -90 Q36 -114 46 -134 Q54 -112 50 -90Z" fill="#3E9F5B"/>
    <path d="M6 -92 V-118 H12 V-112 H18 V-118 H24 V-112 H30 V-118 H36 V-92Z" fill="#C9CED8"/><path d="M17 -92 V-102 Q21 -108 25 -102 V-92Z" fill="#6E7A90"/>
    ${fishG('f1', -142, '#FF8A3D', '#E06F24')}${fishG('f2', -118, '#4D8FE0', '#F4C542', .85)}${fishG('f3', -160, '#FFB0C4', '#F08AA8', .7)}
    <circle class="bubble" cx="-20" cy="-96" r="3" fill="#FFFFFF"/><circle class="bubble" cx="-16" cy="-96" r="2" fill="#FFFFFF" style="animation-delay:-1s"/><circle class="bubble" cx="30" cy="-96" r="2.5" fill="#FFFFFF" style="animation-delay:-2s"/>
    <path d="M-60 -170 V-100" stroke="#FFFFFF" stroke-width="5" opacity=".35" stroke-linecap="round"/>
    <rect x="-72" y="-194" width="144" height="12" rx="4" fill="#3B3F46"/><rect x="-60" y="-184" width="120" height="3" fill="#FFF3C8"/>`;
  function feedFish(it, api) {
    const s = api.scaleAt(it.y), f = it.flip ? -1 : 1;
    for (let i = 0; i < 9; i++) {
      const x = it.x + (Math.random() - .5) * 90 * s * f, y = it.y - 182 * s;
      const c = api.spawn('circle', { cx: x, cy: y, r: 2.2, fill: '#C9864A' });
      api.fly(c, [{ transform: 'translateY(0)', opacity: 1 }, { transform: `translateY(${(40 + Math.random() * 40) * s}px)`, opacity: 0 }], 1400 + Math.random() * 600);
    }
    it.el.querySelectorAll('.fish > g').forEach(g => api.anim(g, [{ transform: 'translateY(0)' }, { transform: 'translateY(-18px)' }, { transform: 'translateY(0)' }], { duration: 900, easing: 'ease-in-out' }));
    api.voice.blub(); api.floatUp(it, ['♥'], 200, '#4D8FE0');
  }

  /* ---------- udstyr ---------- */
  const dogBed = `
    <ellipse cx="0" cy="-16" rx="74" ry="22" fill="#B24A3A"/>
    <ellipse cx="0" cy="-22" rx="74" ry="22" fill="#C9604A"/>
    <ellipse cx="0" cy="-26" rx="56" ry="14" fill="#F4E6D0"/>
    <path d="M-56 -26 Q0 -10 56 -26 Q50 -16 0 -14 Q-50 -16 -56 -26Z" fill="#E6D3B8"/>
    <g fill="#F4E6D0"><path d="M-56 -12 h12 M-56 -12 m0 -3 a3 3 0 1 0 0 6 M-44 -12 m0 -3 a3 3 0 1 1 0 6" stroke="#F4E6D0" stroke-width="3"/><path d="M40 -10 h12" stroke="#F4E6D0" stroke-width="3"/><circle cx="40" cy="-12" r="2.5"/><circle cx="40" cy="-8" r="2.5"/><circle cx="52" cy="-12" r="2.5"/><circle cx="52" cy="-8" r="2.5"/></g>`;
  const bowl = (col, shade, food, icon) => `
    <path d="M-26 -18 H26 L20 0 H-20Z" fill="${col}"/><path d="M8 -18 H26 L20 0 H6Z" fill="${shade}"/>
    <ellipse cx="0" cy="-18" rx="26" ry="6" fill="${shade}"/><ellipse cx="0" cy="-19" rx="21" ry="4" fill="#5A3A2A"/>
    <g class="food">${food}</g>${icon}`;
  const kibble = '<ellipse cx="0" cy="-22" rx="18" ry="6" fill="#B9773E"/><g fill="#9C5F2C"><circle cx="-8" cy="-24" r="3"/><circle cx="2" cy="-26" r="3"/><circle cx="10" cy="-22" r="3"/><circle cx="-2" cy="-21" r="2.5"/></g>';
  const fishFood = '<ellipse cx="0" cy="-22" rx="18" ry="6" fill="#E3A07A"/><g fill="#C9785A"><path d="M-10 -24 l6 -3 v6Z M2 -26 l6 -3 v6Z M8 -21 l6 -3 v6Z"/></g>';
  const carrots = '<path d="M-10 -20 L-4 -44 L2 -20Z M2 -20 L10 -40 L14 -18Z" fill="#FF8A3D"/><path d="M-4 -44 l-4 -8 M-4 -44 l3 -9 M10 -40 l2 -9 M10 -40 l6 -6" stroke="#4CB86B" stroke-width="3" stroke-linecap="round"/>';
  const dogBowl = bowl('#E2483D', '#C23A30', kibble, '<path d="M-6 -9 h12" stroke="#FFFFFF" stroke-width="3" stroke-linecap="round"/><circle cx="-6" cy="-11" r="2" fill="#FFF"/><circle cx="-6" cy="-7" r="2" fill="#FFF"/><circle cx="6" cy="-11" r="2" fill="#FFF"/><circle cx="6" cy="-7" r="2" fill="#FFF"/>');
  const catBowl = bowl('#F6B8CC', '#E58FAE', fishFood, '<path d="M-7 -9 q7 -6 12 0 q-5 6 -12 0Z M5 -9 l4 -3 v6Z" fill="#FFFFFF"/>');
  const rabbitBowl = bowl('#8FD07A', '#6DB15A', carrots, '<circle cx="0" cy="-9" r="3" fill="#FFFFFF"/>');
  const ball = `<g class="roll" style="transform-box:fill-box;transform-origin:center"><circle cx="0" cy="-12" r="12" fill="#E2483D"/><path d="M-12 -12 Q0 -4 12 -12" stroke="#F4C542" stroke-width="4" fill="none"/><path d="M-3 -21 a5 5 0 0 1 6 -1" stroke="#FFFFFF" stroke-width="2.5" fill="none" stroke-linecap="round" opacity=".7"/></g>`;
  const catBed = `
    <ellipse cx="0" cy="-12" rx="56" ry="16" fill="#C29B6C"/>
    <path d="M-56 -12 Q-58 -36 -46 -40 H46 Q58 -36 56 -12 Q0 4 -56 -12Z" fill="#D8B58A"/>
    <path d="M-50 -30 Q0 -20 50 -30 M-54 -20 Q0 -8 54 -20" stroke="#C29B6C" stroke-width="3" fill="none"/>
    <path d="M-40 -40 v26 M-24 -40 v28 M-8 -40 v30 M8 -40 v30 M24 -40 v28 M40 -40 v26" stroke="#E6C9A2" stroke-width="2" stroke-dasharray="4 5"/>
    <ellipse cx="0" cy="-40" rx="46" ry="10" fill="#F6B8CC"/><ellipse cx="0" cy="-42" rx="36" ry="6" fill="#F9CCDA"/>`;
  const catTree = `
    <rect x="-56" y="-14" width="112" height="14" rx="4" fill="#D9CBB4"/><rect x="-56" y="-6" width="112" height="6" rx="3" fill="#C4B49A"/>
    <rect x="-34" y="-96" width="18" height="84" fill="#C9A878"/><path d="M-34 -88 h18 M-34 -76 h18 M-34 -64 h18 M-34 -52 h18 M-34 -40 h18 M-34 -28 h18" stroke="#B08D5E" stroke-width="2"/>
    <rect x="16" y="-176" width="18" height="164" fill="#C9A878"/><path d="M16 -168 h18 M16 -156 h18 M16 -144 h18 M16 -132 h18 M16 -120 h18 M16 -108 h18 M16 -96 h18 M16 -84 h18 M16 -72 h18 M16 -60 h18 M16 -48 h18 M16 -36 h18 M16 -24 h18" stroke="#B08D5E" stroke-width="2"/>
    <ellipse cx="-14" cy="-100" rx="44" ry="10" fill="#C4B49A"/><ellipse cx="-14" cy="-104" rx="44" ry="10" fill="#E8DCC8"/>
    <g class="pompom"><path d="M-14 -120 V-66" stroke="#8C7A60" stroke-width="2"/><circle cx="-14" cy="-62" r="7" fill="#FF9EC4"/></g>
    <ellipse cx="25" cy="-176" rx="42" ry="10" fill="#C4B49A"/><ellipse cx="25" cy="-180" rx="42" ry="10" fill="#E8DCC8"/>`;
  const hutch = `
    <rect x="-62" y="-72" width="124" height="72" rx="4" fill="#E3C9A3"/><rect x="30" y="-72" width="32" height="72" rx="4" fill="#CFB088"/>
    <path d="M-62 -54 H62 M-62 -36 H62 M-62 -18 H62" stroke="#CFB088" stroke-width="2.5"/>
    <path d="M-72 -70 L0 -116 L72 -70Z" fill="#C9604A"/><path d="M0 -116 L72 -70 H40Z" fill="#B24A3A"/>
    <path d="M-60 -74 L0 -112 L60 -74" stroke="#E07A60" stroke-width="3" fill="none"/>
    <path d="M-30 0 V-38 Q-30 -56 -12 -56 Q6 -56 6 -38 V0Z" fill="#6A4A30"/>
    <path d="M-34 0 q6 -8 10 0 q6 -10 12 0 q6 -9 10 0 q6 -8 10 0" stroke="#F4D06F" stroke-width="3" fill="none"/>
    <circle cx="36" cy="-42" r="12" fill="#6A4A30"/><path d="M24 -42 H48 M36 -54 V-30" stroke="#E3C9A3" stroke-width="3"/>`;

  const P = (o) => Object.assign({ cat: 'Kæledyr' }, o);
  Vaerelse.registerPack({
    id: 'pets', name: 'Kæledyr', desc: 'Dyr, der går rundt, spiser og sover – og ting til dem.',
    colors: ['#D9A066', '#9AA1B5', '#F7F1E8', '#7FC6E8'], css,
    items: [
      P({ id: 'pet-dog', name: 'Hund', price: 250, pet: 'dog', voice: 'bark', speed: 120, w: 60, shadow: [56, 9], start: [520, 700], side: dog, tap: [{ kind: 'jump', voice: 'bark', hgt: 40, chars: ['Vov!'], color: '#C08850', h: 140 }] }),
      P({ id: 'pet-cat', name: 'Kat', price: 220, pet: 'cat', voice: 'meow', speed: 90, w: 50, shadow: [46, 8], start: [820, 705], side: cat, tap: [{ kind: 'say', voice: 'meow', chars: ['Miav', '♥'], color: '#8C93A8', h: 120 }] }),
      P({ id: 'pet-rabbit', name: 'Kanin', price: 180, pet: 'rabbit', voice: 'squeak', speed: 140, range: 260, w: 40, shadow: [40, 8], start: [470, 720], side: rabbit, tap: [{ kind: 'jump', voice: 'squeak', hgt: 50, chars: ['♥'], color: '#F08AA8', h: 110 }] }),
      P({ id: 'pet-fish', name: 'Akvarium med fisk', price: 160, pet: 'fish', w: 72, shadow: [76, 10], start: [1100, 560], side: aquarium, tap: [{ kind: 'custom', fn: feedFish }], glows: [{ ox: 0, oy: -130, r: 130, grad: 'teal', when: 'night' }] }),
      P({ id: 'eq-dogbed', name: 'Hundekurv', cat: 'Udstyr', price: 70, use: 'bed', forPet: 'dog', seatY: 10, flip: false, w: 74, shadow: [74, 10], start: [900, 765], side: dogBed, tap: [{ kind: 'squish', k: .6 }] }),
      P({ id: 'eq-dogbowl', name: 'Madskål til hund', cat: 'Udstyr', price: 30, use: 'bowl', forPet: 'dog', flip: false, w: 26, shadow: [26, 5], start: [420, 775], side: dogBowl, tap: [{ kind: 'feed' }] }),
      P({ id: 'eq-ball', name: 'Hundebold', cat: 'Udstyr', price: 20, use: 'toy', forPet: 'dog', flip: false, w: 14, shadow: [12, 4], start: [760, 770], side: ball, tap: [{ kind: 'roll' }] }),
      P({ id: 'eq-catbed', name: 'Kattekurv', cat: 'Udstyr', price: 60, use: 'bed', forPet: 'cat', seatY: 30, flip: false, w: 56, shadow: [56, 9], start: [1120, 735], side: catBed, tap: [{ kind: 'squish', k: .5 }] }),
      P({ id: 'eq-cattree', name: 'Kradsetræ', cat: 'Udstyr', price: 90, use: 'perch', forPet: 'cat', seatY: 178, w: 56, shadow: [58, 9], start: [1120, 640], side: catTree, tap: [{ kind: 'wiggle', sel: '.pompom', deg: 20, f: 700 }] }),
      P({ id: 'eq-catbowl', name: 'Madskål til kat', cat: 'Udstyr', price: 30, use: 'bowl', forPet: 'cat', flip: false, w: 26, shadow: [26, 5], start: [1010, 778], side: catBowl, tap: [{ kind: 'feed' }] }),
      P({ id: 'eq-hutch', name: 'Kaninhus', cat: 'Udstyr', price: 80, use: 'bed', forPet: 'rabbit', seatY: 0, w: 70, shadow: [70, 10], start: [140, 640], side: hutch, tap: [{ kind: 'boing', k: .3 }] }),
      P({ id: 'eq-rabbitbowl', name: 'Gulerodsskål', cat: 'Udstyr', price: 25, use: 'bowl', forPet: 'rabbit', flip: false, w: 26, shadow: [26, 5], start: [340, 778], side: rabbitBowl, tap: [{ kind: 'feed' }] })
    ]
  });
})();
