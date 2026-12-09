/* Regneræven – Mit værelse: tema »Lyserød drøm« (girlie) */
(function () {
  const U = Vaerelse.util;
  const heart = (cx, cy, s) => `M${cx} ${cy + 10 * s} C${cx - 4 * s} ${cy + 7 * s} ${cx - 12 * s} ${cy + 1 * s} ${cx - 12 * s} ${cy - 5 * s} C${cx - 12 * s} ${cy - 11 * s} ${cx - 4 * s} ${cy - 12 * s} ${cx} ${cy - 6 * s} C${cx + 4 * s} ${cy - 12 * s} ${cx + 12 * s} ${cy - 11 * s} ${cx + 12 * s} ${cy - 5 * s} C${cx + 12 * s} ${cy + 1 * s} ${cx + 4 * s} ${cy + 7 * s} ${cx} ${cy + 10 * s}Z`;
  const scallop = (x0, x1, y, step, dep) => { let d = `M${x0} ${y}`; for (let x = x0; x < x1; x += step) d += ` Q${x + step / 2} ${y + dep} ${Math.min(x + step, x1)} ${y}`; return d; };

  const defs = `
    <pattern id="gl-hearts" width="64" height="64" patternUnits="userSpaceOnUse" x="200">
      <rect width="64" height="64" fill="#F9C9DA"/><path d="${heart(16, 18, .7)}" fill="#FBDAE6"/><circle cx="48" cy="48" r="3.5" fill="#FBDAE6"/>
    </pattern>
    <pattern id="gl-heartsSide" width="64" height="64" patternUnits="userSpaceOnUse" patternTransform="matrix(.62 -.5 0 1 0 0)">
      <rect width="64" height="64" fill="#F1B6CB"/><path d="${heart(16, 18, .7)}" fill="#F5C6D7"/><circle cx="48" cy="48" r="3.5" fill="#F5C6D7"/>
    </pattern>
    <pattern id="gl-bead" width="24" height="200" patternUnits="userSpaceOnUse" x="200"><rect width="24" height="200" fill="#FFF4F8"/><rect width="2.5" height="200" fill="#F4DCE6"/></pattern>
    <linearGradient id="gl-sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#BFE3FA"/><stop offset="1" stop-color="#FDF0F6"/></linearGradient>
    <linearGradient id="gl-skyNight" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2E2660"/><stop offset="1" stop-color="#7A5AA8"/></linearGradient>
    <clipPath id="gl-glass"><path d="M732 290 V150 A78 78 0 0 1 888 150 V290Z"/></clipPath>
    <clipPath id="gl-eggClip"><path d="M10 -248 C-52 -248 -62 -150 -52 -100 C-42 -62 62 -62 72 -100 C82 -150 72 -248 10 -248Z"/></clipPath>
    <clipPath id="gl-rugClip"><path d="M0 100 C-40 70 -170 10 -170 -50 C-170 -110 -90 -130 0 -80 C90 -130 170 -110 170 -50 C170 10 40 70 0 100Z" transform="scale(1 .45)"/></clipPath>`;

  const flowers = [[742, 270, '#FF8FB8'], [760, 280, '#C9A7E8'], [780, 266, '#FFE38A'], [806, 278, '#FF8FB8'], [830, 268, '#FFFFFF'], [852, 280, '#C9A7E8'], [872, 268, '#FF8FB8']]
    .map(([x, y, c]) => `<circle cx="${x}" cy="${y}" r="5" fill="${c}"/><circle cx="${x}" cy="${y}" r="2" fill="#FFD36B"/>`).join('');

  const curtainL = `
    <path d="M700 74 H760 C752 140 732 190 736 240 C740 280 756 310 760 330 Q752 336 744 330 Q736 338 728 330 Q720 338 712 330 Q704 338 698 330 C700 300 710 270 712 240 C714 190 702 140 700 74Z" fill="#F7A8C7"/>
    <path d="M736 74 H760 C752 140 732 190 736 240 C740 280 756 310 760 330 Q752 336 744 330 C742 300 728 270 728 240 C726 190 740 140 736 74Z" fill="#EE8FB4"/>
    <path d="M708 238 Q722 230 738 238 L740 248 Q722 254 706 248Z" fill="#FF5FA2"/>
    <path d="M722 243 L706 232 L708 254Z M722 243 L738 232 L736 254Z" fill="#FF5FA2"/><circle cx="722" cy="243" r="4" fill="#E54A8C"/>`;

  const room = `
    <rect x="200" y="0" width="1000" height="300" fill="url(#gl-hearts)"/>
    <rect x="200" y="300" width="1000" height="180" fill="url(#gl-bead)"/>
    <rect x="200" y="292" width="1000" height="10" fill="#F2A7C3"/><rect x="200" y="300" width="1000" height="3" fill="#E58FB0"/>
    <polygon points="0,0 200,0 200,300 0,400" fill="url(#gl-heartsSide)"/>
    <polygon points="0,400 200,300 200,480 0,640" fill="#F7E6EE"/>
    <polygon points="0,391 200,292 200,302 0,404" fill="#E99BBA"/>
    <rect x="200" y="0" width="40" height="460" fill="url(#vr-corner)"/>
    <polygon points="0,640 200,480 1200,480 1200,800 0,800" fill="#F3E3D6"/>
    <g clip-path="url(#vr-floor)">${U.floor({ bands: [480, 500, 524, 553, 588, 630, 680, 740, 800], colors: ['#F6E7DC', '#F0DED1'], seam: '#E3CABB', gap: [240, 300], grain: '#EBD5C7', seed: 13 })}</g>
    <rect x="0" y="480" width="1200" height="46" fill="url(#vr-floorAO)" clip-path="url(#vr-floor)" opacity=".7"/>
    <polygon points="0,640 200,480 200,460 0,612" fill="#FFFFFF"/><polygon points="0,640 200,480 200,475 0,633" fill="#F0DDE6"/>
    <rect x="200" y="460" width="1000" height="20" fill="#FFFFFF"/><rect x="200" y="476" width="1000" height="4" fill="#F0DDE6"/>
    <polygon class="dayOnly" points="734,486 886,486 980,640 770,640" fill="#FFFFFF" opacity=".28"/>

    <!-- buevindue -->
    <g class="win">
      <path d="M718 302 V150 A92 92 0 0 1 902 150 V302Z" fill="#FFFFFF"/>
      <path d="M732 290 V150 A78 78 0 0 1 888 150 V290Z" fill="url(#gl-sky)"/>
      <g clip-path="url(#gl-glass)">
        <g class="dayOnly">
          <g fill="none" stroke-width="10" opacity=".8"><circle cx="810" cy="296" r="104" stroke="#FF8FB8"/><circle cx="810" cy="296" r="94" stroke="#FFE38A"/><circle cx="810" cy="296" r="84" stroke="#A8E6CF"/><circle cx="810" cy="296" r="74" stroke="#C9A7E8"/></g>
          <g fill="#FFFFFF"><circle cx="760" cy="120" r="12"/><circle cx="774" cy="112" r="15"/><circle cx="790" cy="122" r="11"/><rect x="750" y="120" width="50" height="12" rx="6"/></g>
          <g fill="#FFFFFF"><circle cx="852" cy="150" r="10"/><circle cx="864" cy="144" r="12"/><circle cx="876" cy="152" r="9"/><rect x="844" y="150" width="40" height="10" rx="5"/></g>
          <path d="M838 200 q-8 -10 0 -12 q4 2 2 8 q4 -6 8 -4 q4 6 -10 8Z" fill="#FF5FA2"/>
        </g>
        <g class="nightOnly">
          <rect x="720" y="60" width="180" height="240" fill="url(#gl-skyNight)"/>
          <circle cx="842" cy="128" r="20" fill="#FFF4C4"/><circle cx="852" cy="120" r="17" fill="#3A2F70"/>
          <g fill="#FFF4C4"><circle cx="760" cy="110" r="1.8"/><circle cx="790" cy="150" r="1.4"/><circle cx="870" cy="190" r="1.6"/><circle cx="752" cy="190" r="1.4"/><circle cx="808" cy="96" r="1.6"/></g>
          <path d="${heart(776, 160, .9)}" fill="#F7A8C7" opacity=".6"/>
        </g>
        <path d="M732 250 Q790 236 840 248 Q870 240 888 246 V290 H732Z" fill="#9ED8A0"/>
        ${flowers}
      </g>
      <rect x="808" y="66" width="4" height="224" fill="#FFFFFF"/><rect x="732" y="180" width="156" height="4" fill="#FFFFFF"/>
      <rect x="708" y="296" width="204" height="14" rx="4" fill="#FFFFFF"/><rect x="712" y="308" width="196" height="5" rx="2" fill="#F0DDE6"/>
      ${curtainL}
      <g transform="translate(1620 0) scale(-1 1)">${curtainL}</g>
      <path d="${scallop(696, 924, 60, 38, 34)} V52 H696Z" fill="#F7A8C7"/>
      <path d="${scallop(696, 924, 60, 38, 34)}" stroke="#FFFFFF" stroke-width="4" fill="none"/>
      <rect x="690" y="44" width="240" height="12" rx="6" fill="#F2C76B"/>
    </g>`;

  const css = `
  .it-gl-vanity .gl-bulb{fill:#FFF3C8;transition:fill .2s}.it-gl-vanity.on .gl-bulb{fill:#FFFFFF}
  .it-gl-lamp .gl-lbulb{fill:#F2D9A0;transition:fill .2s}.it-gl-lamp.on .gl-lbulb{fill:#FFFBE6}
  .it-gl-neon .gl-tube{stroke:#E9A7C4;transition:stroke .2s}.it-gl-neon.on .gl-tube{stroke:#FF5FA2}
  .it-gl-egg .gl-swing{transform-origin:10px -262px}
  .it-gl-rack .gl-clothes{transform-origin:0px -190px}
  .it-gl-dream .gl-feathers{transform-origin:0px 10px}
  .vr .gl-twinkle{animation:gl-tw 2.4s ease-in-out infinite alternate}
  @keyframes gl-tw{from{opacity:.55}to{opacity:1}}`;

  /* ---------- himmelseng ---------- */
  const dots = (pts, r = 4, c = '#FFFFFF') => pts.map(([x, y]) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"/>`).join('');
  const fairy = pts => pts.map(([x, y], i) => `<circle class="gl-twinkle" style="animation-delay:${-i * .37}s" cx="${x}" cy="${y}" r="3" fill="#FFF3B0"/>`).join('');
  const bedSide = `
    <path d="M-196 -318 Q-250 -250 -240 -120 L-150 -120 Q-176 -250 -186 -318Z" fill="#F9D3E3" opacity=".9"/>
    ${fairy([[-206, -300], [-222, -270], [-232, -236], [-238, -200], [-240, -164], [-238, -130]])}
    <path d="M-222 0 V-196 Q-222 -244 -184 -244 Q-146 -244 -146 -196 V0Z" fill="#FFFFFF"/>
    <path d="M-166 -242 Q-146 -232 -146 -196 V0 H-162Z" fill="#F0E4EA"/>
    <path d="${heart(-186, -196, 1.4)}" fill="#F9C9DA"/><path d="M-214 -150 H-154 M-214 -120 H-154" stroke="#F3E8EE" stroke-width="3"/>
    <path d="M150 0 V-112 Q150 -140 172 -140 Q194 -140 194 -112 V0Z" fill="#FFFFFF"/><path d="M180 -138 Q194 -132 194 -112 V0 H180Z" fill="#F0E4EA"/>
    <path d="${heart(172, -110, .8)}" fill="#F9C9DA"/>
    <rect x="-140" y="-22" width="10" height="22" rx="3" fill="#F2C76B"/><rect x="132" y="-22" width="10" height="22" rx="3" fill="#F2C76B"/>
    <rect x="-150" y="-88" width="304" height="46" rx="10" fill="#FFFFFF"/><rect x="-150" y="-56" width="304" height="14" rx="7" fill="#F0E4EA"/>
    <path d="${scallop(-150, 154, -44, 19, 20)} V-50 H-150Z" fill="#F7A8C7"/>
    <rect x="-146" y="-122" width="296" height="40" rx="14" fill="#FFFFFF"/><rect x="-146" y="-100" width="296" height="18" rx="8" fill="#F3E8EE"/>
    <path d="M-140 -122 Q-146 -158 -114 -160 L-82 -158 Q-66 -156 -70 -132 Q-74 -118 -90 -118 L-128 -118 Q-138 -118 -140 -122Z" fill="#FFFFFF"/>
    <path d="M-140 -122 Q-146 -158 -114 -160" stroke="#F7A8C7" stroke-width="3" stroke-dasharray="2 4" fill="none"/>
    <path d="${heart(-92, -142, 1.7)}" fill="#FF7FB2"/><path d="${heart(-92, -142, 1)}" fill="#FF9DC4"/>
    <path d="M-62 -132 Q40 -144 156 -132 Q164 -130 164 -120 L166 -60 ${(() => { let d = ''; for (let x = 166; x > -60; x -= 22) d += `Q${x - 11} -48 ${x - 22} -60 `; return d; })()} L-62 -122Z" fill="#F7A8C7"/>
    <path d="M-63 -94 Q50 -86 165 -94 L166 -60 ${(() => { let d = ''; for (let x = 166; x > -60; x -= 22) d += `Q${x - 11} -48 ${x - 22} -60 `; return d; })()} L-62 -90Z" fill="#EE8FB4"/>
    ${dots([[-30, -120], [10, -108], [50, -124], [90, -110], [130, -122], [-10, -78], [30, -72], [70, -80], [110, -74], [150, -82]])}
    <path d="M-62 -132 Q-70 -100 -64 -66 Q-50 -62 -42 -66 Q-48 -100 -42 -134Z" fill="#FFFFFF"/>
    <path d="M-182 -318 Q-150 -240 -126 -140 Q-118 -116 -144 -112 Q-170 -200 -192 -318Z" fill="#FBE0EB" opacity=".75"/>
    ${fairy([[-170, -280], [-156, -240], [-144, -200], [-134, -160]])}
    <path d="M-206 -326 L-200 -344 L-192 -332 L-184 -346 L-176 -332 L-168 -344 L-162 -326Z" fill="#F2C76B"/><ellipse cx="-184" cy="-322" rx="24" ry="5" fill="#E0B050"/>`;
  const bedFront = `
    <path d="M-8 -354 Q-112 -280 -132 -120 H-96 Q-70 -270 -2 -350Z" fill="#F9D3E3" opacity=".9"/>
    <path d="M8 -354 Q112 -280 132 -120 H96 Q70 -270 2 -350Z" fill="#F9D3E3" opacity=".9"/>
    ${fairy([[-40, -330], [-74, -290], [-100, -240], [-116, -190], [-126, -146], [40, -330], [74, -290], [100, -240], [116, -190], [126, -146]])}
    <path d="M-110 -150 V-270 Q-110 -300 -80 -300 Q-50 -300 -40 -282 Q-20 -320 0 -320 Q20 -320 40 -282 Q50 -300 80 -300 Q110 -300 110 -270 V-150Z" fill="#FFFFFF"/>
    <path d="${heart(0, -246, 2.2)}" fill="#F9C9DA"/>
    <path d="M-98 -150 H98 L116 -84 H-116Z" fill="#FFFFFF"/>
    <rect x="-106" y="-108" width="212" height="24" rx="6" fill="#F3E8EE"/>
    <rect x="-118" y="-84" width="236" height="46" rx="8" fill="#FFFFFF"/><rect x="-118" y="-52" width="236" height="14" rx="7" fill="#F0E4EA"/>
    <path d="${scallop(-118, 118, -40, 21, 20)} V-46 H-118Z" fill="#F7A8C7"/>
    <rect x="-108" y="-22" width="10" height="22" rx="3" fill="#F2C76B"/><rect x="98" y="-22" width="10" height="22" rx="3" fill="#F2C76B"/>
    <path d="M-84 -150 Q-88 -180 -60 -180 H-16 Q-6 -178 -8 -160 Q-10 -146 -22 -146 H-72 Q-82 -146 -84 -150Z M84 -150 Q88 -180 60 -180 H16 Q6 -178 8 -160 Q10 -146 22 -146 H72 Q82 -146 84 -150Z" fill="#FFFFFF"/>
    <path d="${heart(0, -166, 1.6)}" fill="#FF7FB2"/>
    <path d="M-94 -142 H94 L110 -96 Q112 -88 106 -86 H-106 Q-112 -88 -110 -96Z" fill="#F7A8C7"/>
    <path d="M-94 -142 H94 L97 -132 H-97Z" fill="#FFFFFF"/>
    ${dots([[-60, -118], [-20, -110], [20, -120], [60, -108], [-80, -98], [84, -98]])}
    <path d="M-110 -92 H110 L112 -60 ${(() => { let d = ''; for (let x = 112; x > -112; x -= 22.4) d += `Q${(x - 11.2).toFixed(1)} -46 ${(x - 22.4).toFixed(1)} -60 `; return d; })()} Z" fill="#EE8FB4"/>
    ${dots([[-70, -76], [-28, -70], [14, -76], [56, -70], [94, -76]])}
    <path d="M-10 -364 L-6 -380 L0 -370 L6 -380 L10 -364Z" fill="#F2C76B"/><ellipse cx="0" cy="-360" rx="16" ry="4" fill="#E0B050"/>`;

  /* ---------- makeupbord ---------- */
  const bulbs = Array.from({ length: 12 }, (_, i) => { const a = i / 12 * Math.PI * 2; return `<circle class="gl-bulb" fill="#FFF3C8" cx="${(Math.cos(a) * 60).toFixed(1)}" cy="${(-192 + Math.sin(a) * 70).toFixed(1)}" r="6"/>`; }).join('');
  const vanity = `
    <path d="M-96 -96 Q-106 -50 -92 0 H-84 Q-94 -50 -86 -96Z" fill="#FFFFFF"/><path d="M96 -96 Q106 -50 92 0 H84 Q94 -50 86 -96Z" fill="#F0E4EA"/>
    <circle cx="-88" cy="-2" r="5" fill="#F2C76B"/><circle cx="88" cy="-2" r="5" fill="#F2C76B"/>
    <rect x="-104" y="-98" width="208" height="26" rx="4" fill="#FFF4F8"/><rect x="-104" y="-80" width="208" height="8" rx="4" fill="#F4DCE6"/>
    <path d="${scallop(-104, 104, -72, 16, 10)}" stroke="#F7A8C7" stroke-width="4" fill="none"/>
    <rect x="-14" y="-90" width="28" height="6" rx="3" fill="#F2C76B"/>
    <rect x="-112" y="-110" width="224" height="14" rx="6" fill="#FFFFFF"/><rect x="-112" y="-100" width="224" height="4" rx="2" fill="#F0E4EA"/>
    <rect x="-6" y="-128" width="12" height="20" fill="#F2C76B"/>
    <ellipse cx="0" cy="-192" rx="60" ry="70" fill="#F2C76B"/>
    <ellipse cx="0" cy="-192" rx="50" ry="60" fill="#E7F3FA"/>
    <path d="M-30 -230 Q-20 -240 -6 -244 M-36 -212 Q-26 -230 -4 -236" stroke="#FFFFFF" stroke-width="5" fill="none" stroke-linecap="round" opacity=".8"/>
    ${bulbs}
    <rect x="-90" y="-138" width="16" height="28" rx="4" fill="#F9C9DA"/><rect x="-86" y="-146" width="8" height="8" rx="2" fill="#F2C76B"/><circle cx="-82" cy="-150" r="5" fill="#FF7FB2"/>
    <rect x="-66" y="-126" width="7" height="16" rx="2" fill="#2B2340"/><rect x="-66" y="-134" width="7" height="9" rx="3" fill="#E2483D"/>
    <rect x="44" y="-132" width="40" height="22" rx="4" fill="#C9A7E8"/><rect x="42" y="-138" width="44" height="8" rx="3" fill="#B08BD8"/>
    <path d="M50 -130 q14 16 28 0" stroke="#FFFFFF" stroke-width="2.5" fill="none" stroke-dasharray="1 4" stroke-linecap="round"/>
    <rect x="94" y="-124" width="10" height="14" rx="2" fill="#F2C76B"/><path d="M92 -124 q7 -18 14 0" fill="#FF9DC4"/>`;

  /* ---------- puf ---------- */
  const pouf = `
    <ellipse cx="0" cy="-26" rx="46" ry="28" fill="#F7A8C7"/>
    <path d="M-46 -26 Q0 4 46 -26 Q44 -6 0 -2 Q-44 -6 -46 -26Z" fill="#EE8FB4"/>
    ${Array.from({ length: 16 }, (_, i) => { const a = Math.PI + i / 15 * Math.PI; return `<circle cx="${(Math.cos(a) * 44).toFixed(1)}" cy="${(-26 + Math.sin(a) * 26).toFixed(1)}" r="6" fill="#F9BDD5"/>`; }).join('')}
    <ellipse cx="-10" cy="-40" rx="22" ry="8" fill="#FBCFE0"/>`;

  /* ---------- hængestol ---------- */
  const weave = (() => { let d = ''; for (let i = -40; i <= 60; i += 12) d += `M${i} -246 L${i + 30} -70 M${i + 30} -246 L${i} -70 `; return d; })();
  const egg = `
    <ellipse cx="14" cy="-6" rx="50" ry="10" fill="#E0B050"/><ellipse cx="14" cy="-9" rx="44" ry="7" fill="#F2C76B"/>
    <path d="M44 -10 Q84 -200 10 -276" stroke="#F2C76B" stroke-width="8" fill="none" stroke-linecap="round"/>
    <path d="M10 -276 Q-4 -280 -2 -268" stroke="#F2C76B" stroke-width="6" fill="none" stroke-linecap="round"/>
    <g class="gl-swing">
      <path d="M10 -264 V-246" stroke="#C9A060" stroke-width="3"/>
      <path d="M10 -248 C-52 -248 -62 -150 -52 -100 C-42 -62 62 -62 72 -100 C82 -150 72 -248 10 -248Z" fill="#FFFFFF"/>
      <g clip-path="url(#gl-eggClip)"><path d="${weave}" stroke="#F3E8EE" stroke-width="2"/></g>
      <path d="M10 -230 C-30 -230 -42 -160 -36 -116 C-26 -88 46 -88 56 -116 C62 -160 50 -230 10 -230Z" fill="#F7E1EA"/>
      <path d="M-38 -118 Q10 -96 58 -118 Q56 -92 10 -88 Q-36 -92 -38 -118Z" fill="#F7A8C7"/>
      <path d="${heart(22, -132, 1.6)}" fill="#FF7FB2"/>
      <path d="M-52 -100 C-42 -62 62 -62 72 -100 C60 -80 -40 -80 -52 -100Z" fill="#F0E4EA"/>
    </g>`;

  /* ---------- tøjstativ ---------- */
  const dress = (x, c, sh, kind) => kind === 'dress'
    ? `<path d="M${x - 6} -176 H${x + 6} L${x + 10} -150 L${x + 22} -96 H${x - 22} L${x - 10} -150Z" fill="${c}"/><path d="M${x + 2} -176 H${x + 6} L${x + 10} -150 L${x + 22} -96 H${x + 6} L${x + 4} -150Z" fill="${sh}"/><path d="M${x - 10} -150 H${x + 10}" stroke="#FFFFFF" stroke-width="3"/>`
    : kind === 'top' ? `<path d="M${x - 8} -176 H${x + 8} L${x + 20} -164 L${x + 14} -156 L${x + 12} -126 H${x - 12} L${x - 14} -156 L${x - 20} -164Z" fill="${c}"/><path d="${heart(x, -146, .6)}" fill="#FFFFFF"/>`
      : `<path d="M${x - 12} -170 H${x + 12} L${x + 18} -124 H${x - 18}Z" fill="${c}"/><path d="M${x - 12} -170 H${x + 12} V-164 H${x - 12}Z" fill="${sh}"/>`;
  const hanger = x => `<path d="M${x} -190 V-184 M${x - 10} -176 L${x} -184 L${x + 10} -176" stroke="#C9A060" stroke-width="2.5" fill="none"/>`;
  const rack = `
    <path d="M-74 0 H-56 M56 0 H74" stroke="#E0B050" stroke-width="6" stroke-linecap="round"/>
    <path d="M-66 0 V-190 M66 0 V-190 M-70 -190 H70" stroke="#F2C76B" stroke-width="6" stroke-linecap="round"/>
    <g class="gl-clothes">
      ${hanger(-46)}${dress(-46, '#F7A8C7', '#EE8FB4', 'dress')}
      ${hanger(-16)}${dress(-16, '#C9A7E8', '#B08BD8', 'top')}
      ${hanger(14)}${dress(14, '#A8E6CF', '#8CD3B8', 'skirt')}
      ${hanger(44)}${dress(44, '#FFE38A', '#F2C76B', 'dress')}
    </g>
    <path d="M-50 -4 Q-52 -16 -40 -16 H-30 Q-26 -16 -26 -10 V-4Z M-24 -4 Q-26 -16 -14 -16 H-4 Q0 -16 0 -10 V-4Z" fill="#FF9DC4"/>
    <rect x="-52" y="-5" width="28" height="5" rx="2" fill="#FFFFFF"/><rect x="-26" y="-5" width="28" height="5" rx="2" fill="#FFFFFF"/>
    <ellipse cx="34" cy="-20" rx="24" ry="8" fill="#FFFFFF"/><rect x="10" y="-40" width="48" height="20" fill="#F9C9DA"/><path d="M16 -40 v20 M28 -40 v20 M40 -40 v20 M52 -40 v20" stroke="#FFFFFF" stroke-width="4"/><ellipse cx="34" cy="-40" rx="24" ry="8" fill="#FF9DC4"/>`;

  /* ---------- hjertetæppe ---------- */
  const rug = `
    <g transform="scale(1 .45)">
      <path d="M0 100 C-40 70 -170 10 -170 -50 C-170 -110 -90 -130 0 -80 C90 -130 170 -110 170 -50 C170 10 40 70 0 100Z" fill="#F9C1D8" stroke="#FBD3E3" stroke-width="12" stroke-dasharray="1 9" stroke-linecap="round"/>
      <path d="M0 62 C-28 42 -120 4 -120 -40 C-120 -84 -64 -96 0 -60 C64 -96 120 -84 120 -40 C120 4 28 42 0 62Z" fill="#E7C8F0"/>
      <path d="M0 26 C-14 16 -60 0 -60 -24 C-60 -48 -32 -54 0 -36 C32 -54 60 -48 60 -24 C60 0 14 16 0 26Z" fill="#FBD3E3"/>
    </g>`;

  /* ---------- enhjørning ---------- */
  const unicorn = `
    <ellipse cx="-30" cy="-36" rx="16" ry="22" fill="#FF9DC4" transform="rotate(-30 -30 -36)"/>
    <circle cx="-40" cy="-52" r="9" fill="#C9A7E8"/><circle cx="-46" cy="-36" r="8" fill="#A8E6CF"/><circle cx="-42" cy="-22" r="7" fill="#FFE38A"/>
    <path d="M-30 0 C-40 -40 -20 -74 10 -74 C40 -74 50 -40 40 0Z" fill="#FFFFFF"/>
    <path d="M22 -70 C44 -60 50 -30 40 0 H26 C34 -26 34 -50 22 -70Z" fill="#F0E6F0"/>
    <ellipse cx="-12" cy="-6" rx="14" ry="8" fill="#FFFFFF"/><ellipse cx="-12" cy="-2" rx="10" ry="4" fill="#F2C76B"/>
    <ellipse cx="26" cy="-6" rx="14" ry="8" fill="#F7F0F7"/><ellipse cx="26" cy="-2" rx="10" ry="4" fill="#E0B050"/>
    <g class="phead">
      <circle cx="12" cy="-110" r="36" fill="#FFFFFF"/>
      <path d="M36 -136 C52 -120 52 -96 36 -82 C46 -100 44 -120 36 -136Z" fill="#F0E6F0"/>
      <ellipse cx="22" cy="-90" rx="22" ry="15" fill="#FBD3E3"/>
      <circle cx="16" cy="-90" r="2.5" fill="#E58FB0"/><circle cx="28" cy="-90" r="2.5" fill="#E58FB0"/>
      <path d="M-2 -118 Q4 -112 10 -118 M24 -118 Q30 -112 36 -118" stroke="#2B2340" stroke-width="3" fill="none" stroke-linecap="round"/>
      <ellipse cx="-8" cy="-104" rx="7" ry="4" fill="#FF9DC4" opacity=".7"/><ellipse cx="42" cy="-104" rx="6" ry="4" fill="#FF9DC4" opacity=".7"/>
      <path d="M-8 -138 L-12 -156 L2 -142Z" fill="#FFFFFF"/><path d="M-6 -142 L-9 -152 L0 -144Z" fill="#FBD3E3"/>
      <path d="M14 -144 L22 -184 L30 -144Z" fill="#F2C76B"/><path d="M17 -152 L27 -156 M19 -164 L25 -167 M21 -174 L24 -176" stroke="#E0B050" stroke-width="2.5"/>
      <circle cx="-22" cy="-128" r="11" fill="#FF9DC4"/><circle cx="-28" cy="-112" r="10" fill="#C9A7E8"/><circle cx="-26" cy="-96" r="9" fill="#A8E6CF"/><circle cx="-18" cy="-140" r="9" fill="#FFE38A"/><circle cx="-6" cy="-146" r="8" fill="#C9A7E8"/>
    </g>`;

  /* ---------- gulvlampe med frynser ---------- */
  const lamp = `
    <ellipse cx="0" cy="-6" rx="30" ry="8" fill="#E0B050"/><ellipse cx="0" cy="-9" rx="24" ry="5" fill="#F2C76B"/>
    <rect x="-3" y="-238" width="6" height="230" rx="3" fill="#F2C76B"/>
    <path d="M-34 -300 H34 L52 -244 H-52Z" fill="#F7A8C7"/><path d="M10 -300 H34 L52 -244 H28Z" fill="#EE8FB4"/>
    <ellipse class="gl-lbulb" cx="0" cy="-244" rx="40" ry="6" fill="#F2D9A0"/>
    <path d="${Array.from({ length: 14 }, (_, i) => `M${-50 + i * 7.7} -244 v12`).join(' ')}" stroke="#FF9DC4" stroke-width="3" stroke-linecap="round"/>
    ${Array.from({ length: 7 }, (_, i) => `<circle cx="${-48 + i * 16}" cy="-228" r="4" fill="#FFFFFF"/>`).join('')}
    <rect x="-34" y="-304" width="68" height="6" rx="3" fill="#FFFFFF"/>`;

  /* ---------- ræven ---------- */
  const fox = `
    <g class="tail">
      <path d="M22 -16 C72 -8 100 -52 86 -96 C79 -116 58 -120 52 -102 C66 -72 52 -40 16 -40Z" fill="#F28C38"/>
      <path d="M22 -16 C72 -8 100 -52 86 -96 C92 -60 72 -26 30 -26Z" fill="#DE7429"/>
      <path d="M86 -96 C79 -116 58 -120 52 -102 C56 -94 60 -88 60 -80 C72 -82 81 -87 86 -96Z" fill="#FFF1DC"/>
    </g>
    <ellipse cx="0" cy="-96" rx="50" ry="18" fill="#B08BD8"/>
    <g class="breathe">
      <path d="M-44 -6 C-52 -50 -40 -96 0 -100 C40 -96 52 -50 44 -6Z" fill="#C9A7E8"/>
      <path d="M18 -96 C40 -86 52 -50 44 -6 H24 C32 -36 32 -70 18 -96Z" fill="#B08BD8"/>
      <rect x="-44" y="-20" width="88" height="12" rx="6" fill="#B08BD8"/>
      <path d="${heart(0, -54, 1.4)}" fill="#FF7FB2"/>
      <path d="M-8 -94 V-74 M8 -94 V-76" stroke="#FFFFFF" stroke-width="3" stroke-linecap="round"/>
      <ellipse cx="-22" cy="-12" rx="20" ry="11" fill="#F7A8C7"/><ellipse cx="22" cy="-12" rx="20" ry="11" fill="#EE8FB4"/>
      <path d="M-48 0 Q-50 -16 -34 -18 L-20 -18 Q-10 -18 -10 -8 V0Z" fill="#FFFFFF"/><rect x="-50" y="-5" width="41" height="6" rx="3" fill="#F9C9DA"/><circle cx="-30" cy="-12" r="3" fill="#FF5FA2"/>
      <path d="M48 0 Q50 -16 34 -18 L20 -18 Q10 -18 10 -8 V0Z" fill="#F3EEF3"/><rect x="9" y="-5" width="41" height="6" rx="3" fill="#F9C9DA"/><circle cx="30" cy="-12" r="3" fill="#FF5FA2"/>
      <rect x="-44" y="-44" width="20" height="10" rx="5" fill="#B08BD8"/><rect x="24" y="-44" width="20" height="10" rx="5" fill="#A07ACC"/>
      <ellipse cx="-34" cy="-30" rx="9" ry="7.5" fill="#F28C38"/><ellipse cx="34" cy="-30" rx="9" ry="7.5" fill="#DE7429"/>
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
      <g class="eyes">
        <g class="eye"><ellipse cx="-24" cy="-129" rx="8" ry="10.5" fill="#2B2340"/><circle cx="-21" cy="-133" r="3.2" fill="#FFFFFF"/><path d="M-32 -138 l-5 -4 M-29 -141 l-3 -5" stroke="#2B2340" stroke-width="2" stroke-linecap="round"/></g>
        <g class="eye"><ellipse cx="24" cy="-129" rx="8" ry="10.5" fill="#2B2340"/><circle cx="27" cy="-133" r="3.2" fill="#FFFFFF"/><path d="M32 -138 l5 -4 M29 -141 l3 -5" stroke="#2B2340" stroke-width="2" stroke-linecap="round"/></g>
      </g>
      <ellipse cx="-41" cy="-108" rx="10" ry="6" fill="#FF9EC4" opacity=".8"/><ellipse cx="41" cy="-108" rx="10" ry="6" fill="#FF9EC4" opacity=".8"/>
      <path d="M-9 -115 Q0 -121 9 -115 Q4 -105 0 -104 Q-4 -105 -9 -115Z" fill="#2B2340"/>
      <path d="M-9 -97 Q-4 -93 0 -98 Q4 -93 9 -97" stroke="#2B2340" stroke-width="3" fill="none" stroke-linecap="round"/>
      <path d="M-48 -172 L-70 -186 Q-76 -170 -70 -160Z M-48 -172 L-28 -190 Q-20 -176 -26 -164Z" fill="#FF5FA2"/><circle cx="-48" cy="-172" r="7" fill="#E54A8C"/>
    </g>`;

  /* ---------- vægting ---------- */
  const neon = `
    <rect x="-62" y="-50" width="124" height="100" rx="12" fill="#FFFFFF" opacity=".35"/>
    <path class="gl-tube" d="M0 38 C-16 26 -50 4 -50 -18 C-50 -40 -20 -46 0 -24 C20 -46 50 -40 50 -18 C50 4 16 26 0 38Z" fill="none" stroke="#FF5FA2" stroke-width="7" stroke-linejoin="round"/>
    <path d="M0 38 C-16 26 -50 4 -50 -18 C-50 -40 -20 -46 0 -24 C20 -46 50 -40 50 -18 C50 4 16 26 0 38Z" fill="none" stroke="#FFFFFF" stroke-width="2" opacity=".8"/>
    <circle cx="-56" cy="-44" r="3" fill="#C9CED8"/><circle cx="56" cy="-44" r="3" fill="#C9CED8"/>`;
  const fly = (x, y, c1, c2, r) => `<g transform="translate(${x} ${y}) rotate(${r})"><path d="M0 0 C-16 -18 -26 -6 -16 4 C-24 14 -10 20 0 6Z" fill="${c1}"/><path d="M0 0 C16 -18 26 -6 16 4 C24 14 10 20 0 6Z" fill="${c2}"/><rect x="-1.5" y="-8" width="3" height="18" rx="1.5" fill="#2B2340"/></g>`;
  const butterflies = `
    <rect x="-54" y="-64" width="108" height="128" rx="4" fill="#FFFFFF"/><rect x="-46" y="-56" width="92" height="112" fill="#FCE4EE"/>
    ${fly(-16, -24, '#FF9DC4', '#FF7FB2', -12)}${fly(18, 6, '#C9A7E8', '#B08BD8', 14)}${fly(-12, 32, '#A8E6CF', '#8CD3B8', -6)}
    <rect x="-54" y="62" width="108" height="4" fill="#F0DDE6"/>`;
  const cloud = `
    <path d="M-66 40 Q-80 40 -78 26 Q-76 12 -60 14 Q-56 -4 -36 -2 Q-26 -18 -4 -14 Q14 -26 32 -12 Q52 -16 58 2 Q78 2 76 20 Q76 40 58 40Z" fill="#FFFFFF"/>
    <path d="M-66 40 Q-80 40 -78 26 Q-60 34 -40 30 Q0 36 40 30 Q62 34 76 22 Q76 40 58 40Z" fill="#F3E8EE"/>
    <rect x="-44" y="-36" width="18" height="20" rx="3" fill="#F7A8C7"/><circle cx="-40" cy="-42" r="7" fill="#8FD07A"/><circle cx="-30" cy="-46" r="6" fill="#6DB15A"/>
    <rect x="-6" y="-34" width="12" height="20" rx="2" fill="#FFF4F8"/><path d="M0 -46 Q4 -40 0 -34 Q-4 -40 0 -46Z" fill="#F4C542"/>
    <rect x="18" y="-30" width="34" height="8" rx="2" fill="#C9A7E8"/><rect x="20" y="-38" width="30" height="8" rx="2" fill="#A8E6CF"/>`;
  const dream = `
    <circle cx="0" cy="-30" r="34" fill="none" stroke="#F2C76B" stroke-width="5"/>
    <path d="M0 -64 L18 -20 L-26 -46 L26 -46 L-18 -20Z" stroke="#FFFFFF" stroke-width="1.5" fill="none" opacity=".9"/>
    <circle cx="0" cy="-36" r="5" fill="#C9A7E8"/>
    <g class="gl-feathers">
      <path d="M-22 0 V22 M0 4 V30 M22 0 V22" stroke="#F2C76B" stroke-width="1.5"/>
      <circle cx="-22" cy="14" r="3" fill="#A8E6CF"/><circle cx="0" cy="18" r="3" fill="#FF9DC4"/><circle cx="22" cy="14" r="3" fill="#C9A7E8"/>
      <path d="M-22 22 Q-30 40 -22 62 Q-14 40 -22 22Z" fill="#FF9DC4"/><path d="M0 30 Q-8 50 0 74 Q8 50 0 30Z" fill="#C9A7E8"/><path d="M22 22 Q14 40 22 62 Q30 40 22 22Z" fill="#A8E6CF"/>
    </g>`;
  const garland = `
    <path d="M-100 -12 Q0 22 100 -12" stroke="#E0B050" stroke-width="1.6" fill="none"/>
    ${[-86, -58, -30, 0, 30, 58, 86].map((x, i) => { const y = -12 + 34 * (1 - Math.pow(x / 100, 2)) * .5 + 6; return `<circle cx="${x}" cy="${y.toFixed(1)}" r="9" fill="${['#FF9DC4', '#FFFFFF', '#C9A7E8', '#FFE38A', '#A8E6CF', '#F7A8C7', '#FFFFFF'][i]}"/>`; }).join('')}`;

  Vaerelse.registerTheme({
    id: 'girlie', name: 'Lyserød drøm', price: 200, desc: 'Lyserøde vægge, himmelseng, makeupbord og masser af hjerter.',
    colors: ['#F9C9DA', '#FF5FA2', '#C9A7E8', '#F2C76B'], night: { color: '#3A2A6E', opacity: .6 },
    wallBlock: [[690, 40, 932, 340]],
    defs, room, bgGlows: '', css,
    items: [
      { id: 'gl-rug', name: 'Hjertetæppe', cat: 'Tæpper', price: 40, flat: true, flip: false, w: 170, start: [640, 690], side: rug, tap: [{ kind: 'boing', k: .4 }] },
      { id: 'gl-lamp', name: 'Frynselampe', cat: 'Lamper', price: 45, w: 52, shadow: [34, 8], start: [130, 610], side: lamp, tap: [{ kind: 'toggle' }], glows: [{ ox: 0, oy: -250, r: 290, grad: 'warm' }] },
      { id: 'gl-bed', name: 'Himmelseng', cat: 'Senge', price: 90, w: 230, wFront: 132, shadow: [215, 16], shadowFront: 124, start: [420, 615], side: bedSide, front: bedFront, tap: [{ kind: 'boing', k: .6 }, { kind: 'float', chars: ['z', 'z', '♥'], h: 170, color: '#FF7FB2' }], glows: [{ ox: -200, oy: -230, r: 120, grad: 'warm', when: 'night', oxFront: 0, oyFront: -260 }] },
      { id: 'gl-vanity', name: 'Makeupbord', cat: 'Borde', price: 80, w: 112, shadow: [110, 12], start: [1030, 565], side: vanity, tap: [{ kind: 'toggle' }, { kind: 'float', chars: ['✦'], h: 260, color: '#F2C76B' }], glows: [{ ox: 0, oy: -192, r: 210, grad: 'warm' }] },
      { id: 'gl-pouf', name: 'Pelspuf', cat: 'Stole', price: 30, flip: false, w: 46, shadow: [46, 9], start: [1010, 650], side: pouf, tap: [{ kind: 'squish', k: 1.2 }] },
      { id: 'gl-egg', name: 'Hængestol', cat: 'Stole', price: 70, w: 66, shadow: [56, 9], start: [800, 560], side: egg, tap: [{ kind: 'wiggle', sel: '.gl-swing', deg: 9, dur: 1600, f: 520 }] },
      { id: 'gl-rack', name: 'Tøjstativ', cat: 'Opbevaring', price: 55, w: 74, shadow: [70, 9], start: [640, 540], side: rack, tap: [{ kind: 'wiggle', sel: '.gl-clothes', deg: 5, dur: 1200, f: 660 }] },
      { id: 'gl-unicorn', name: 'Enhjørning', cat: 'Legetøj', price: 45, w: 46, shadow: [44, 9], start: [260, 730], side: unicorn, tap: [{ kind: 'jump', hgt: 46, chars: ['✦', '✧'], color: '#C9A7E8', tune: [880, 1109, 1319], h: 200 }] },
      { id: 'gl-neon', name: 'Neonhjerte', cat: 'Væg', price: 60, wall: true, startOn: true, w: 62, h: 50, start: [1060, 150], side: neon, tap: [{ kind: 'toggle', f: 1000 }], glows: [{ ox: 0, oy: 0, r: 130, grad: 'pink', day: .4 }] },
      { id: 'gl-butterfly', name: 'Sommerfugle i ramme', cat: 'Væg', price: 35, wall: true, w: 54, h: 66, start: [330, 170], side: butterflies, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'gl-cloud', name: 'Skyhylde', cat: 'Væg', price: 40, wall: true, w: 80, h: 48, start: [540, 210], side: cloud, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'gl-dream', name: 'Drømmefanger', cat: 'Væg', price: 30, wall: true, w: 36, h: 70, start: [90, 260], side: dream, tap: [{ kind: 'wiggle', sel: '.gl-feathers', deg: 10, dur: 1400, f: 880 }] },
      { id: 'gl-garland', name: 'Pomponkæde', cat: 'Væg', price: 25, wall: true, w: 102, h: 22, start: [470, 70], side: garland, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'gl-fox', name: 'Prinsesse-ræven', cat: 'Ræven', price: 0, fox: true, w: 70, shadow: [64, 12], shadowX: 4, start: [640, 700], side: fox, tap: [{ kind: 'jump', chars: ['♥', '♥'], color: '#FF5FA2', tune: [784, 988, 1175] }] }
    ]
  });
})();
