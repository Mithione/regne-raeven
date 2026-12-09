/* Regneræven – Mit værelse: tema »Sci-fi« (rumstation) */
(function () {
  const U = Vaerelse.util;

  const defs = `
    <pattern id="sf-panel" width="120" height="100" patternUnits="userSpaceOnUse" x="200">
      <rect width="120" height="100" fill="#2E3A6E"/><rect x="6" y="6" width="108" height="88" rx="12" fill="#34437C"/>
      <circle cx="16" cy="16" r="3" fill="#4A5A9A"/><circle cx="104" cy="16" r="3" fill="#4A5A9A"/><circle cx="16" cy="84" r="3" fill="#4A5A9A"/><circle cx="104" cy="84" r="3" fill="#4A5A9A"/>
    </pattern>
    <pattern id="sf-panelSide" width="120" height="100" patternUnits="userSpaceOnUse" patternTransform="matrix(.62 -.5 0 1 0 0)">
      <rect width="120" height="100" fill="#28336A"/><rect x="6" y="6" width="108" height="88" rx="12" fill="#2D3A72"/>
    </pattern>
    <radialGradient id="sf-space" cx=".3" cy=".3"><stop offset="0" stop-color="#4A6BD0"/><stop offset="1" stop-color="#1C275E"/></radialGradient>
    <radialGradient id="sf-spaceNight" cx=".4" cy=".4"><stop offset="0" stop-color="#22184E"/><stop offset="1" stop-color="#07081A"/></radialGradient>
    <linearGradient id="sf-trail" x1="0" x2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0"/><stop offset="1" stop-color="#FFFFFF"/></linearGradient>
    <clipPath id="sf-port"><circle cx="820" cy="175" r="92"/></clipPath>
    <path id="sf-star" d="M0 -10 L2.6 -2.6 L10 0 L2.6 2.6 L0 10 L-2.6 2.6 L-10 0 L-2.6 -2.6Z"/>`;

  /* glød-stjerner på væggen */
  const stars = [[260, 70, .9], [560, 50, .7], [610, 120, 1], [960, 300 - 30, .7], [1150, 40, .9], [700, 260, .6], [250, 230, .7], [1160, 300 - 20, .6], [520, 240, .8]];
  const starMk = stars.map(([x, y, s]) => `<use href="#sf-star" transform="translate(${x} ${y}) scale(${s})" fill="#E8FFB0" opacity=".45"/>`).join('');
  const starGlow = stars.map(([x, y, s]) => `<circle class="nightGlow" cx="${x}" cy="${y}" r="${10 * s}" fill="#D8FF8A" filter="url(#vr-blur6)"/>`).join('');

  /* LED-prikker i fodlisten */
  let leds = '', ledGlow = '';
  for (let x = 220; x < 1200; x += 46) { leds += `<circle cx="${x}" cy="471" r="2.6" fill="#7FE6EC"/>`; ledGlow += `<circle class="nightGlow" cx="${x}" cy="471" r="9" fill="#3FC1C9" filter="url(#vr-blur6)"/>`; }

  /* ventiler i den nederste væg */
  let vents = '';
  for (let x = 250; x < 1180; x += 180) vents += `<rect x="${x}" y="350" width="70" height="34" rx="6" fill="#222B55"/><path d="M${x + 10} 360 h50 M${x + 10} 367 h50 M${x + 10} 374 h50" stroke="#323E78" stroke-width="3"/>`;

  /* små stjerner i koøjet */
  const r = U.rnd(3); let spaceStars = '';
  for (let i = 0; i < 26; i++) spaceStars += `<circle cx="${(732 + r() * 176).toFixed(0)}" cy="${(87 + r() * 176).toFixed(0)}" r="${(.8 + r() * 1.4).toFixed(1)}" fill="#FFFFFF" opacity="${(.5 + r() * .5).toFixed(2)}"/>`;

  const wSolar = U.center(`
      <rect width="156" height="128" rx="8" fill="#C9D1DC"/><rect x="6" y="6" width="144" height="116" rx="5" fill="#1B2142"/>
      <g fill="none" stroke="#3A4A8A" stroke-width="2"><ellipse cx="32" cy="64" rx="34" ry="22"/><ellipse cx="32" cy="64" rx="64" ry="38"/><ellipse cx="32" cy="64" rx="98" ry="52"/></g>
      <circle cx="32" cy="64" r="12" fill="#FFB84D"/><circle cx="62" cy="50" r="5" fill="#4FA3E0"/><circle cx="90" cy="88" r="6" fill="#E0603D"/><circle cx="124" cy="46" r="8" fill="#FFD08A"/>
      <path d="M112 46 h24" stroke="#FFE7B8" stroke-width="3"/>
    `, 78, 64);
  const wRocket = U.center(`<g>
      <rect x="988" y="66" width="128" height="190" rx="6" fill="#C9D1DC"/><rect x="996" y="74" width="112" height="174" rx="3" fill="#1B2142"/>
      <g fill="#E8FFB0"><circle cx="1012" cy="92" r="1.6"/><circle cx="1090" cy="100" r="1.6"/><circle cx="1030" cy="180" r="1.3"/><circle cx="1094" cy="170" r="1.6"/></g>
      <circle cx="1084" cy="108" r="14" fill="#E0603D"/>
      <path d="M1052 92 Q1068 112 1068 150 V190 H1036 V150 Q1036 112 1052 92Z" fill="#F2F5FA"/>
      <path d="M1052 92 Q1068 112 1068 150 V190 H1056 V150 Q1058 116 1052 92Z" fill="#DCE2EC"/>
      <circle cx="1052" cy="140" r="8" fill="#3FC1C9"/>
      <path d="M1036 168 L1022 196 H1036Z M1068 168 L1082 196 H1068Z" fill="#FF8A3D"/>
      <path d="M1040 192 Q1052 222 1064 192Z" fill="#FFD36B"/>
      <text x="1052" y="238" text-anchor="middle" font-family="Outfit, Fredoka, sans-serif" font-weight="600" font-size="20" fill="#FF8A3D">MARS</text>
    </g>`, 1052, 161);

  const room = `
    <rect x="200" y="0" width="1000" height="300" fill="url(#sf-panel)"/>
    ${starMk}
    <rect x="200" y="300" width="1000" height="180" fill="#27315F"/>
    ${vents}
    <rect x="200" y="290" width="1000" height="10" fill="#3FC1C9"/><rect x="200" y="300" width="1000" height="4" fill="#2A9BA3"/>
    <polygon points="0,0 200,0 200,300 0,400" fill="url(#sf-panelSide)"/>
    <polygon points="0,400 200,300 200,480 0,640" fill="#222B55"/>
    <polygon points="0,388 200,290 200,300 0,401" fill="#3FC1C9"/>
    <rect x="200" y="0" width="40" height="460" fill="url(#vr-corner)"/>
    <polygon points="0,640 200,480 1200,480 1200,800 0,800" fill="#39426A"/>
    <g clip-path="url(#vr-floor)">${U.floor({ bands: [480, 502, 528, 560, 598, 642, 694, 756, 800], colors: ['#3E4872', '#39426A'], seam: '#2C3459', gap: [150, 140], rivets: '#56628F', seed: 11 })}</g>
    <rect x="0" y="480" width="1200" height="46" fill="url(#vr-floorAO)" clip-path="url(#vr-floor)"/>
    <polygon points="0,640 200,480 200,462 0,616" fill="#1F2850"/>
    <rect x="200" y="462" width="1000" height="18" fill="#1F2850"/>${leds}
    <polygon class="dayOnly" points="745,486 895,486 980,640 760,640" fill="#9FD8FF" opacity=".12"/>

    <!-- planet-uro over sengen -->
    <g class="sf-mobile">
      <path d="M425 0 V40 M345 42 V96 M400 42 V128 M460 42 V108 M510 42 V86" stroke="#8C97AA" stroke-width="1.6"/>
      <rect x="330" y="38" width="190" height="6" rx="3" fill="#C9D1DC"/>
      <circle cx="345" cy="110" r="15" fill="#4FA3E0"/><path d="M335 104 q6 -6 12 0 q4 6 -4 10 q-8 2 -8 -10Z M348 116 q6 -2 8 4" fill="#6CCB7A"/><path d="M345 125 A15 15 0 0 0 360 110 A20 20 0 0 1 345 125Z" fill="#3A86C4"/>
      <ellipse cx="400" cy="150" rx="38" ry="9" fill="none" stroke="#FFD08A" stroke-width="5"/>
      <circle cx="400" cy="150" r="22" fill="#FF8A3D"/><path d="M380 144 h40 M380 156 h40" stroke="#E06F24" stroke-width="4"/>
      <path d="M362 150 A38 9 0 0 0 438 150" fill="none" stroke="#FFD08A" stroke-width="5"/>
      <circle cx="460" cy="120" r="12" fill="#E0603D"/><circle cx="456" cy="116" r="3" fill="#C24E2F"/><circle cx="465" cy="124" r="2" fill="#C24E2F"/>
      <circle cx="510" cy="98" r="10" fill="#DDE3EC"/><circle cx="507" cy="95" r="2.5" fill="#B9C2D0"/><circle cx="513" cy="102" r="2" fill="#B9C2D0"/>
    </g>

    <!-- koøje -->
    <g class="win">
      <circle cx="820" cy="179" r="114" fill="#1F2850"/>
      <circle cx="820" cy="175" r="110" fill="#C9D1DC"/>
      <path d="M906 106 A110 110 0 0 1 820 285 A118 118 0 0 0 906 106Z" fill="#A9B3C2"/>
      <circle cx="820" cy="175" r="98" fill="#8C97AA"/>
      ${Array.from({ length: 12 }, (_, i) => { const a = i / 12 * Math.PI * 2; return `<circle cx="${(820 + Math.cos(a) * 104).toFixed(1)}" cy="${(175 + Math.sin(a) * 104).toFixed(1)}" r="3.2" fill="#6E7A90"/>`; }).join('')}
      <circle cx="820" cy="175" r="92" fill="url(#sf-space)"/>
      <g clip-path="url(#sf-port)">
        ${spaceStars}
        <g class="dayOnly">
          <circle cx="770" cy="300" r="120" fill="#4FA3E0"/>
          <path d="M680 230 q30 -22 64 -8 q20 14 -6 26 q-30 8 -58 -18Z M790 196 q28 -6 46 12 q-10 20 -40 10Z M720 262 q24 -4 40 12" fill="#6CCB7A"/>
          <path d="M700 214 q40 -12 80 0 M760 240 q30 -8 60 4" stroke="#FFFFFF" stroke-width="5" fill="none" stroke-linecap="round" opacity=".7"/>
          <circle cx="770" cy="300" r="122" fill="none" stroke="#9FD8FF" stroke-width="6" opacity=".55"/>
          <circle cx="878" cy="118" r="16" fill="#DDE3EC"/><circle cx="873" cy="113" r="4" fill="#B9C2D0"/><circle cx="884" cy="123" r="3" fill="#B9C2D0"/>
          <g class="sf-sat"><rect x="836" y="196" width="14" height="10" rx="2" fill="#C9D1DC"/><rect x="818" y="198" width="16" height="6" fill="#3FC1C9"/><rect x="852" y="198" width="16" height="6" fill="#3FC1C9"/></g>
        </g>
        <g class="nightOnly">
          <rect x="720" y="75" width="200" height="200" fill="url(#sf-spaceNight)"/>
          <circle cx="770" cy="150" r="50" fill="#A274F0" opacity=".35" filter="url(#vr-blur6)"/>
          <circle cx="800" cy="200" r="40" fill="#FF7AC8" opacity=".28" filter="url(#vr-blur6)"/>
          <circle cx="740" cy="210" r="30" fill="#3FC1C9" opacity=".25" filter="url(#vr-blur6)"/>
          ${spaceStars}
          <ellipse cx="862" cy="150" rx="40" ry="10" fill="none" stroke="#FFD08A" stroke-width="5"/>
          <circle cx="862" cy="150" r="24" fill="#FF8A3D"/><path d="M842 144 h40 M842 156 h40" stroke="#E06F24" stroke-width="4"/>
          <path d="M822 150 A40 10 0 0 0 902 150" fill="none" stroke="#FFD08A" stroke-width="5"/>
          <path class="sf-shoot" d="M740 110 L790 130" stroke="url(#sf-trail)" stroke-width="3" stroke-linecap="round"/>
        </g>
      </g>
      <path d="M752 120 A92 92 0 0 1 830 84" stroke="#FFFFFF" stroke-width="8" fill="none" stroke-linecap="round" opacity=".22"/>
    </g>`;

  const bgGlows = `
    <rect class="nightGlow" x="200" y="282" width="1000" height="26" fill="#3FC1C9" filter="url(#vr-blur6)"/>
    <polygon class="nightGlow" points="0,380 200,282 200,308 0,410" fill="#3FC1C9" filter="url(#vr-blur6)"/>
    ${starGlow}
    <circle class="nightGlow" cx="820" cy="175" r="150" fill="url(#vr-purple)" opacity=".6"/>`;

  const css = `
  .vr .sf-mobile{transform-origin:425px 0px;animation:sf-sway 7s ease-in-out infinite}
  @keyframes sf-sway{0%,100%{transform:rotate(-2deg)}50%{transform:rotate(2deg)}}
  .vr .sf-sat{animation:sf-drift 16s linear infinite}
  @keyframes sf-drift{from{transform:translate(-30px,20px)}to{transform:translate(40px,-30px)}}
  .vr .sf-shoot{animation:sf-shoot 5s linear infinite;opacity:0}
  @keyframes sf-shoot{0%,70%{opacity:0;transform:translate(0,0)}75%{opacity:1}90%{opacity:0;transform:translate(70px,28px)}100%{opacity:0}}
  .it-sf-bed .sf-flames{opacity:0;transition:opacity .2s;transform-box:fill-box;transform-origin:100% 50%}
  .it-sf-bed.on .sf-flames{opacity:1;animation:sf-flick .18s ease-in-out infinite alternate}
  @keyframes sf-flick{from{transform:scaleX(.85)}to{transform:scaleX(1.1)}}
  .it-sf-bed.on .v-side,.it-sf-bed.on .v-front{animation:sf-shake .1s linear 12}
  @keyframes sf-shake{25%{transform:translate(1.5px,-1px)}75%{transform:translate(-1.5px,1px)}}
  .it-sf-bed .sf-pw{fill:#3FC1C9;transition:fill .2s}.it-sf-bed.on .sf-pw{fill:#E6FDFF}
  .it-sf-desk .sf-scr{opacity:0;transition:opacity .25s}.it-sf-desk.on .sf-scr{opacity:1}
  .it-sf-desk .sf-sweep{transform-origin:-30px -243px;animation:sf-rot 2.4s linear infinite}
  @keyframes sf-rot{to{transform:rotate(360deg)}}
  .it-sf-desk.on .sf-btn{animation:sf-blink 1.2s steps(2) infinite}
  @keyframes sf-blink{50%{opacity:.35}}
  .it-sf-robot .sf-on{opacity:0}.it-sf-robot.on .sf-on{opacity:1}.it-sf-robot.on .sf-off{opacity:0}
  .it-sf-robot .sf-armR{transform-origin:30px -62px;transition:transform .3s cubic-bezier(.3,1.6,.5,1)}
  .it-sf-robot.on .sf-armR{transform:rotate(-120deg);animation:sf-wave .5s ease-in-out .3s 4 alternate}
  @keyframes sf-wave{from{transform:rotate(-120deg)}to{transform:rotate(-150deg)}}
  .it-sf-robot .sf-ant{fill:#FF8A3D;transition:fill .2s}.it-sf-robot.on .sf-ant{fill:#FFE08A}
  .it-sf-telescope .sf-tube{transform-origin:0px -118px}
  .it-sf-lamp .sf-glass{fill:#5A42B0;transition:fill .3s}.it-sf-lamp.on .sf-glass{fill:#9C7BF0}
  .it-sf-lamp .sf-blob{transform-box:fill-box}
  .it-sf-lamp.on .sf-blob{animation:sf-lava 5s ease-in-out infinite alternate}
  .it-sf-lamp.on .sf-blob:nth-child(2){animation-duration:6.5s;animation-delay:-2s}
  .it-sf-lamp.on .sf-blob:nth-child(3){animation-duration:4.2s;animation-delay:-1s}
  @keyframes sf-lava{from{transform:translateY(0) scale(1)}to{transform:translateY(-120px) scale(.8,1.15)}}`;

  /* ---------- ting ---------- */
  const portholes = [-120, -50, 20, 90].map(x => `<circle cx="${x}" cy="-66" r="15" fill="#A9B3C2"/><circle class="sf-pw" fill="#3FC1C9" cx="${x}" cy="-66" r="10"/><circle cx="${x - 3}" cy="-69" r="3" fill="#E6FDFF"/>`).join('');
  const duvetStars = [[-50, -160], [10, -150], [70, -164], [120, -146], [-20, -136], [40, -132], [100, -128]].map(([x, y], i) => i % 3 === 2 ? `<circle cx="${x}" cy="${y}" r="5" fill="#FF8A3D"/>` : `<use href="#sf-star" transform="translate(${x} ${y}) scale(.55)" fill="#E8FFB0"/>`).join('');

  const bedSide = `
    <rect x="-150" y="-26" width="40" height="26" rx="6" fill="#A9B3C2"/><rect x="90" y="-26" width="40" height="26" rx="6" fill="#A9B3C2"/>
    <path d="M-150 -150 L-206 -212 Q-218 -222 -222 -206 L-204 -150Z" fill="#E06F24"/>
    <g class="sf-flames" opacity="0"><path d="M-226 -128 Q-280 -110 -304 -92 Q-280 -74 -226 -56 Q-250 -92 -226 -128Z" fill="#FF8A3D"/><path d="M-226 -116 Q-262 -104 -274 -92 Q-262 -80 -226 -68 Q-240 -92 -226 -116Z" fill="#FFD36B"/></g>
    <path d="M-200 -130 L-228 -138 V-46 L-200 -54Z" fill="#8C97AA"/><path d="M-228 -92 V-46 L-200 -54 V-92Z" fill="#6E7A90"/>
    <path d="M-200 -150 H110 Q200 -150 232 -92 Q200 -32 110 -32 H-200 Q-206 -32 -206 -40 V-142 Q-206 -150 -200 -150Z" fill="#F2F5FA"/>
    <path d="M-206 -92 H232 Q200 -32 110 -32 H-200 Q-206 -32 -206 -40Z" fill="#DCE2EC"/>
    <path d="M150 -146 Q206 -140 232 -92 Q206 -44 150 -38 Q170 -92 150 -146Z" fill="#FF8A3D"/>
    <path d="M232 -92 Q206 -44 150 -38 Q164 -64 166 -92Z" fill="#E06F24"/>
    <rect x="-206" y="-108" width="358" height="12" fill="#3FC1C9"/>
    ${portholes}
    <text class="noflip" x="-178" y="-58" font-family="Outfit, Fredoka, sans-serif" font-weight="600" font-size="18" fill="#2E3A6E">R-7</text>
    <path d="M-160 -36 L-218 0 H-188 L-138 -36Z" fill="#FF8A3D"/><path d="M-188 0 L-138 -36 H-150 L-200 0Z" fill="#E06F24"/>
    <rect x="-182" y="-170" width="322" height="26" rx="12" fill="#E8ECF5"/>
    <path d="M-176 -170 Q-180 -198 -152 -198 L-112 -196 Q-98 -194 -100 -176 Q-102 -166 -114 -166 L-166 -166 Q-174 -166 -176 -170Z" fill="#FFFFFF"/>
    <path d="M-174 -168 Q-140 -174 -101 -172 Q-104 -166 -114 -166 L-166 -166Z" fill="#DCE2EC"/>
    <ellipse cx="-136" cy="-206" rx="14" ry="12" fill="#B6E35A"/><path d="M-142 -216 L-148 -230 M-130 -216 L-124 -230" stroke="#94C23C" stroke-width="3" stroke-linecap="round"/>
    <circle cx="-148" cy="-231" r="3.5" fill="#FF8A3D"/><circle cx="-124" cy="-231" r="3.5" fill="#FF8A3D"/>
    <circle cx="-141" cy="-207" r="3" fill="#1B2142"/><circle cx="-131" cy="-207" r="3" fill="#1B2142"/>
    <path d="M-90 -178 Q20 -186 140 -176 Q150 -174 150 -164 L150 -118 Q125 -110 100 -118 Q75 -110 50 -118 Q25 -110 0 -118 Q-25 -110 -50 -118 Q-75 -110 -90 -122Z" fill="#33417A"/>
    <path d="M-91 -140 Q30 -132 150 -140 L150 -118 Q125 -110 100 -118 Q75 -110 50 -118 Q25 -110 0 -118 Q-25 -110 -50 -118 Q-75 -110 -90 -122Z" fill="#2A3668"/>
    <path d="M-90 -178 Q-98 -150 -90 -122 Q-78 -120 -72 -124 Q-78 -150 -72 -180Z" fill="#4A5A9A"/>
    ${duvetStars}`;

  const bedFront = `
    <path d="M-80 -60 L-150 0 H-114 L-50 -40Z" fill="#FF8A3D"/><path d="M80 -60 L150 0 H114 L50 -40Z" fill="#E06F24"/>
    <rect x="-60" y="-26" width="120" height="26" rx="6" fill="#A9B3C2"/>
    <circle cx="0" cy="-104" r="100" fill="#F2F5FA"/>
    <path d="M-100 -104 A100 100 0 0 0 100 -104 Q0 -84 -100 -104Z" fill="#DCE2EC"/>
    <circle cx="0" cy="-104" r="72" fill="none" stroke="#3FC1C9" stroke-width="12"/>
    <circle cx="0" cy="-104" r="46" fill="#FF8A3D"/><path d="M-46 -104 A46 46 0 0 0 46 -104 Q0 -94 -46 -104Z" fill="#E06F24"/>
    <circle cx="-12" cy="-118" r="12" fill="#FFB27A"/>
    <path d="M-86 -212 H86 Q98 -212 100 -200 L106 -186 H-106 L-100 -200 Q-98 -212 -86 -212Z" fill="#E8ECF5"/>
    <path d="M-76 -214 Q-80 -236 -54 -236 H-16 Q-6 -234 -8 -220 Q-10 -210 -20 -210 H-66 Q-74 -210 -76 -214Z M76 -214 Q80 -236 54 -236 H16 Q6 -234 8 -220 Q10 -210 20 -210 H66 Q74 -210 76 -214Z" fill="#FFFFFF"/>
    <ellipse cx="0" cy="-238" rx="12" ry="10" fill="#B6E35A"/><circle cx="-4" cy="-239" r="2.5" fill="#1B2142"/><circle cx="4" cy="-239" r="2.5" fill="#1B2142"/>
    <path d="M-80 -206 H80 L104 -180 Q78 -170 52 -178 Q26 -170 0 -178 Q-26 -170 -52 -178 Q-78 -170 -104 -180Z" fill="#33417A"/>
    <path d="M-104 -180 Q-78 -170 -52 -178 Q-26 -170 0 -178 Q26 -170 52 -178 Q78 -170 104 -180 L100 -186 H-100Z" fill="#2A3668"/>
    <use href="#sf-star" transform="translate(-40 -194) scale(.5)" fill="#E8FFB0"/><use href="#sf-star" transform="translate(30 -196) scale(.5)" fill="#E8FFB0"/><circle cx="-4" cy="-190" r="4" fill="#FF8A3D"/>`;

  const deskSide = `
    <rect x="-132" y="-150" width="24" height="146" rx="4" fill="#2A3668"/><rect x="108" y="-150" width="24" height="146" rx="4" fill="#222B55"/>
    <rect x="-140" y="-8" width="40" height="8" rx="3" fill="#8C97AA"/><rect x="100" y="-8" width="40" height="8" rx="3" fill="#8C97AA"/>
    <path d="M-120 -146 H120 L110 -96 Q108 -90 102 -90 H-102 Q-108 -90 -110 -96Z" fill="#33417A"/>
    <path d="M60 -146 H120 L110 -96 Q108 -90 102 -90 H56Z" fill="#2A3668"/>
    <g class="sf-btn"><circle cx="-80" cy="-126" r="7" fill="#FF8A3D"/></g><g class="sf-btn" style="animation-delay:-.4s"><circle cx="-58" cy="-126" r="7" fill="#B6E35A"/></g>
    <g class="sf-btn" style="animation-delay:-.8s"><circle cx="-36" cy="-126" r="7" fill="#3FC1C9"/></g><g class="sf-btn" style="animation-delay:-.2s"><circle cx="-14" cy="-126" r="7" fill="#E0603D"/></g>
    <rect x="-86" y="-110" width="80" height="6" rx="3" fill="#1B2142"/><rect x="-70" y="-113" width="10" height="12" rx="2" fill="#C9D1DC"/>
    <rect x="12" y="-134" width="40" height="8" rx="4" fill="#1B2142"/><rect x="12" y="-118" width="40" height="8" rx="4" fill="#1B2142"/><rect x="34" y="-136" width="8" height="12" rx="2" fill="#C9D1DC"/><rect x="18" y="-120" width="8" height="12" rx="2" fill="#C9D1DC"/>
    <path d="M-142 -170 H142 Q148 -170 146 -164 L140 -146 H-140 L-146 -164 Q-148 -170 -142 -170Z" fill="#C9D1DC"/>
    <path d="M-140 -152 H140 L140 -146 H-140Z" fill="#A9B3C2"/>
    <rect x="-8" y="-200" width="16" height="32" fill="#8C97AA"/><ellipse cx="0" cy="-170" rx="30" ry="5" fill="#8C97AA"/>
    <rect x="-74" y="-294" width="148" height="102" rx="12" fill="#C9D1DC"/><rect x="30" y="-294" width="44" height="102" rx="12" fill="#A9B3C2"/><rect x="-74" y="-294" width="104" height="102" rx="12" fill="#C9D1DC"/>
    <rect x="-64" y="-284" width="128" height="82" rx="6" fill="#121833"/>
    <g class="sf-scr">
      <circle cx="-30" cy="-243" r="31" fill="#0F3A40"/>
      <circle cx="-30" cy="-243" r="20" fill="none" stroke="#3FC1C9" stroke-width="1.5" opacity=".6"/><circle cx="-30" cy="-243" r="10" fill="none" stroke="#3FC1C9" stroke-width="1.5" opacity=".6"/>
      <path d="M-61 -243 H1 M-30 -274 V-212" stroke="#3FC1C9" stroke-width="1" opacity=".4"/>
      <g class="sf-sweep"><path d="M-30 -243 L-30 -274 A31 31 0 0 1 -4 -259Z" fill="#3FC1C9" opacity=".45"/></g>
      <circle cx="-16" cy="-256" r="3" fill="#B6E35A"/><circle cx="-42" cy="-232" r="2.5" fill="#B6E35A"/>
      <text class="noflip" x="32" y="-246" text-anchor="middle" font-family="Outfit, Fredoka, sans-serif" font-weight="600" font-size="15" fill="#B6E35A">6·7=42</text>
      <rect x="10" y="-232" width="44" height="5" rx="2.5" fill="#26305C"/><rect x="10" y="-232" width="30" height="5" rx="2.5" fill="#FF8A3D"/>
      <rect x="10" y="-222" width="44" height="5" rx="2.5" fill="#26305C"/><rect x="10" y="-222" width="38" height="5" rx="2.5" fill="#3FC1C9"/>
    </g>
    <ellipse cx="92" cy="-172" rx="18" ry="5" fill="#8C97AA"/><rect x="89" y="-200" width="6" height="28" rx="3" fill="#6E7A90"/><circle cx="92" cy="-202" r="9" fill="#E0603D"/><circle cx="89" cy="-205" r="3" fill="#FF9C80"/>
    <path d="M-112 -172 Q-104 -210 -96 -172Z" fill="#F2F5FA"/><path d="M-112 -172 L-118 -168 V-172Z M-96 -172 L-90 -168 V-172Z" fill="#FF8A3D"/><circle cx="-104" cy="-188" r="3" fill="#3FC1C9"/>`;

  const chairSide = `
    <path d="M-46 -8 L0 -20 L46 -8" stroke="#8C97AA" stroke-width="7" fill="none" stroke-linecap="round" stroke-linejoin="round"/>
    <circle cx="-46" cy="-6" r="7" fill="#1B2142"/><circle cx="46" cy="-6" r="7" fill="#1B2142"/><circle cx="0" cy="-8" r="6" fill="#26305C"/>
    <rect x="-5" y="-76" width="10" height="58" fill="#A9B3C2"/>
    <path d="M24 -96 Q34 -170 28 -236 Q28 -252 44 -252 Q60 -252 60 -236 Q64 -170 52 -96Z" fill="#FF8A3D"/>
    <path d="M52 -96 Q64 -170 60 -236 Q60 -252 50 -251 Q54 -170 40 -96Z" fill="#E06F24"/>
    <path d="M38 -232 Q42 -170 36 -112" stroke="#3FC1C9" stroke-width="6" fill="none" stroke-linecap="round"/>
    <rect x="30" y="-276" width="34" height="24" rx="10" fill="#33417A"/>
    <path d="M-50 -94 Q-52 -74 -36 -72 H38 Q52 -72 52 -86 V-94Z" fill="#E06F24"/>
    <rect x="-52" y="-104" width="104" height="18" rx="9" fill="#FF8A3D"/>
    <path d="M-30 -104 V-126 H20 V-104" stroke="#8C97AA" stroke-width="6" fill="none" stroke-linecap="round" stroke-linejoin="round"/>
    <rect x="-36" y="-132" width="60" height="10" rx="5" fill="#33417A"/>`;
  const chairFront = `
    <path d="M-50 -6 L0 -20 L50 -6 M-28 -2 L0 -20 L28 -2" stroke="#8C97AA" stroke-width="7" fill="none" stroke-linecap="round" stroke-linejoin="round"/>
    <circle cx="-50" cy="-5" r="7" fill="#1B2142"/><circle cx="50" cy="-5" r="7" fill="#1B2142"/><circle cx="-28" cy="-1" r="6" fill="#26305C"/><circle cx="28" cy="-1" r="6" fill="#26305C"/>
    <rect x="-5" y="-80" width="10" height="62" fill="#A9B3C2"/>
    <path d="M-46 -96 Q-52 -200 -40 -244 Q-36 -258 0 -258 Q36 -258 40 -244 Q52 -200 46 -96Z" fill="#FF8A3D"/>
    <path d="M20 -257 Q36 -256 40 -244 Q52 -200 46 -96 H28 Q36 -180 20 -257Z" fill="#E06F24"/>
    <path d="M-18 -240 V-110 M18 -240 V-110" stroke="#3FC1C9" stroke-width="6" stroke-linecap="round"/>
    <rect x="-26" y="-286" width="52" height="26" rx="11" fill="#33417A"/>
    <rect x="-66" y="-136" width="16" height="44" rx="6" fill="#8C97AA"/><rect x="50" y="-136" width="16" height="44" rx="6" fill="#6E7A90"/>
    <rect x="-70" y="-142" width="24" height="10" rx="5" fill="#33417A"/><rect x="46" y="-142" width="24" height="10" rx="5" fill="#2A3668"/>
    <path d="M-54 -110 H54 Q60 -110 60 -102 V-90 Q60 -78 48 -78 H-48 Q-60 -78 -60 -90 V-102 Q-60 -110 -54 -110Z" fill="#FF8A3D"/>
    <path d="M-60 -92 Q-60 -78 -48 -78 H48 Q60 -78 60 -92Z" fill="#E06F24"/>`;

  const robot = `
    <rect x="-36" y="-24" width="72" height="24" rx="12" fill="#1B2142"/>
    <circle cx="-22" cy="-12" r="6" fill="#8C97AA"/><circle cx="0" cy="-12" r="6" fill="#8C97AA"/><circle cx="22" cy="-12" r="6" fill="#8C97AA"/>
    <path d="M-30 -62 Q-46 -58 -48 -40" stroke="#A9B3C2" stroke-width="7" fill="none" stroke-linecap="round"/><circle cx="-48" cy="-37" r="6" fill="#8C97AA"/>
    <rect x="-30" y="-80" width="60" height="58" rx="12" fill="#C9D1DC"/>
    <path d="M14 -80 H18 Q30 -80 30 -68 V-34 Q30 -22 18 -22 H14Z" fill="#A9B3C2"/>
    <rect x="-17" y="-70" width="34" height="24" rx="5" fill="#2E3A6E"/>
    <circle cx="-8" cy="-62" r="3.5" fill="#B6E35A"/><circle cx="2" cy="-62" r="3.5" fill="#FF8A3D"/><circle cx="12" cy="-62" r="3.5" fill="#3FC1C9" class="sf-on" opacity="0"/>
    <rect x="-10" y="-54" width="20" height="4" rx="2" fill="#3FC1C9"/>
    <g class="sf-armR"><path d="M30 -62 Q46 -58 48 -40" stroke="#A9B3C2" stroke-width="7" fill="none" stroke-linecap="round"/><circle cx="48" cy="-37" r="6" fill="#8C97AA"/></g>
    <rect x="-6" y="-90" width="12" height="12" fill="#8C97AA"/>
    <rect x="-40" y="-124" width="8" height="18" rx="3" fill="#FF8A3D"/><rect x="32" y="-124" width="8" height="18" rx="3" fill="#E06F24"/>
    <rect x="-34" y="-140" width="68" height="52" rx="14" fill="#E6EBF2"/>
    <path d="M18 -140 H20 Q34 -140 34 -126 V-102 Q34 -88 20 -88 H18Z" fill="#C9D1DC"/>
    <rect x="-24" y="-130" width="48" height="32" rx="8" fill="#1B2142"/>
    <g class="sf-off"><circle cx="-10" cy="-115" r="5" fill="#3FC1C9"/><circle cx="10" cy="-115" r="5" fill="#3FC1C9"/><path d="M-5 -105 H5" stroke="#3FC1C9" stroke-width="2.5" stroke-linecap="round"/></g>
    <g class="sf-on" opacity="0"><path d="M-15 -112 Q-10 -120 -5 -112 M5 -112 Q10 -120 15 -112" stroke="#B6E35A" stroke-width="3" fill="none" stroke-linecap="round"/><path d="M-7 -106 Q0 -100 7 -106" stroke="#B6E35A" stroke-width="2.5" fill="none" stroke-linecap="round"/></g>
    <path d="M0 -140 V-158" stroke="#8C97AA" stroke-width="3"/><circle class="sf-ant" fill="#FF8A3D" cx="0" cy="-162" r="6"/>`;

  const telescope = `
    <path d="M0 -110 L-42 -2 M0 -110 L42 -2 M0 -110 L6 -2" stroke="#8C97AA" stroke-width="6" stroke-linecap="round"/>
    <path d="M-22 -56 H22" stroke="#6E7A90" stroke-width="4" stroke-linecap="round"/>
    <g class="sf-tube"><g transform="rotate(28 0 -118)">
      <rect x="-80" y="-132" width="130" height="26" rx="6" fill="#F2F5FA"/><rect x="-80" y="-118" width="130" height="12" rx="6" fill="#DCE2EC"/>
      <rect x="-94" y="-137" width="20" height="36" rx="5" fill="#33417A"/><ellipse cx="-94" cy="-119" rx="4" ry="16" fill="#3FC1C9"/>
      <rect x="-34" y="-132" width="8" height="26" fill="#FF8A3D"/>
      <rect x="-40" y="-146" width="46" height="10" rx="5" fill="#C9D1DC"/><rect x="-28" y="-138" width="6" height="8" fill="#8C97AA"/>
      <rect x="48" y="-126" width="22" height="14" rx="3" fill="#2E3A6E"/>
    </g></g>
    <circle cx="0" cy="-114" r="9" fill="#2E3A6E"/>`;

  const lamp = `
    <path d="M-32 0 L-20 -44 H20 L32 0Z" fill="#A9B3C2"/><path d="M8 -44 H20 L32 0 H14Z" fill="#8C97AA"/>
    <rect x="-24" y="-52" width="48" height="10" rx="4" fill="#C9D1DC"/>
    <path class="sf-glass" fill="#5A42B0" d="M-20 -52 Q-36 -150 -16 -214 H16 Q36 -150 20 -52Z"/>
    <g class="sf-blobs">
      <ellipse class="sf-blob" cx="-4" cy="-74" rx="13" ry="11" fill="#FF7AC8"/>
      <ellipse class="sf-blob" cx="6" cy="-92" rx="9" ry="8" fill="#FF9AD8"/>
      <ellipse class="sf-blob" cx="-6" cy="-108" rx="7" ry="7" fill="#FF7AC8"/>
    </g>
    <path d="M6 -206 Q22 -150 14 -60" stroke="#FFFFFF" stroke-width="4" fill="none" opacity=".25" stroke-linecap="round"/>
    <path d="M-16 -214 H16 L11 -234 H-11Z" fill="#A9B3C2"/><rect x="-6" y="-240" width="12" height="8" rx="3" fill="#8C97AA"/>`;

  const rug = `
    <ellipse cx="0" cy="0" rx="186" ry="54" fill="none" stroke="#94C23C" stroke-width="14"/>
    <ellipse cx="0" cy="-2" rx="186" ry="54" fill="none" stroke="#B6E35A" stroke-width="10"/>
    <ellipse cx="0" cy="0" rx="130" ry="40" fill="#E0603D"/>
    <path d="M-130 0 A130 40 0 0 0 130 0 Q0 24 -130 0Z" fill="#C24E2F"/>
    <ellipse cx="-50" cy="-10" rx="18" ry="6" fill="#F07A55"/><ellipse cx="30" cy="8" rx="24" ry="7" fill="#B84528"/><ellipse cx="70" cy="-14" rx="12" ry="4" fill="#F07A55"/><ellipse cx="-80" cy="12" rx="10" ry="3.5" fill="#B84528"/>`;

  const fox = `
    <g class="tail">
      <path d="M22 -16 C72 -8 100 -52 86 -96 C79 -116 58 -120 52 -102 C66 -72 52 -40 16 -40Z" fill="#F28C38"/>
      <path d="M22 -16 C72 -8 100 -52 86 -96 C92 -60 72 -26 30 -26Z" fill="#DE7429"/>
      <path d="M86 -96 C79 -116 58 -120 52 -102 C56 -94 60 -88 60 -80 C72 -82 81 -87 86 -96Z" fill="#FFF1DC"/>
    </g>
    <ellipse cx="0" cy="-96" rx="50" ry="18" fill="#2A3668"/>
    <g class="breathe">
      <path d="M-44 -6 C-52 -50 -40 -96 0 -100 C40 -96 52 -50 44 -6Z" fill="#33417A"/>
      <path d="M18 -96 C40 -86 52 -50 44 -6 H24 C32 -36 32 -70 18 -96Z" fill="#2A3668"/>
      <rect x="-44" y="-20" width="88" height="12" rx="6" fill="#2A3668"/>
      <ellipse cx="0" cy="-52" rx="22" ry="6" fill="none" stroke="#FFD36B" stroke-width="3"/>
      <circle cx="0" cy="-52" r="12" fill="#FF8A3D"/><path d="M-22 -52 A22 6 0 0 0 22 -52" fill="none" stroke="#FFD36B" stroke-width="3"/>
      <use href="#sf-star" transform="translate(-26 -76) scale(.45)" fill="#B6E35A"/><use href="#sf-star" transform="translate(28 -34) scale(.4)" fill="#3FC1C9"/>
      <path d="M-8 -94 V-74 M8 -94 V-76" stroke="#F2F5FA" stroke-width="3" stroke-linecap="round"/>
      <ellipse cx="-22" cy="-12" rx="20" ry="11" fill="#1B2142"/><ellipse cx="22" cy="-12" rx="20" ry="11" fill="#141A38"/>
      <path d="M-48 0 Q-50 -16 -34 -18 L-20 -18 Q-10 -18 -10 -8 V0Z" fill="#F2F5FA"/><rect x="-50" y="-5" width="41" height="6" rx="3" fill="#A9B3C2"/><path d="M-40 -12 L-24 -14" stroke="#3FC1C9" stroke-width="3" stroke-linecap="round"/>
      <path d="M48 0 Q50 -16 34 -18 L20 -18 Q10 -18 10 -8 V0Z" fill="#DCE2EC"/><rect x="9" y="-5" width="41" height="6" rx="3" fill="#A9B3C2"/><path d="M40 -12 L24 -14" stroke="#3FC1C9" stroke-width="3" stroke-linecap="round"/>
      <rect x="-44" y="-44" width="20" height="10" rx="5" fill="#2A3668"/><rect x="24" y="-44" width="20" height="10" rx="5" fill="#222B55"/>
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
        <g class="eye"><ellipse cx="-24" cy="-129" rx="8" ry="10.5" fill="#2B2340"/><circle cx="-21" cy="-133" r="3.2" fill="#FFFFFF"/></g>
        <g class="eye"><ellipse cx="24" cy="-129" rx="8" ry="10.5" fill="#2B2340"/><circle cx="27" cy="-133" r="3.2" fill="#FFFFFF"/></g>
      </g>
      <ellipse cx="-41" cy="-108" rx="10" ry="6" fill="#FF9EC4" opacity=".7"/><ellipse cx="41" cy="-108" rx="10" ry="6" fill="#FF9EC4" opacity=".7"/>
      <path d="M-9 -115 Q0 -121 9 -115 Q4 -105 0 -104 Q-4 -105 -9 -115Z" fill="#2B2340"/>
      <path d="M-9 -97 Q-4 -93 0 -98 Q4 -93 9 -97" stroke="#2B2340" stroke-width="3" fill="none" stroke-linecap="round"/>
      <path d="M-62 -152 Q0 -174 62 -152" stroke="#1B2142" stroke-width="8" fill="none" stroke-linecap="round"/>
      <circle cx="-22" cy="-164" r="14" fill="#C9D1DC"/><circle cx="-22" cy="-164" r="9.5" fill="#3FC1C9"/><circle cx="-25" cy="-167" r="3" fill="#E6FDFF"/>
      <circle cx="22" cy="-164" r="14" fill="#A9B3C2"/><circle cx="22" cy="-164" r="9.5" fill="#2A9BA3"/><circle cx="19" cy="-167" r="3" fill="#E6FDFF"/>
    </g>`;

  Vaerelse.registerTheme({
    id: 'scifi', name: 'Sci-fi', price: 200, desc: 'Rumstation med raketseng, robot og udsigt til rummet.',
    colors: ['#2E3A6E', '#3FC1C9', '#FF8A3D', '#B6E35A'], night: { color: '#151A4C', opacity: .5 }, wallBlock: [[700, 55, 940, 300], [325, 0, 525, 178]],
    defs, room, bgGlows, css,
    items: [
      { id: 'sf-rug', name: 'Planettæppe', cat: 'Tæpper', price: 35, flat: true, flip: false, w: 190, start: [640, 690], side: rug, tap: [{ kind: 'boing', k: .4 }] },
      { id: 'sf-lamp', name: 'Lavalampe', cat: 'Lamper', price: 40, w: 40, shadow: [42, 9], start: [128, 612], side: lamp, tap: [{ kind: 'toggle' }], glows: [{ ox: 0, oy: -130, r: 190, grad: 'purple' }] },
      { id: 'sf-bed', name: 'Raketseng', cat: 'Senge', price: 90, w: 230, wFront: 120, shadow: [220, 16], shadowFront: 120, start: [440, 622], side: bedSide, front: bedFront, tap: [{ kind: 'toggle', f: 180 }, { kind: 'float', chars: ['3', '2', '1'], h: 230, color: '#FF8A3D', f: 160 }], glows: [{ ox: -262, oy: -92, r: 140, grad: 'warm', day: .5, oxFront: 0, oyFront: -20 }] },
      { id: 'sf-desk', name: 'Kommandopult', cat: 'Borde', price: 80, w: 150, shadow: [150, 13], start: [1050, 560], side: deskSide, tap: [{ kind: 'toggle' }], glows: [{ ox: 0, oy: -243, r: 150, grad: 'teal', day: .25 }] },
      { id: 'sf-chair', name: 'Kaptajnstol', cat: 'Stole', price: 45, startFlip: true, w: 56, wFront: 62, shadow: [60, 10], shadowFront: 62, start: [985, 655], side: chairSide, front: chairFront, tap: [{ kind: 'spin' }] },
      { id: 'sf-robot', name: 'Robotven', cat: 'Legetøj', price: 50, w: 50, shadow: [48, 9], start: [800, 640], side: robot, tap: [{ kind: 'toggle', f: 1200 }, { kind: 'boing', k: .5 }], glows: [{ ox: 0, oy: -162, r: 50, grad: 'warm', day: .5 }] },
      { id: 'sf-telescope', name: 'Teleskop', cat: 'Legetøj', price: 45, w: 60, shadow: [56, 10], start: [700, 545], side: telescope, tap: [{ kind: 'wiggle', sel: '.sf-tube', deg: 6, f: 700 }] },
      { id: 'sf-rocketposter', name: 'Raketplakat', cat: 'Væg', price: 35, wall: true, w: 64, h: 96, start: [1052, 161], side: wRocket, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'sf-solarmap', name: 'Solsystem-kort', cat: 'Væg', price: 40, wall: true, w: 78, h: 64, start: [78, 215], side: wSolar, tap: [{ kind: 'boing', k: .2 }] },
      { id: 'sf-fox', name: 'Rum-ræven', cat: 'Ræven', price: 0, fox: true, w: 70, shadow: [64, 12], shadowX: 4, start: [610, 700], side: fox, tap: [{ kind: 'jump', chars: ['★', '★'], color: '#3FC1C9', tune: [784, 988, 1175] }] }
    ]
  });
})();
