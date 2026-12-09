/* Regneræven – Mit værelse: tema »Sport« */
(function () {
  const U = Vaerelse.util;

  /* fodbold: hvid kugle med femkanter */
  const pent = (cx, cy, R, rot = -90) => 'M' + Array.from({ length: 5 }, (_, i) => { const a = (rot + i * 72) * Math.PI / 180; return `${(cx + Math.cos(a) * R).toFixed(1)} ${(cy + Math.sin(a) * R).toFixed(1)}`; }).join(' L') + 'Z';
  const ball = (cx, cy, r, shade = true) => {
    let h = `<circle cx="${cx}" cy="${cy}" r="${r}" fill="#F7F8FA"/>`;
    if (shade) h += `<path d="M${cx + r * .2} ${cy - r * .98} A${r} ${r} 0 0 1 ${cx} ${cy + r} A${r * 1.2} ${r * 1.2} 0 0 0 ${cx + r * .2} ${cy - r * .98}Z" fill="#DDE2EA"/>`;
    h += `<path d="${pent(cx, cy, r * .36)}" fill="#2A2F3A"/>`;
    for (let i = 0; i < 5; i++) { const a = (-90 + i * 72) * Math.PI / 180, x = cx + Math.cos(a) * r * .8, y = cy + Math.sin(a) * r * .8; h += `<path d="M${(cx + Math.cos(a) * r * .36).toFixed(1)} ${(cy + Math.sin(a) * r * .36).toFixed(1)} L${x.toFixed(1)} ${y.toFixed(1)}" stroke="#AEB5C2" stroke-width="${Math.max(1, r / 12).toFixed(1)}"/><circle cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" r="${(r * .17).toFixed(1)}" fill="#2A2F3A"/>`; }
    return h;
  };
  const basket = (cx, cy, r) => `<circle cx="${cx}" cy="${cy}" r="${r}" fill="#F08A2E"/><path d="M${cx + r * .2} ${cy - r} A${r} ${r} 0 0 1 ${cx} ${cy + r} A${r * 1.2} ${r * 1.2} 0 0 0 ${cx + r * .2} ${cy - r}Z" fill="#D9731C"/><path d="M${cx - r} ${cy} H${cx + r} M${cx} ${cy - r} V${cy + r} M${cx - r * .7} ${cy - r * .7} Q${cx - r * .2} ${cy} ${cx - r * .7} ${cy + r * .7} M${cx + r * .7} ${cy - r * .7} Q${cx + r * .2} ${cy} ${cx + r * .7} ${cy + r * .7}" stroke="#9E4F14" stroke-width="${(r / 10).toFixed(1)}" fill="none"/>`;

  const defs = `
    <pattern id="sp-stripes" width="48" height="300" patternUnits="userSpaceOnUse" x="200"><rect width="48" height="300" fill="#DCE6EE"/><rect x="24" width="24" height="300" fill="#D3DFE9"/></pattern>
    <linearGradient id="sp-sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7CC4F0"/><stop offset="1" stop-color="#D6EEFB"/></linearGradient>
    <linearGradient id="sp-skyNight" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0F1B38"/><stop offset="1" stop-color="#2A4275"/></linearGradient>
    <linearGradient id="sp-beam" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF7D6" stop-opacity=".85"/><stop offset="1" stop-color="#FFF7D6" stop-opacity="0"/></linearGradient>
    <clipPath id="sp-glass"><rect x="728" y="74" width="174" height="212" rx="2"/></clipPath>
    <clipPath id="sp-rugClip"><path d="M-180 -50 H180 Q188 -50 190 -44 L210 42 Q212 50 204 50 H-204 Q-212 50 -210 42 L-190 -44 Q-188 -50 -180 -50Z"/></clipPath>
    <clipPath id="sp-rugClip2"><path d="M-100 -96 H100 Q108 -96 110 -90 L126 88 Q127 96 119 96 H-119 Q-127 96 -126 88 L-110 -90 Q-108 -96 -100 -96Z"/></clipPath>`;

  /* vimpelkæde */
  const P0 = [225, 34], C = [455, 100], P1 = [690, 40], cols = ['#E2483D', '#F7F8FA', '#3B6FD8', '#F4C542'];
  let flags = '';
  for (let i = 0, t = .06; t < .97; t += .085, i++) {
    const [x, y] = U.quad(P0, C, P1, t), [x2, y2] = U.quad(P0, C, P1, t + .01), ang = Math.atan2(y2 - y, x2 - x) * 180 / Math.PI;
    flags += `<g transform="translate(${x.toFixed(1)} ${y.toFixed(1)}) rotate(${ang.toFixed(1)})"><path d="M-13 0 H13 L0 34Z" fill="${cols[i % 4]}"/><path d="M0 0 H13 L0 34Z" fill="#000" opacity=".08"/></g>`;
  }

  /* publikum på tribunen */
  const r = U.rnd(9); let crowd = '';
  for (let i = 0; i < 40; i++) crowd += `<circle cx="${(730 + r() * 170).toFixed(0)}" cy="${(198 + r() * 10).toFixed(0)}" r="2.2" fill="${['#E2483D', '#F4C542', '#3B6FD8', '#F7F8FA'][i % 4]}"/>`;

  const wTrophy = U.center(`
      <rect x="0" y="70" width="156" height="10" rx="2" fill="#C49A6C"/><path d="M14 80 L26 80 L26 96Z M130 80 L142 80 L130 96Z" fill="#A9804F"/>
      <path d="M22 26 H58 Q58 56 40 60 Q22 56 22 26Z" fill="#F4C542"/><path d="M40 26 H58 Q58 56 40 60Z" fill="#DBA92C"/>
      <path d="M22 32 Q10 32 12 42 Q14 50 24 48 M58 32 Q70 32 68 42 Q66 50 56 48" stroke="#DBA92C" stroke-width="4" fill="none"/>
      <rect x="36" y="58" width="8" height="6" fill="#DBA92C"/><rect x="28" y="62" width="24" height="8" rx="2" fill="#2A2F3A"/>
      <path d="M76 42 H98 Q98 60 87 62 Q76 60 76 42Z" fill="#DDE2EA"/><rect x="84" y="60" width="6" height="4" fill="#C9CED8"/><rect x="78" y="63" width="18" height="7" rx="2" fill="#2A2F3A"/>
      ${ball(128, 50, 13)}<rect x="118" y="62" width="20" height="8" rx="2" fill="#2A2F3A"/>
      <path d="M24 82 L34 108 L44 82 M64 82 L74 108 L84 82 M104 82 L114 108 L124 82" stroke-width="7" fill="none" stroke="#E2483D"/>
      <path d="M64 82 L74 108 L84 82" stroke-width="7" fill="none" stroke="#3B6FD8"/>
      <circle cx="34" cy="114" r="9" fill="#F4C542"/><circle cx="74" cy="114" r="9" fill="#DDE2EA"/><circle cx="114" cy="114" r="9" fill="#D8955A"/>
    `, 78, 75);
  const wJersey = U.center(`<g>
      <rect x="290" y="266" width="128" height="4" fill="#23395B" opacity=".12"/>
      <rect x="288" y="98" width="128" height="166" rx="4" fill="#C49A6C"/><rect x="296" y="106" width="112" height="150" fill="#F7F8FA"/>
      <path d="M326 128 L340 120 Q352 132 364 120 L378 128 L396 148 L384 160 L376 152 V238 H328 V152 L320 160 L308 148Z" fill="#E2483D"/>
      <path d="M364 120 L378 128 L396 148 L384 160 L376 152 V238 H360 V140Z" fill="#C23A30"/>
      <path d="M340 120 Q352 136 364 120" stroke="#F7F8FA" stroke-width="4" fill="none"/>
      <path d="M309 149 L319 158 M395 149 L385 158" stroke="#F7F8FA" stroke-width="4"/>
      <text x="352" y="214" text-anchor="middle" font-family="Outfit, Fredoka, sans-serif" font-weight="600" font-size="44" fill="#F7F8FA">7</text>
    </g>`, 352, 184);
  const wScore = U.center(`<g>
      <rect x="462" y="108" width="180" height="92" rx="10" fill="#2A2F3A"/><rect x="470" y="116" width="164" height="76" rx="6" fill="#1C2029"/>
      <text x="510" y="132" text-anchor="middle" font-family="Outfit, sans-serif" font-weight="600" font-size="11" fill="#C9CED8">HJEMME</text>
      <text x="594" y="132" text-anchor="middle" font-family="Outfit, sans-serif" font-weight="600" font-size="11" fill="#C9CED8">UDE</text>
      <text x="510" y="178" text-anchor="middle" font-family="Outfit, sans-serif" font-weight="600" font-size="42" fill="#F4C542">2</text>
      <text x="594" y="178" text-anchor="middle" font-family="Outfit, sans-serif" font-weight="600" font-size="42" fill="#F4C542">1</text>
      <circle cx="552" cy="152" r="3" fill="#E2483D"/><circle cx="552" cy="166" r="3" fill="#E2483D"/>
      <rect x="480" y="200" width="10" height="20" fill="#8C94A3"/><rect x="614" y="200" width="10" height="20" fill="#8C94A3"/>
    </g>`, 552, 164);
  const wHoop = U.center(`
      <rect x="1046" y="154" width="18" height="16" fill="#8C94A3"/>
      <rect x="994" y="74" width="122" height="84" rx="6" fill="#F7F8FA"/><rect x="994" y="150" width="122" height="8" rx="4" fill="#DDE2EA"/>
      <rect x="1032" y="104" width="46" height="34" fill="none" stroke="#E2483D" stroke-width="4"/>
      <path d="M1028 172 L1036 210 M1040 175 L1044 212 M1055 176 V214 M1070 175 L1066 212 M1082 172 L1074 210 M1032 190 H1078 M1036 204 H1074" stroke="#F7F8FA" stroke-width="2.5"/>
      <ellipse cx="1055" cy="172" rx="28" ry="7" fill="none" stroke="#FF7A2F" stroke-width="5"/>
    `, 1055, 144);

  const room = `
    <rect x="200" y="0" width="1000" height="292" fill="url(#sp-stripes)"/>
    <rect x="200" y="300" width="1000" height="180" fill="#23395B"/>
    <rect x="200" y="286" width="1000" height="12" fill="#E2483D"/><rect x="200" y="298" width="1000" height="5" fill="#F7F8FA"/>
    <polygon points="0,0 200,0 200,290 0,386" fill="#CFDAE4"/>
    <polygon points="0,400 200,300 200,480 0,640" fill="#1D3050"/>
    <polygon points="0,381 200,286 200,298 0,397" fill="#C23A30"/><polygon points="0,397 200,298 200,303 0,404" fill="#E6EAF0"/>
    <rect x="200" y="0" width="40" height="462" fill="url(#vr-corner)"/>
    <polygon points="0,640 200,480 1200,480 1200,800 0,800" fill="#E3B072"/>
    <g clip-path="url(#vr-floor)">
      ${U.floor({ bands: [480, 494, 510, 528, 550, 576, 606, 642, 684, 734, 800], colors: ['#E6B677', '#DFAD6C'], seam: '#C9955A', seamW: 2, gap: [220, 300], grain: '#D4A060', seed: 4 })}
      <path d="M150 506 H1200" stroke="#F7F8FA" stroke-width="5" opacity=".9"/>
      <path d="M60 800 Q620 560 1200 790" stroke="#F7F8FA" stroke-width="7" fill="none" opacity=".9"/>
      <ellipse cx="900" cy="560" rx="150" ry="30" fill="#E2483D" opacity=".18"/><ellipse cx="900" cy="560" rx="150" ry="30" fill="none" stroke="#F7F8FA" stroke-width="5" opacity=".9"/>
    </g>
    <rect x="0" y="480" width="1200" height="46" fill="url(#vr-floorAO)" clip-path="url(#vr-floor)"/>
    <polygon points="0,640 200,480 200,462 0,616" fill="#1A2B47"/><rect x="200" y="462" width="1000" height="18" fill="#1A2B47"/>
    <polygon class="dayOnly" points="728,486 902,486 1000,640 772,640" fill="#FFFFFF" opacity=".2"/>

    <!-- vimpler -->
    <path d="M225 34 Q455 100 690 40" stroke="#8C94A3" stroke-width="1.6" fill="none"/>
    ${flags}

    <!-- vindue med stadion -->
    <g class="win">
      <rect x="715" y="60" width="200" height="240" rx="6" fill="#F7F8FA"/>
      <rect x="728" y="74" width="174" height="212" rx="2" fill="url(#sp-sky)"/>
      <g class="nightOnly"><rect x="728" y="74" width="174" height="212" rx="2" fill="url(#sp-skyNight)"/>
        <g fill="#F7F8FA"><circle cx="750" cy="120" r="1.5"/><circle cx="800" cy="110" r="1.2"/><circle cx="862" cy="128" r="1.6"/><circle cx="830" cy="150" r="1.2"/></g></g>
      <g clip-path="url(#sp-glass)">
        <g class="dayOnly"><circle cx="772" cy="132" r="14" fill="#FFF1A8"/><g fill="#FFFFFF"><circle cx="840" cy="140" r="10"/><circle cx="852" cy="134" r="12"/><circle cx="866" cy="142" r="9"/><rect x="832" y="140" width="40" height="10" rx="5"/></g></g>
        <rect x="728" y="190" width="174" height="22" fill="#2E3A55"/>${crowd}
        <rect x="728" y="212" width="174" height="74" fill="#4BAE5A"/>
        <path d="M752 212 V286 M800 212 V286 M848 212 V286 M896 212 V286" stroke="#55BA63" stroke-width="24"/>
        <path d="M728 236 H902" stroke="#F7F8FA" stroke-width="2.5"/>
        <rect x="805" y="222" width="28" height="14" fill="none" stroke="#F7F8FA" stroke-width="2.5"/>
        <path d="M742 214 V118 M888 214 V118" stroke="#8C94A3" stroke-width="4"/>
        <rect x="730" y="106" width="24" height="14" rx="2" fill="#C9CED8"/><rect x="876" y="106" width="24" height="14" rx="2" fill="#C9CED8"/>
        <g class="nightOnly">
          <rect x="730" y="106" width="24" height="14" rx="2" fill="#FFF7D6"/><rect x="876" y="106" width="24" height="14" rx="2" fill="#FFF7D6"/>
          <path d="M730 120 L754 120 L830 286 L740 286Z M876 120 L900 120 L890 286 L800 286Z" fill="url(#sp-beam)" opacity=".7"/>
          <rect x="728" y="212" width="174" height="74" fill="#E8FFD6" opacity=".18"/>
        </g>
      </g>
      <rect x="813" y="74" width="4" height="212" fill="#F7F8FA"/>
      <rect x="728" y="74" width="174" height="26" fill="#E2483D"/><rect x="728" y="90" width="174" height="4" fill="#F7F8FA"/><rect x="726" y="98" width="178" height="6" rx="3" fill="#C23A30"/>
      <path d="M880 104 V132" stroke="#C23A30" stroke-width="2"/><circle cx="880" cy="135" r="4" fill="#F4C542"/>
      <rect x="702" y="292" width="226" height="14" rx="3" fill="#F7F8FA"/><rect x="706" y="304" width="218" height="5" rx="2" fill="#C9D2DC"/>
      ${ball(744, 282, 10)}
    </g>

    `;

  const bgGlows = `
    <circle class="nightGlow" cx="742" cy="113" r="30" fill="url(#vr-white)"/><circle class="nightGlow" cx="888" cy="113" r="30" fill="url(#vr-white)"/>
    <circle class="nightGlow" cx="815" cy="240" r="110" fill="url(#vr-white)" opacity=".5"/>`;

  const css = `
  .it-sp-locker .sp-door{transform-origin:-52px 0px;transition:transform .45s cubic-bezier(.3,1.4,.5,1)}
  .it-sp-locker.on .sp-door{transform:scaleX(-.3)}
  .it-sp-goal .sp-net{transform-box:fill-box;transform-origin:50% 50%}`;

  /* ---------- ting ---------- */
  const fieldLinesSide = `<path d="M50 -130 V-62" stroke="#F7F8FA" stroke-width="3"/><ellipse cx="50" cy="-96" rx="22" ry="16" fill="none" stroke="#F7F8FA" stroke-width="3"/><rect x="-36" y="-126" width="186" height="62" rx="2" fill="none" stroke="#F7F8FA" stroke-width="3"/>`;
  const bedSide = `
    <rect x="-176" y="-30" width="18" height="30" rx="4" fill="#C23A30"/><rect x="156" y="-30" width="18" height="30" rx="4" fill="#C23A30"/>
    <path d="M-208 0 V-200 Q-208 -232 -176 -232 Q-144 -232 -144 -200 V0Z" fill="#E2483D"/>
    <path d="M-162 -230 Q-144 -224 -144 -200 V0 H-158Z" fill="#C23A30"/>
    <rect x="-208" y="-150" width="64" height="10" fill="#F7F8FA"/>
    ${ball(-176, -192, 16)}
    <path d="M150 0 V-120 Q150 -146 172 -146 Q194 -146 194 -120 V0Z" fill="#E2483D"/><path d="M180 -144 Q194 -138 194 -120 V0 H180Z" fill="#C23A30"/>
    <rect x="150" y="-100" width="44" height="8" fill="#F7F8FA"/>
    <rect x="-150" y="-88" width="304" height="48" rx="10" fill="#E2483D"/><rect x="-150" y="-70" width="304" height="8" fill="#F7F8FA"/><rect x="-150" y="-52" width="304" height="12" rx="6" fill="#C23A30"/>
    <rect x="-146" y="-122" width="296" height="40" rx="14" fill="#F7F8FA"/><rect x="-146" y="-100" width="296" height="18" rx="8" fill="#E2E6EC"/>
    <path d="M-140 -122 Q-146 -160 -112 -162 L-78 -160 Q-62 -158 -66 -132 Q-70 -116 -86 -118 L-128 -118 Q-138 -118 -140 -122Z" fill="#F7F8FA"/>
    <path d="M-138 -120 Q-110 -128 -67 -126 Q-70 -118 -86 -118 L-128 -118Z" fill="#DDE2EA"/>
    <path d="${pent(-102, -142, 8)}" fill="#2A2F3A"/><circle cx="-124" cy="-134" r="3" fill="#2A2F3A"/><circle cx="-82" cy="-150" r="3" fill="#2A2F3A"/>
    <path d="M-58 -132 Q40 -144 154 -132 Q162 -130 162 -120 L164 -56 Q143 -48 122 -56 Q101 -48 80 -56 Q59 -48 38 -56 Q17 -48 -4 -56 Q-25 -48 -46 -58 Q-56 -62 -60 -70Z" fill="#4BAE5A"/>
    <path d="M-30 -136 V-54 M30 -138 V-52 M90 -138 V-52 M150 -134 V-56" stroke="#55BA63" stroke-width="22"/>
    <path d="M-59 -92 Q50 -84 163 -92 L164 -56 Q143 -48 122 -56 Q101 -48 80 -56 Q59 -48 38 -56 Q17 -48 -4 -56 Q-25 -48 -46 -58 Q-56 -62 -60 -70Z" fill="#3C9449" opacity=".55"/>
    ${fieldLinesSide}
    <path d="M-58 -132 Q-68 -100 -60 -70 Q-48 -64 -40 -68 Q-46 -100 -40 -134Z" fill="#F7F8FA"/>`;

  const bedFront = `
    <path d="M-110 -150 V-262 Q-110 -296 -76 -296 H76 Q110 -296 110 -262 V-150Z" fill="#E2483D"/>
    <path d="M70 -296 H76 Q110 -296 110 -262 V-150 H84 Q96 -240 70 -296Z" fill="#C23A30"/>
    <rect x="-110" y="-224" width="220" height="12" fill="#F7F8FA"/>
    ${ball(0, -262, 22)}
    <path d="M-98 -150 H98 L116 -84 H-116Z" fill="#F7F8FA"/>
    <rect x="-106" y="-108" width="212" height="24" rx="6" fill="#E2E6EC"/>
    <rect x="-118" y="-84" width="236" height="58" rx="8" fill="#E2483D"/><rect x="-118" y="-64" width="236" height="8" fill="#F7F8FA"/><rect x="-118" y="-38" width="236" height="12" rx="6" fill="#C23A30"/>
    <rect x="-108" y="-28" width="20" height="28" rx="4" fill="#C23A30"/><rect x="88" y="-28" width="20" height="28" rx="4" fill="#C23A30"/>
    <path d="M-84 -150 Q-88 -180 -60 -180 H-16 Q-6 -178 -8 -160 Q-10 -146 -22 -146 H-72 Q-82 -146 -84 -150Z M84 -150 Q88 -180 60 -180 H16 Q6 -178 8 -160 Q10 -146 22 -146 H72 Q82 -146 84 -150Z" fill="#F7F8FA"/>
    <path d="${pent(-46, -164, 8)} ${pent(46, -164, 8)}" fill="#2A2F3A"/>
    <path d="M-94 -142 H94 L110 -96 Q112 -88 106 -86 H-106 Q-112 -88 -110 -96Z" fill="#4BAE5A"/>
    <path d="M-50 -142 L-58 -86 M0 -142 V-86 M50 -142 L58 -86" stroke="#55BA63" stroke-width="20"/>
    <path d="M-86 -136 H86 L100 -94 H-100Z" fill="none" stroke="#F7F8FA" stroke-width="3"/>
    <path d="M-93 -115 H93" stroke="#F7F8FA" stroke-width="3"/><ellipse cx="0" cy="-115" rx="24" ry="8" fill="none" stroke="#F7F8FA" stroke-width="3"/>
    <path d="M-110 -92 H110 L112 -50 Q84 -43 56 -50 Q28 -43 0 -50 Q-28 -43 -56 -50 Q-84 -43 -112 -50Z" fill="#3C9449"/>
    <path d="M-60 -90 V-48 M0 -90 V-48 M60 -90 V-48" stroke="#44A152" stroke-width="22"/>`;

  /* mål set forfra (standard) og fra siden */
  let netF = '';
  for (let x = -90; x <= 90; x += 15) netF += `M${x} -110 V-4 `;
  for (let y = -98; y <= -8; y += 15) netF += `M-90 ${y} H90 `;
  for (let k = 0; k <= 6; k++) { const yf = -128 + k * 21, yb = -110 + k * 17.6; netF += `M-108 ${yf} L-90 ${yb.toFixed(1)} M108 ${yf} L90 ${yb.toFixed(1)} `; }
  const goalSide = `
    <g class="sp-net">
      <path d="M-108 -128 H108 L90 -110 V-4 H-90 V-110Z M-108 -128 L-90 -110 V-4 L-108 0Z M108 -128 L90 -110 V-4 L108 0Z" fill="#FFFFFF" opacity=".3"/>
      <path d="${netF}" stroke="#DDE2EA" stroke-width="1.6" fill="none"/>
      <path d="M-108 -128 L-90 -110 V-4 M108 -128 L90 -110 V-4 M-90 -110 H90" stroke="#C9CED8" stroke-width="4" fill="none"/>
    </g>
    <path d="M-108 0 L-90 -4 H90 L108 0" stroke="#C9CED8" stroke-width="4" fill="none"/>
    <rect x="-116" y="-134" width="11" height="134" rx="3" fill="#F7F8FA"/><rect x="105" y="-134" width="11" height="134" rx="3" fill="#F7F8FA"/>
    <rect x="111" y="-134" width="5" height="134" rx="2" fill="#DDE2EA"/>
    <rect x="-116" y="-140" width="232" height="11" rx="4" fill="#F7F8FA"/><rect x="-116" y="-133" width="232" height="4" rx="2" fill="#DDE2EA"/>`;
  let netS = '';
  for (let k = 1; k < 7; k++) { const x = 50 - k * 14; netS += `M${x} ${(-132 + k * 2.9).toFixed(1)} L${(x - k * 1.4).toFixed(1)} -2 `; }
  for (let k = 1; k < 8; k++) { const y = -132 + k * 16; netS += `M50 ${y} L${(-40 - k * 1.3).toFixed(1)} ${(-112 + k * 14).toFixed(1)} `; }
  const goalFront = `
    <g class="sp-net">
      <path d="M50 -132 L-40 -112 L-52 -2 L50 0Z" fill="#FFFFFF" opacity=".3"/>
      <path d="${netS}" stroke="#DDE2EA" stroke-width="1.6" fill="none"/>
      <path d="M50 -132 L-40 -112 L-52 -2" stroke="#C9CED8" stroke-width="4" fill="none" stroke-linejoin="round"/>
    </g>
    <path d="M-52 -2 H50" stroke="#C9CED8" stroke-width="4"/>
    <rect x="44" y="-138" width="12" height="138" rx="3" fill="#F7F8FA"/><rect x="51" y="-138" width="5" height="138" rx="2" fill="#DDE2EA"/>
    <circle cx="50" cy="-136" r="8" fill="#F7F8FA"/>`;

  function hoopShot(it, api) {
    const b = api.spawn('g', {}); b.innerHTML = basket(0, 0, 15); const x = it.x, y = it.y;
    api.fly(b, [{ transform: `translate(${x - 55}px,${y - 114}px) rotate(0deg)` }, { transform: `translate(${x - 15}px,${y - 24}px) rotate(160deg)`, offset: .45 }, { transform: `translate(${x}px,${y + 28}px) rotate(260deg) scale(.9)`, offset: .65 }, { transform: `translate(${x}px,${y + 146}px) rotate(320deg) scale(.9)`, opacity: 0 }], 1000);
    setTimeout(() => { api.tune([659, 784, 1047]); api.floatUp(it, ['2!'], 0, '#E2483D'); }, 620);
  }
  function shoot(it, api) {
    const s = api.scaleAt(it.y), tx = it.x, ty = it.y - 62 * s, sx = it.x - (it.flip ? -1 : 1) * 230 * s, sy = it.y + 30;
    const b = api.spawn('g', {}); b.innerHTML = ball(0, 0, 13 * s);
    b.style.transform = `translate(${sx}px,${sy}px)`;
    api.fly(b, [{ transform: `translate(${sx}px,${sy}px) rotate(0deg)` }, { transform: `translate(${(sx + tx) / 2}px,${ty - 90 * s}px) rotate(200deg) scale(.9)`, offset: .5 }, { transform: `translate(${tx}px,${ty}px) rotate(400deg) scale(.7)`, opacity: 1, offset: .85 }, { transform: `translate(${tx}px,${ty + 8}px) rotate(420deg) scale(.68)`, opacity: 0 }], 900);
    api.sound(300, .12, 'up');
    setTimeout(() => {
      it.el.querySelectorAll('.sp-net').forEach(n => api.anim(n, [{ transform: 'scale(1)' }, { transform: 'scale(1.06,1.08)' }, { transform: 'scale(1)' }], { duration: 420, easing: 'ease-out' }));
      api.floatUp(it, ['MÅL!'], 170, '#E2483D'); api.tune([523, 659, 784, 1047]);
    }, 780);
  }

  const locker = `
    <rect x="-52" y="-10" width="12" height="10" rx="2" fill="#2A2F3A"/><rect x="40" y="-10" width="12" height="10" rx="2" fill="#2A2F3A"/>
    <rect x="-56" y="-234" width="112" height="226" rx="6" fill="#3B6FD8"/>
    <rect x="-60" y="-242" width="120" height="12" rx="4" fill="#2F5BB8"/>
    ${basket(22, -256, 15)}
    <rect x="-50" y="-226" width="48" height="212" rx="3" fill="#1F3A6E"/>
    <path d="M-46 -206 H-6" stroke="#8C94A3" stroke-width="3"/>
    <path d="M-36 -204 L-30 -208 Q-26 -200 -22 -208 L-16 -204 L-10 -196 L-16 -192 V-160 H-36 V-192 L-42 -196Z" fill="#E2483D"/>
    <rect x="-48" y="-120" width="44" height="4" fill="#2F5BB8"/>${ball(-26, -134, 13, false)}
    <path d="M-46 -18 Q-47 -30 -36 -30 H-30 Q-24 -30 -24 -22 V-18Z M-22 -18 Q-23 -30 -12 -30 H-6 Q0 -30 0 -22 V-18Z" fill="#F7F8FA"/>
    <g class="sp-door">
      <rect x="-52" y="-228" width="50" height="216" rx="4" fill="#4A7FE6"/>
      <path d="M-44 -210 H-10 M-44 -202 H-10 M-44 -194 H-10 M-44 -186 H-10" stroke="#2F5BB8" stroke-width="3" stroke-linecap="round"/>
      <rect x="-40" y="-168" width="24" height="16" rx="2" fill="#F7F8FA"/><text class="noflip" x="-28" y="-155" text-anchor="middle" font-family="Outfit, sans-serif" font-weight="600" font-size="13" fill="#23395B">7</text>
      <rect x="-12" y="-132" width="5" height="24" rx="2.5" fill="#C9CED8"/>
    </g>
    <rect x="2" y="-228" width="50" height="216" rx="4" fill="#4A7FE6"/><rect x="38" y="-228" width="14" height="216" rx="4" fill="#3B6FD8"/>
    <path d="M10 -210 H44 M10 -202 H44 M10 -194 H44 M10 -186 H44" stroke="#2F5BB8" stroke-width="3" stroke-linecap="round"/>
    <rect x="14" y="-168" width="24" height="16" rx="2" fill="#F7F8FA"/><text class="noflip" x="26" y="-155" text-anchor="middle" font-family="Outfit, sans-serif" font-weight="600" font-size="13" fill="#23395B">10</text>
    <rect x="7" y="-132" width="5" height="24" rx="2.5" fill="#C9CED8"/>
    <path d="M26 -96 L29 -88 L37 -88 L31 -83 L33 -75 L26 -80 L19 -75 L21 -83 L15 -88 L23 -88Z" fill="#F4C542"/>`;

  const balls = `
    <circle cx="-36" cy="-7" r="7" fill="#2A2F3A"/><circle cx="36" cy="-7" r="7" fill="#2A2F3A"/>
    <path d="M-36 -10 L-42 -48 M36 -10 L42 -48" stroke="#8C94A3" stroke-width="4" stroke-linecap="round"/>
    <g class="sp-b">${basket(-20, -82, 22)}</g>
    <g class="sp-b">${ball(20, -76, 20)}</g>
    <g class="sp-b"><circle cx="-2" cy="-108" r="17" fill="#F7F8FA"/><path d="M-2 -125 Q-12 -108 -2 -91 M-19 -108 Q-2 -100 15 -108" stroke="#3B6FD8" stroke-width="5" fill="none"/><path d="M8 -122 Q0 -104 13 -98" stroke="#F4C542" stroke-width="5" fill="none"/></g>
    <g class="sp-b"><circle cx="32" cy="-104" r="9" fill="#D6EB4A"/><path d="M24 -110 Q32 -104 24 -98 M40 -110 Q32 -104 40 -98" stroke="#F7F8FA" stroke-width="2" fill="none"/></g>
    <rect x="-48" y="-88" width="96" height="42" rx="4" fill="#8C94A3" opacity=".22"/>
    <path d="M-48 -88 H48 V-46 H-48Z M-34 -88 V-46 M-18 -88 V-46 M-2 -88 V-46 M14 -88 V-46 M30 -88 V-46 M-48 -67 H48" stroke="#8C94A3" stroke-width="3.5" fill="none" stroke-linejoin="round"/>`;
  function bounce(it, api) {
    it.el.querySelectorAll('.sp-b').forEach((b, i) => api.anim(b, [{ transform: 'translateY(0)' }, { transform: 'translateY(-28px)', easing: 'ease-in' }, { transform: 'translateY(0)' }, { transform: 'translateY(-8px)', easing: 'ease-in' }, { transform: 'translateY(0)' }], { duration: 650, delay: i * 90, easing: 'ease-out' }));
    api.tune([392, 523, 659]);
  }

  const beanbag = `
    <path d="M-84 0 C-96 -50 -70 -118 0 -120 C70 -118 96 -50 84 0Z" fill="#F7F8FA"/>
    <path d="M30 -114 C76 -100 96 -50 84 0 H30 C66 -30 64 -80 30 -114Z" fill="#DDE2EA"/>
    <path d="M-6 -62 L-40 -40 M-6 -62 L-38 -96 M-6 -62 L30 -92 M-6 -62 L44 -30 M-6 -62 L4 -12" stroke="#C9CED8" stroke-width="3"/>
    <path d="${pent(-6, -62, 20)}" fill="#2A2F3A"/>
    <path d="${pent(-56, -36, 14, -70)}" fill="#2A2F3A"/><path d="${pent(44, -86, 12, -110)}" fill="#2A2F3A"/><path d="${pent(50, -26, 14, -100)}" fill="#2A2F3A"/>
    <path d="${pent(-42, -98, 12, -80)}" fill="#2A2F3A"/><path d="M-10 0 L-4 -14 L10 -14 L16 0Z" fill="#2A2F3A"/>
    <path d="M-50 -96 C-30 -112 10 -116 30 -108 C10 -100 -24 -94 -50 -96Z" fill="#FFFFFF"/>`;

  let rugS = '', rugF = '';
  for (let x = -180; x <= 180; x += 60) rugS += `<rect x="${x}" y="-60" width="30" height="120" fill="#55BA63"/>`;
  for (let y = -96; y <= 96; y += 48) rugF += `<rect x="-140" y="${y}" width="280" height="24" fill="#55BA63"/>`;
  const rugSide = `
    <path d="M-180 -50 H180 Q188 -50 190 -44 L210 42 Q212 50 204 50 H-204 Q-212 50 -210 42 L-190 -44 Q-188 -50 -180 -50Z" fill="#4BAE5A"/>
    <g clip-path="url(#sp-rugClip)">${rugS}</g>
    <g stroke="#F7F8FA" stroke-width="3" fill="none">
      <path d="M-172 -40 H172 L190 38 H-190Z"/><path d="M0 -40 V38"/><ellipse cx="0" cy="0" rx="34" ry="14"/>
      <path d="M-176 -18 H-136 L-132 18 H-182 M176 -18 H136 L132 18 H182"/>
    </g>
    <path d="M-210 42 Q-212 50 -204 50 H204 Q212 50 210 42 L208 36 H-208Z" fill="#3C9449"/>`;
  const rugFront = `
    <path d="M-100 -96 H100 Q108 -96 110 -90 L126 88 Q127 96 119 96 H-119 Q-127 96 -126 88 L-110 -90 Q-108 -96 -100 -96Z" fill="#4BAE5A"/>
    <g clip-path="url(#sp-rugClip2)">${rugF}</g>
    <g stroke="#F7F8FA" stroke-width="3" fill="none">
      <path d="M-94 -86 H94 L110 84 H-110Z"/><path d="M-102 0 H102"/><ellipse cx="0" cy="0" rx="30" ry="12"/>
      <path d="M-36 -86 V-60 H36 V-86 M-40 84 V58 H40 V84"/>
    </g>
    <path d="M-126 88 Q-127 96 -119 96 H119 Q127 96 126 88 L125 82 H-125Z" fill="#3C9449"/>`;

  const fox = `
    <g class="tail">
      <path d="M22 -16 C72 -8 100 -52 86 -96 C79 -116 58 -120 52 -102 C66 -72 52 -40 16 -40Z" fill="#F28C38"/>
      <path d="M22 -16 C72 -8 100 -52 86 -96 C92 -60 72 -26 30 -26Z" fill="#DE7429"/>
      <path d="M86 -96 C79 -116 58 -120 52 -102 C56 -94 60 -88 60 -80 C72 -82 81 -87 86 -96Z" fill="#FFF1DC"/>
    </g>
    <g class="breathe">
      <path d="M-44 -10 C-52 -52 -40 -96 0 -100 C40 -96 52 -52 44 -10Z" fill="#E2483D"/>
      <path d="M18 -96 C40 -86 52 -52 44 -10 H24 C32 -38 32 -70 18 -96Z" fill="#C23A30"/>
      <path d="M-14 -98 L0 -82 L14 -98" stroke="#F7F8FA" stroke-width="5" fill="none" stroke-linejoin="round"/>
      <text class="noflip" x="0" y="-38" text-anchor="middle" font-family="Outfit, Fredoka, sans-serif" font-weight="600" font-size="30" fill="#F7F8FA">7</text>
      <path d="M-44 -26 C-50 -12 -40 -4 -22 -6 L-2 -10 V-24Z M44 -26 C50 -12 40 -4 22 -6 L2 -10 V-24Z" fill="#23395B"/>
      <rect x="-34" y="-18" width="22" height="12" rx="3" fill="#F7F8FA"/><rect x="-34" y="-14" width="22" height="3" fill="#E2483D"/>
      <rect x="12" y="-18" width="22" height="12" rx="3" fill="#E6EAF0"/><rect x="12" y="-14" width="22" height="3" fill="#C23A30"/>
      <path d="M-50 0 Q-52 -14 -36 -14 L-14 -14 Q-6 -14 -6 -6 V0Z" fill="#2A2F3A"/><rect x="-52" y="-4" width="48" height="5" rx="2.5" fill="#F7F8FA"/>
      <path d="M50 0 Q52 -14 36 -14 L14 -14 Q6 -14 6 -6 V0Z" fill="#1F232C"/><rect x="4" y="-4" width="48" height="5" rx="2.5" fill="#E6EAF0"/>
      <rect x="-46" y="-50" width="18" height="10" rx="5" fill="#F7F8FA"/><rect x="28" y="-50" width="18" height="10" rx="5" fill="#E6EAF0"/>
      <ellipse cx="-36" cy="-34" rx="9" ry="7.5" fill="#F28C38"/><ellipse cx="36" cy="-34" rx="9" ry="7.5" fill="#DE7429"/>
    </g>
    <g class="head">
      <path d="M-46 -140 L-58 -206 Q-59 -216 -50 -211 L-12 -168Z" fill="#F28C38"/><path d="M-43 -150 L-51 -198 L-22 -168Z" fill="#FFB0C4"/>
      <path d="M-58 -206 Q-59 -216 -50 -211 L-41 -200 Q-50 -196 -56 -192Z" fill="#4A3446"/>
      <path d="M46 -140 L58 -206 Q59 -216 50 -211 L12 -168Z" fill="#DE7429"/><path d="M43 -150 L51 -198 L22 -168Z" fill="#FFB0C4"/>
      <path d="M58 -206 Q59 -216 50 -211 L41 -200 Q50 -196 56 -192Z" fill="#4A3446"/>
      <path d="M-62 -122 C-64 -160 -36 -177 0 -177 C36 -177 64 -160 62 -122 C60 -96 34 -84 0 -84 C-34 -84 -60 -96 -62 -122Z" fill="#F28C38"/>
      <path d="M30 -172 C52 -164 64 -146 62 -122 C61 -108 54 -98 44 -92 C54 -112 52 -150 30 -172Z" fill="#DE7429"/>
      <path d="M-60 -116 L-76 -102 L-54 -96Z" fill="#F28C38"/><path d="M60 -116 L76 -102 L54 -96Z" fill="#DE7429"/>
      <path d="M-62 -122 C-46 -108 -22 -110 0 -121 C22 -110 46 -108 62 -122 C60 -96 34 -84 0 -84 C-34 -84 -60 -96 -62 -122Z" fill="#FFF1DC"/>
      <path d="M-61 -150 Q0 -174 61 -150" stroke="#F7F8FA" stroke-width="11" fill="none" stroke-linecap="round"/>
      <path d="M-58 -150 Q0 -172 58 -150" stroke="#E2483D" stroke-width="3" fill="none"/>
      <g class="eyes">
        <g class="eye"><ellipse cx="-24" cy="-129" rx="8" ry="10.5" fill="#2B2340"/><circle cx="-21" cy="-133" r="3.2" fill="#FFFFFF"/></g>
        <g class="eye"><ellipse cx="24" cy="-129" rx="8" ry="10.5" fill="#2B2340"/><circle cx="27" cy="-133" r="3.2" fill="#FFFFFF"/></g>
      </g>
      <ellipse cx="-41" cy="-108" rx="10" ry="6" fill="#FF9EC4" opacity=".7"/><ellipse cx="41" cy="-108" rx="10" ry="6" fill="#FF9EC4" opacity=".7"/>
      <path d="M-9 -115 Q0 -121 9 -115 Q4 -105 0 -104 Q-4 -105 -9 -115Z" fill="#2B2340"/>
      <path d="M-10 -99 Q0 -90 10 -99" stroke="#2B2340" stroke-width="3" fill="#C2405A" stroke-linecap="round"/>
    </g>`;

  Vaerelse.registerTheme({
    id: 'sport', name: 'Sport', price: 200, desc: 'Banegulv, mål, basketkurv og udsigt til stadion.',
    colors: ['#23395B', '#E2483D', '#4BAE5A', '#F4C542'], night: { color: '#1A2550', opacity: .66 }, wallBlock: [[700, 56, 932, 312], [220, 28, 695, 138]],
    defs, room, bgGlows, css,
    items: [
      { id: 'sp-rug', name: 'Fodboldbane-tæppe', cat: 'Tæpper', price: 35, flat: true, flip: false, w: 210, wFront: 130, start: [640, 690], side: rugSide, front: rugFront, tap: [{ kind: 'boing', k: .4 }] },
      { id: 'sp-bed', name: 'Fodboldseng', cat: 'Senge', price: 70, w: 210, wFront: 120, shadow: [210, 16], shadowFront: 124, start: [400, 615], side: bedSide, front: bedFront, tap: [{ kind: 'boing', k: .6 }, { kind: 'float', chars: ['z', 'z', 'z'], h: 160, color: '#3C9449' }] },
      { id: 'sp-balls', name: 'Boldkurv', cat: 'Legetøj', price: 40, w: 54, shadow: [50, 9], start: [665, 548], side: balls, tap: [{ kind: 'custom', fn: bounce }] },
      { id: 'sp-goal', name: 'Fodboldmål', cat: 'Legetøj', price: 60, w: 120, wFront: 60, shadow: [118, 10], shadowFront: 60, start: [935, 588], side: goalSide, front: goalFront, tap: [{ kind: 'custom', fn: shoot }] },
      { id: 'sp-locker', name: 'Omklædningsskab', cat: 'Opbevaring', price: 55, w: 62, shadow: [64, 10], start: [1125, 548], side: locker, tap: [{ kind: 'toggle', f: 300 }] },
      { id: 'sp-beanbag', name: 'Fodbold-sækkestol', cat: 'Stole', price: 40, flip: false, w: 88, shadow: [90, 13], start: [250, 725], side: beanbag, tap: [{ kind: 'squish' }] },
      { id: 'sp-hoop', name: 'Basketkurv', cat: 'Væg', price: 60, wall: true, w: 61, h: 70, start: [1055, 144], side: wHoop, tap: [{ kind: 'custom', fn: hoopShot }] },
      { id: 'sp-jersey', name: 'Trøje i ramme', cat: 'Væg', price: 40, wall: true, w: 64, h: 86, start: [352, 184], side: wJersey, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'sp-score', name: 'Resultattavle', cat: 'Væg', price: 45, wall: true, w: 90, h: 56, start: [552, 168], side: wScore, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'sp-trophies', name: 'Pokalhylde', cat: 'Væg', price: 50, wall: true, w: 78, h: 50, start: [78, 232], side: wTrophy, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'sp-fox', name: 'Sports-ræven', cat: 'Ræven', price: 0, fox: true, w: 70, shadow: [64, 12], shadowX: 4, start: [620, 700], side: fox, tap: [{ kind: 'jump', chars: ['★', '★'], color: '#F4C542', tune: [659, 784, 988] }] }
    ]
  });
})();
