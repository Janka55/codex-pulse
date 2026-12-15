const find = selector => document.querySelector(selector);
const all = selector => document.querySelectorAll(selector);
const repo = 'https://github.com/Janka55/codex-pulse';
const url = new URL(location.href);
const language = find('select');
const icons = {
  live: '<path d="M3 10v5"/><path d="M9 6v12"/><path d="M15 8v8"/><path d="M21 5v14"/>',
  shield: '<path d="m12 2 8 3v6q0 7-8 11-8-4-8-11V5zM8 11l3 3 5-5"/>',
  done: '<path d="m5 12 5 5L20 7"/>',
  offline: '<path d="m3 3 18 18M2 8l3-2m5-1q7-1 12 3M5 12l4-2m6 0 4 2M8 16q4-3 8 0m-4 4v-.1"/>',
  quota: '<path d="M4 19a10 10 0 1 1 16 0M12 13l5-6M6 12h1m10 0h1"/><circle cx="12" cy="13" r="1"/>',
  reply: '<path d="M4 18a10 10 0 1 1 5 3l-6 1zM9 9a3 3 0 1 1 4 3l-1 1m0 3v.1"/>'
};
let mode = 0, theme = 'dark', copy;

function initialLanguage() {
  const lang = url.searchParams.get('lang');
  if (Object.hasOwn(window.PULSE_COPY, lang)) return lang;
  for (const tag of navigator.languages) {
    if (/^zh/i.test(tag)) return /Hant|TW|HK|MO/i.test(tag) ? 'zh-TW' : 'zh-CN';
    const base = tag.split('-')[0];
    if (Object.hasOwn(window.PULSE_COPY, base)) return base;
  }
  return 'en';
}

function selectButton(group, index) {
  all(group + ' button').forEach((button, i) => button.setAttribute('aria-pressed', i === index));
}

function preview() {
  selectButton('.modes', mode);
  const states = mode === 1 ? ['offline', 'quota', 'reply'] : ['live', 'shield', 'done'];
  const edits = '<small>+37</small><small>−12</small>';
  find('.overlay').innerHTML = copy.previews[mode].map(([title, detail, time], i) => {
    const body = detail ? `<div class="detail"><span>${detail}</span>${i === 0 && mode === 0 ? edits : ''}</div>` : '';
    return `<div class="row ${states[i]} ${detail ? '' : 'private'}">
      <svg viewBox="0 0 24 24" aria-hidden="true">${icons[states[i]]}</svg>
      <div><div class="meta"><b>${title}</b><span>${time}</span></div>${body}</div>
    </div>`;
  }).join('');
}

function screenshot() {
  selectButton('.themes', theme === 'dark' ? 0 : 1);
  const path = `screenshots/${language.value}-${theme}.png`;
  find('figure a').href = path;
  find('figure img').src = path;
  find('figure img').alt = copy.shotAlt;
}

function render(lang) {
  language.value = lang;
  document.documentElement.lang = lang;
  copy = window.PULSE_COPY[lang];
  document.title = copy.title;
  find('meta[name=description]').content = copy.description;
  language.setAttribute('aria-label', copy.language);
  all('[data-text]').forEach(node => node.textContent = copy[node.dataset.text]);
  all('nav a').forEach((link, i) => link.textContent = copy.nav[i]);
  const space = /^(zh|ja)/.test(lang) ? '' : ' ';
  find('h1').innerHTML = copy.hero[0] + space + '<em>' + copy.hero[1] + '</em>';
  const suffix = lang === 'en' ? '' : '-' + lang;
  const download = repo + '/releases/latest/download/CodexPulse-Windows-x64' + suffix + '.zip';
  find('.primary').href = download;
  find('.guide').href = repo + '/blob/main/plugins/codex-pulse/README' + (lang === 'en' ? '' : '.' + lang) + '.md';
  find('.modes').setAttribute('aria-label', copy.preview);
  all('.modes span').forEach((span, i) => span.textContent = copy.modes[i]);
  find('.themes').setAttribute('aria-label', copy.gallery);
  preview();
  screenshot();
  find('.benefits').innerHTML = copy.features.map(([title, text], i) =>
    `<div><svg aria-hidden="true"><use href="#${['window', 'bell', 'lock'][i]}"/></svg>
     <h3>${title}</h3><p>${text}</p></div>`).join('');
  find('ol').innerHTML = copy.install.map(([title, text], i) =>
    `<li><h3>${i === 1 ? `<a href="${download}">${title} ↓</a>` : title}</h3><p>${text}</p></li>`).join('');
  find('#faq div').innerHTML = copy.faq.map(([question, answer]) =>
    `<details><summary>${question}</summary><p>${answer}</p></details>`).join('');
}

language.onchange = () => {
  render(language.value);
  url.searchParams.set('lang', language.value);
  url.hash = location.hash;
  history.replaceState(null, '', url);
};
all('.modes button').forEach((button, i) => button.onclick = () => {
  mode = i;
  preview();
});
all('.themes button').forEach((button, i) => button.onclick = () => {
  theme = i ? 'light' : 'dark';
  screenshot();
});
find('.cli button').onclick = async function () {
  try {
    await navigator.clipboard.writeText(find('pre').textContent);
    this.textContent = copy.copied;
    setTimeout(() => this.textContent = copy.copy, 1800);
  } catch {
    window.getSelection().selectAllChildren(find('pre'));
  }
};
render(initialLanguage());

// Draw the two bundles of fine curves only when the preview changes size.
function drawWaves() {
  const canvas = find('canvas');
  const w = canvas.clientWidth, h = canvas.clientHeight;
  const pixel = Math.min(devicePixelRatio, 2);
  canvas.width = w * pixel;
  canvas.height = h * pixel;
  const ctx = canvas.getContext('2d');
  ctx.scale(w / 1440 * pixel, h / 510 * pixel);
  ctx.globalCompositeOperation = 'lighter';
  for (const right of [false, true]) {
    ctx.save();
    if (right) { ctx.translate(1440, 0); ctx.scale(-1, 1); }
    const halo = ctx.createRadialGradient(260, 250, 0, 260, 250, 265);
    halo.addColorStop(0, '#0dcda522');
    halo.addColorStop(1, '#0dcda500');
    ctx.fillStyle = halo;
    ctx.fillRect(0, 0, 680, 510);
    for (let i = 0; i < 86; i++) {
      const t = i / 85;
      ctx.beginPath();
      const twist = Math.sin(t * Math.PI);
      if (right) {
        ctx.moveTo(-20, 326 - 196*t);
        ctx.bezierCurveTo(160, 465 - 505*t, 208 + 86*twist, 17 + 423*t, 435, 232 + 62*t);
        ctx.bezierCurveTo(560 - 47*twist, 350 - 138*t, 600, 248, 754, 262);
      } else {
        ctx.moveTo(-20, 151 + 131*t);
        ctx.bezierCurveTo(148, 85 + 311*t, 204 - 70*twist, 415 - 423*t, 414, 278 - 70*t);
        ctx.bezierCurveTo(540 + 42*twist, 196 + 184*t, 620, 279, 740, 265);
      }
      ctx.strokeStyle = t < .48 ? '#23dcaa' : '#57d9df';
      ctx.globalAlpha = .10 + Math.pow(Math.cos(t * Math.PI), 6) * .48;
      ctx.lineWidth = .82;
      ctx.stroke();
    }
    ctx.restore();
  }
}
new ResizeObserver(drawWaves).observe(find('canvas'));
