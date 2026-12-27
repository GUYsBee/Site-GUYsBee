(function () {
  'use strict';

  const root = document.documentElement;
  root.classList.add('gbp-js');

  const $ = (sel, ctx) => (ctx || document).querySelector(sel);
  const $$ = (sel, ctx) => Array.from((ctx || document).querySelectorAll(sel));
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)');
  const finePointer = window.matchMedia('(pointer: fine)');
  const src = (img, full) => `assets/screens/${img}${full ? '-full' : ''}.webp`;
  const norm = t => t.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();

  function el(tag, attrs, ...children) {
    const node = document.createElement(tag);
    for (const [key, value] of Object.entries(attrs || {})) {
      if (key === 'class') node.className = value;
      else if (key === 'text') node.textContent = value;
      else if (key.startsWith('on')) node.addEventListener(key.slice(2), value);
      else if (value !== false && value != null) node.setAttribute(key, value === true ? '' : value);
    }
    node.append(...children.filter(Boolean));
    return node;
  }

  const inView = (node, callback, options) =>
    new IntersectionObserver(entries => entries.forEach(e => callback(e.isIntersecting, e.target)), options).observe(node);

  /* Inventaire à plat */
  const screens = [];
  const views = [];
  window.GB_GROUPS.forEach(group => group.screens.forEach(screen => {
    screen.group = group;
    screen.first = views.length;
    screens.push(screen);
    screen.views.forEach(view => views.push(Object.assign(view, { screen })));
  }));

  const viewTitle = view => view.screen.views.length > 1 ? `${view.screen.label} — ${view.label}` : view.screen.label;
  const lightItem = view => ({ title: viewTitle(view), image: src(view.img, !view.popup && !view.noFull), phone: false });

  /* Navigation */
  const burger = $('.gbp-burger');
  const links = $('.gbp-links');
  const setMenu = open => {
    burger.setAttribute('aria-expanded', String(open));
    links.classList.toggle('is-open', open);
  };
  burger.addEventListener('click', () => setMenu(burger.getAttribute('aria-expanded') !== 'true'));
  links.addEventListener('click', e => { if (e.target.closest('a')) setMenu(false); });

  const sections = $$('.gbp-section');
  let currentSection = sections[0];
  sections.forEach(section => inView(section, visible => {
    if (!visible) return;
    currentSection = section;
    $$('a', links).forEach(a => a.setAttribute('aria-current', String(a.hash === `#${section.id}`)));
    updateHud();
  }, { rootMargin: '-50% 0px -49% 0px' }));

  /* Titre animé */
  let charIndex = 0;
  $$('.gbp-word').forEach(line => {
    const words = line.textContent.split(' ');
    line.textContent = '';
    words.forEach((word, n) => {
      const group = el('span', { class: 'gbp-nowrap' });
      [...word].forEach(char => {
        const span = el('span', { class: 'gbp-char', text: char });
        span.style.setProperty('--i', charIndex++);
        group.append(span);
      });
      line.append(n ? ' ' : '', group);
    });
  });

  /* Apparitions au défilement */
  const revealer = new IntersectionObserver(entries => entries.forEach(entry => {
    if (!entry.isIntersecting) return;
    entry.target.classList.add('is-in');
    revealer.unobserve(entry.target);
    // Après l'arrivée, les survols ne doivent plus subir le décalage.
    setTimeout(() => entry.target.style.removeProperty('--i'), 1600);
  }), { threshold: 0.08 });
  $$('[data-reveal]').forEach(node => {
    const siblings = $$(':scope > [data-reveal]', node.parentElement);
    node.style.setProperty('--i', siblings.indexOf(node));
    revealer.observe(node);
  });

  /* Chiffres calculés depuis l'inventaire */
  const figures = [views.filter(v => !v.popup).length, screens.length - 1, views.filter(v => v.popup).length, window.GB_IDEAS.length, 2];
  const figureLabels = ['pages et sous-pages', 'entrées dans le menu', 'fenêtres d’édition', 'idées à activer en un clic', 'langues : français et anglais'];
  $$('.gbp-stat-list li').forEach((item, i) => {
    const value = $('strong', item);
    value.dataset.count = figures[i];
    value.textContent = figures[i];
    $('span', item).textContent = figureLabels[i];
  });
  inView($('.gbp-stat-list'), (visible, list) => {
    if (!visible || list.dataset.done || reduced.matches) return;
    list.dataset.done = '1';
    const start = performance.now();
    const tick = now => {
      const t = Math.min(1, (now - start) / 1500);
      $$('strong', list).forEach(s => { s.textContent = Math.round(s.dataset.count * (1 - Math.pow(1 - t, 4))); });
      if (t < 1) requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }, { threshold: 0.4 });

  /* Ruche animée de l'accueil */
  (function hive() {
    const canvas = $('.gbp-hive');
    const ctx = canvas.getContext('2d');
    const hero = $('#accueil');
    const cells = [];
    const bees = [];
    let width = 0, height = 0, mouseX = 0, mouseY = 0, running = false, visible = true;

    const seeded = i => { const x = Math.sin(i * 91.7) * 43758.5453; return x - Math.floor(x); };
    for (let i = 0; i < 46; i++) cells.push({ x: seeded(i), y: seeded(i + 100), r: 10 + seeded(i + 200) * 48, depth: .2 + seeded(i + 300), fill: seeded(i + 400) > .72 });
    for (let i = 0; i < 4; i++) bees.push({ phase: i * 1.7, speed: .00022 + i * .00005, rx: .3 + seeded(i + 9) * .18, ry: .18 + seeded(i + 19) * .2 });

    function resize() {
      const ratio = Math.min(window.devicePixelRatio || 1, 2);
      width = hero.clientWidth;
      height = hero.clientHeight;
      canvas.width = width * ratio;
      canvas.height = height * ratio;
      ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
      draw(performance.now());
    }

    function hexagon(x, y, r) {
      ctx.beginPath();
      for (let a = 0; a < 6; a++) {
        const angle = Math.PI / 3 * a - Math.PI / 2;
        ctx[a ? 'lineTo' : 'moveTo'](x + r * Math.cos(angle), y + r * Math.sin(angle));
      }
      ctx.closePath();
    }

    function bee(x, y, angle, time) {
      ctx.save();
      ctx.translate(x, y);
      ctx.rotate(angle);
      const flap = Math.abs(Math.sin(time * .045));
      ctx.fillStyle = 'rgba(255,255,255,.55)';
      ctx.beginPath(); ctx.ellipse(-1, -6 - flap * 2, 4, 6 * (.45 + flap * .55), -.5, 0, Math.PI * 2); ctx.fill();
      ctx.beginPath(); ctx.ellipse(4, -6 - flap * 2, 4, 6 * (.45 + flap * .55), .5, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#ffca31';
      ctx.beginPath(); ctx.ellipse(0, 0, 9, 6, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#2b2118';
      ctx.fillRect(-4, -5.5, 2.6, 11);
      ctx.fillRect(1, -6, 2.6, 12);
      ctx.beginPath(); ctx.arc(9, 0, 3.6, 0, Math.PI * 2); ctx.fill();
      ctx.restore();
    }

    function draw(time) {
      ctx.clearRect(0, 0, width, height);
      cells.forEach(cell => {
        const drift = (cell.y * height - time * .012 * cell.depth) % (height + 120);
        const y = (drift < -60 ? drift + height + 120 : drift) + mouseY * 30 * cell.depth;
        const x = cell.x * width + mouseX * 40 * cell.depth;
        hexagon(x, y, cell.r * cell.depth);
        if (cell.fill) { ctx.fillStyle = `rgba(245,183,0,${.05 + cell.depth * .05})`; ctx.fill(); }
        ctx.strokeStyle = `rgba(255,224,160,${.06 + cell.depth * .1})`;
        ctx.lineWidth = 1.2;
        ctx.stroke();
      });
      bees.forEach(b => {
        const t = time * b.speed + b.phase;
        const at = s => [width * (.5 + b.rx * Math.sin(s) + .12 * Math.sin(s * 2.3)), height * (.5 + b.ry * Math.cos(s * 1.4) + .1 * Math.sin(s * 3.1))];
        const [x, y] = at(t);
        const [nx, ny] = at(t + .02);
        bee(x, y, Math.atan2(ny - y, nx - x), time);
      });
    }

    function loop(time) {
      if (!visible || document.hidden || reduced.matches) { running = false; return; }
      draw(time);
      requestAnimationFrame(loop);
    }
    const start = () => { if (!running && visible && !reduced.matches) { running = true; requestAnimationFrame(loop); } };

    hero.addEventListener('pointermove', e => {
      if (reduced.matches || !finePointer.matches) return;
      mouseX = e.clientX / width - .5;
      mouseY = e.clientY / height - .5;
      hero.style.setProperty('--mx', mouseX.toFixed(3));
      hero.style.setProperty('--my', mouseY.toFixed(3));
    });
    inView(hero, v => { visible = v; start(); });
    document.addEventListener('visibilitychange', start);
    window.addEventListener('resize', resize);
    resize();
  })();

  /* Boutons aimantés et cartes inclinables */
  $$('.gbp-magnetic').forEach(button => {
    button.addEventListener('pointermove', e => {
      if (reduced.matches || !finePointer.matches) return;
      const box = button.getBoundingClientRect();
      button.style.setProperty('--tx', `${(e.clientX - box.left - box.width / 2) * .18}px`);
      button.style.setProperty('--ty', `${(e.clientY - box.top - box.height / 2) * .3}px`);
    });
    button.addEventListener('pointerleave', () => {
      button.style.removeProperty('--tx');
      button.style.removeProperty('--ty');
    });
  });
  function tilt(node) {
    node.addEventListener('pointermove', e => {
      if (reduced.matches || !finePointer.matches) return;
      const box = node.getBoundingClientRect();
      node.style.setProperty('--ry', `${((e.clientX - box.left) / box.width - .5) * 12}deg`);
      node.style.setProperty('--rx', `${(.5 - (e.clientY - box.top) / box.height) * 12}deg`);
    });
    node.addEventListener('pointerleave', () => {
      node.style.removeProperty('--rx');
      node.style.removeProperty('--ry');
    });
  }

  /* Visionneuse */
  const box = $('.gbp-lightbox');
  const boxImg = $('img', box);
  const boxScroll = $('.gbp-light-scroll', box);
  let boxList = [];
  let boxIndex = 0;
  function showLight(index) {
    boxIndex = (index + boxList.length) % boxList.length;
    const item = boxList[boxIndex];
    $('h2', box).textContent = item.title;
    boxImg.src = item.image;
    boxImg.alt = `Capture : ${item.title}`;
    boxScroll.classList.toggle('is-phone', item.phone);
    boxScroll.scrollTop = 0;
  }
  function openLight(list, index) {
    stopAutoplay();
    boxList = list;
    showLight(index);
    box.showModal();
  }
  $('.gbp-light-close').addEventListener('click', () => box.close());
  $('.gbp-light-prev').addEventListener('click', () => showLight(boxIndex - 1));
  $('.gbp-light-next').addEventListener('click', () => showLight(boxIndex + 1));
  box.addEventListener('click', e => { if (e.target === box) box.close(); });

  /* Site public : défilement horizontal */
  const track = $('.gbp-track');
  const pin = $('.gbp-pin');
  const siteItems = window.GB_SITE.map(([img, title]) => ({ title, image: src(img, img === 'site-accueil'), phone: false }));
  window.GB_SITE.forEach(([img, title, desc], i) => {
    track.append(el('li', { class: 'gbp-page' },
      el('button', { type: 'button', onclick: () => openLight(siteItems, i), 'aria-label': `Agrandir la page ${title}` },
        el('figure', {}, el('img', { src: src(img), alt: '', loading: 'lazy' })),
        el('strong', { text: title }),
        el('span', { text: desc }))));
  });

  let travel = 0;
  function measurePin() {
    const isStatic = reduced.matches || window.innerWidth < 900 || window.innerHeight < 620;
    pin.classList.toggle('is-static', isStatic);
    travel = isStatic ? 0 : Math.max(0, track.scrollWidth - window.innerWidth);
    if (isStatic) pin.style.removeProperty('--pin-h');
    else pin.style.setProperty('--pin-h', `${travel + window.innerHeight}px`);
  }

  function onScroll() {
    const max = root.scrollHeight - window.innerHeight;
    root.style.setProperty('--progress', max > 0 ? (window.scrollY / max).toFixed(4) : 0);
    if (!reduced.matches) $('#accueil').style.setProperty('--hero-scroll', Math.min(1, window.scrollY / window.innerHeight).toFixed(3));
    if (!travel) return;
    const x = Math.min(travel, Math.max(0, -pin.getBoundingClientRect().top));
    track.style.setProperty('--track-x', `${-x}px`);
    const centre = window.innerWidth / 2;
    $$('.gbp-page', track).forEach(page => {
      const offset = (page.offsetLeft + page.offsetWidth / 2 - x - centre) / window.innerWidth;
      const clamped = Math.max(-1, Math.min(1, offset));
      page.style.setProperty('--angle', `${(-clamped * 18).toFixed(2)}deg`);
      page.style.setProperty('--scale', (1 - Math.abs(clamped) * .14).toFixed(3));
    });
  }
  window.addEventListener('scroll', onScroll, { passive: true });
  window.addEventListener('resize', () => { measurePin(); onScroll(); });
  window.addEventListener('load', () => { measurePin(); onScroll(); });
  measurePin();
  onScroll();

  /* Anatomie */
  const anatomyTabs = $('.gbp-anatomy-tabs');
  const spots = $('.gbp-spots');
  const legend = $('.gbp-legend');
  const anatomyImg = $('.gbp-anatomy-img');
  let spotIndex = 0;
  let anatomyTimer = 0;
  let anatomyTouched = false;

  function selectSpot(index, user) {
    if (user) { anatomyTouched = true; clearInterval(anatomyTimer); }
    spotIndex = index;
    $$('.gbp-spot', spots).forEach((b, i) => { b.classList.toggle('is-active', i === index); b.setAttribute('aria-pressed', String(i === index)); });
    $$('button', legend).forEach((b, i) => { b.classList.toggle('is-active', i === index); b.setAttribute('aria-pressed', String(i === index)); });
  }

  function showAnatomy(n) {
    const data = window.GB_ANATOMY[n];
    $$('button', anatomyTabs).forEach((b, i) => { b.setAttribute('aria-selected', String(i === n)); b.tabIndex = i === n ? 0 : -1; });
    anatomyImg.src = src(data.img);
    anatomyImg.alt = `Capture : ${data.label.toLowerCase()} avec des points repères`;
    anatomyImg.classList.remove('gbp-anatomy-swap');
    void anatomyImg.offsetWidth;
    anatomyImg.classList.add('gbp-anatomy-swap');
    spots.textContent = '';
    legend.textContent = '';
    data.spots.forEach(([x, y, title, text], i) => {
      const spot = el('button', { type: 'button', class: 'gbp-spot', 'aria-label': `${i + 1}. ${title}`, onclick: () => selectSpot(i, true), onpointerenter: () => selectSpot(i, true), text: String(i + 1) });
      spot.style.setProperty('--x', `${x}%`);
      spot.style.setProperty('--y', `${y}%`);
      spot.style.setProperty('--i', i);
      spots.append(spot);
      legend.append(el('li', {}, el('button', { type: 'button', onclick: () => selectSpot(i, true) },
        el('b', { text: String(i + 1) }), el('strong', { text: title }), el('p', { text }))));
    });
    selectSpot(0);
  }

  window.GB_ANATOMY.forEach((data, i) => anatomyTabs.append(el('button', {
    type: 'button', role: 'tab', text: data.label, onclick: () => { anatomyTouched = false; showAnatomy(i); cycleAnatomy(); }
  })));
  function cycleAnatomy() {
    clearInterval(anatomyTimer);
    if (anatomyTouched || reduced.matches) return;
    anatomyTimer = setInterval(() => selectSpot((spotIndex + 1) % $$('.gbp-spot', spots).length), 2600);
  }
  showAnatomy(0);
  inView($('.gbp-anatomy-grid'), visible => visible ? cycleAnatomy() : clearInterval(anatomyTimer), { threshold: .3 });

  /* Explorateur d'administration */
  const menu = $('.gbp-menu');
  const menuList = $('.gbp-menu-list');
  const stage = $('.gbp-stage');
  const shotImg = $('.gbp-shot-img');
  const shot = $('.gbp-shot');
  const viewTabs = $('.gbp-views');
  const elements = $('.gbp-elements');
  const search = $('.gbp-search-input');
  const autoplayButton = $('.gbp-autoplay');
  const groupNodes = new Map();
  const itemNodes = new Map();
  let current = 0;
  let query = '';
  let playTimer = 0;

  const label = text => el('p', { class: 'gbp-menu-label', text });
  const item = screen => {
    const subs = screen.views.filter(v => !v.popup).length - 1;
    const button = el('button', { type: 'button', class: 'gbp-item', onclick: () => chooseScreen(screen) },
      el('span', { text: screen.label }),
      subs > 0 ? el('small', { text: `+${subs}`, title: `${subs} sous-page(s)` }) : null);
    itemNodes.set(screen, button);
    return el('li', {}, button);
  };

  function setGroup(node, open) {
    node.classList.toggle('is-open', open);
    $(':scope > button', node).setAttribute('aria-expanded', String(open));
  }

  window.GB_GROUPS.forEach(group => {
    if (group.id === 'porte' || group.id === 'quotidien' || group.id === 'carte') {
      menuList.append(label(group.label), el('ul', {}, ...group.screens.map(item)));
      return;
    }
    if (group.id === 'avant') menuList.append(label('Rubriques'));
    const id = `gbp-group-${group.id}`;
    const node = el('div', { class: 'gbp-group' },
      el('button', { type: 'button', class: 'gbp-group-toggle', 'aria-expanded': 'false', 'aria-controls': id, text: group.label, onclick: () => setGroup(node, !node.classList.contains('is-open')) }),
      el('div', { class: 'gbp-group-body', id }, el('ul', {}, ...group.screens.map(item))));
    groupNodes.set(group, node);
    menuList.append(node);
  });

  function chooseScreen(screen) {
    stopAutoplay();
    const match = query && screen.views.findIndex(v => matches(v.sections.concat(v.actions, v.fields, v.label).join(' ')));
    show(screen.first + (match > 0 ? match : 0));
    if (window.innerWidth <= 900) {
      toggleMenu(false);
      stage.scrollIntoView({ behavior: reduced.matches ? 'auto' : 'smooth' });
    }
  }

  const matches = text => norm(text).includes(query);

  function renderElements(view) {
    elements.textContent = '';
    let order = 0;
    [['Sections', view.sections, 'sections'], ['Boutons et actions', view.actions, 'actions'], ['Champs et réglages', view.fields, 'fields']].forEach(([title, list, kind]) => {
      if (!list.length) return;
      const ul = el('ul');
      list.forEach(text => {
        const li = el('li', { text, class: query && matches(text) ? 'is-match' : null });
        li.style.setProperty('--i', order++);
        ul.append(li);
      });
      elements.append(el('div', { class: `gbp-element gbp-element-${kind}` }, el('h4', { text: `${title} (${list.length})` }), ul));
    });
  }

  function measurePan() {
    const overflow = shotImg.offsetHeight - shot.clientHeight;
    shot.style.setProperty('--pan', `${-Math.max(0, overflow)}px`);
    shot.style.setProperty('--pan-time', `${Math.max(1.5, overflow / 220).toFixed(1)}s`);
  }
  shotImg.addEventListener('load', measurePan);

  function render(index) {
    const view = views[index];
    const screen = view.screen;
    const crumb = $('.gbp-crumb');
    crumb.textContent = '';
    crumb.append('Administration › ', `${screen.group.label} › `, el('b', { text: screen.label }));
    $('.gbp-counter').textContent = `Écran ${index + 1} / ${views.length}`;
    $('.gbp-screen-title').textContent = screen.label;
    $('.gbp-screen-desc').textContent = screen.desc;
    $('.gbp-url').textContent = `guysbee.fr/Admin · ${viewTitle(view)}`;

    viewTabs.textContent = '';
    if (screen.views.length > 1) {
      screen.views.forEach((v, i) => viewTabs.append(el('button', {
        type: 'button', role: 'tab', class: v.popup ? 'is-popup' : null, text: v.label,
        'aria-selected': String(v === view), tabindex: v === view ? '0' : '-1',
        onclick: () => { stopAutoplay(); show(screen.first + i); }
      })));
    }

    shotImg.src = src(view.img, !view.popup && !view.noFull);
    shotImg.alt = `Capture de l’écran : ${viewTitle(view)}`;
    renderElements(view);

    itemNodes.forEach((button, s) => button.setAttribute('aria-current', s === screen ? 'page' : 'false'));
    const groupNode = groupNodes.get(screen.group);
    if (groupNode && !query) groupNodes.forEach(node => setGroup(node, node === groupNode));
    keepVisible(itemNodes.get(screen));
    [index + 1, index - 1].forEach(i => { const v = views[(i + views.length) % views.length]; new Image().src = src(v.img, !v.popup && !v.noFull); });
  }

  // Fait défiler le menu seul, sans déplacer la page.
  function keepVisible(button) {
    setTimeout(() => {
      const list = menuList.getBoundingClientRect();
      const item = button.getBoundingClientRect();
      if (item.top < list.top || item.bottom > list.bottom) {
        menuList.scrollBy({ top: item.top - list.top - list.height / 2, behavior: reduced.matches ? 'auto' : 'smooth' });
      }
    }, 320);
  }

  function show(index, instant) {
    current = (index + views.length) % views.length;
    const update = () => {
      stage.classList.remove('gbp-is-switching');
      render(current);
      void stage.offsetWidth;
      stage.classList.add('gbp-is-switching');
    };
    if (!instant && document.startViewTransition && !reduced.matches) document.startViewTransition(update);
    else update();
    $('.gbp-live').textContent = query || playTimer ? '' : viewTitle(views[current]);
  }

  $('.gbp-prev').addEventListener('click', () => { stopAutoplay(); show(current - 1); });
  $('.gbp-next').addEventListener('click', () => { stopAutoplay(); show(current + 1); });
  shot.addEventListener('click', () => openLight(views.map(lightItem), current));

  function toggleMenu(open) {
    menu.classList.toggle('is-open', open);
    $('.gbp-menu-toggle').setAttribute('aria-expanded', String(open));
  }
  $('.gbp-menu-toggle').addEventListener('click', () => toggleMenu(!menu.classList.contains('is-open')));

  search.addEventListener('input', () => {
    stopAutoplay();
    query = norm(search.value.trim());
    let first = null;
    let found = 0;
    screens.forEach(screen => {
      const text = [screen.label, screen.desc, screen.group.label]
        .concat(...screen.views.map(v => [v.label, ...v.sections, ...v.actions, ...v.fields])).join(' ');
      const ok = !query || matches(text);
      itemNodes.get(screen).parentElement.hidden = !ok;
      if (ok) { found++; first = first || screen; }
    });
    $$('.gbp-menu-label', menuList).forEach(node => { node.hidden = !!query; });
    groupNodes.forEach((node, group) => {
      const any = group.screens.some(s => !itemNodes.get(s).parentElement.hidden);
      node.hidden = !any;
      setGroup(node, query ? any : group === views[current].screen.group);
    });
    $('.gbp-menu-empty').hidden = found > 0;
    if (query) toggleMenu(true);
    if (!query) render(current);
    else if (first) {
      const match = first.views.findIndex(v => matches([v.label, ...v.sections, ...v.actions, ...v.fields].join(' ')));
      show(first.first + Math.max(0, match), true);
    }
    $('.gbp-live').textContent = query ? `${found} page(s) trouvée(s)` : '';
  });

  const PLAY_TIME = 3500;
  function stopAutoplay() {
    if (!playTimer) return;
    clearInterval(playTimer);
    playTimer = 0;
    stage.classList.remove('is-playing');
    autoplayButton.setAttribute('aria-pressed', 'false');
    $('.gbp-autoplay-icon').textContent = '▶';
    $('.gbp-autoplay-label').textContent = 'Visite automatique';
  }
  function startAutoplay() {
    if (query) { search.value = ''; search.dispatchEvent(new Event('input')); }
    stage.style.setProperty('--play-time', `${PLAY_TIME}ms`);
    stage.classList.add('is-playing');
    autoplayButton.setAttribute('aria-pressed', 'true');
    $('.gbp-autoplay-icon').textContent = '❚❚';
    $('.gbp-autoplay-label').textContent = 'Mettre en pause';
    playTimer = setInterval(() => show(current + 1), PLAY_TIME);
  }
  autoplayButton.addEventListener('click', () => {
    if (playTimer) stopAutoplay();
    else startAutoplay();
  });
  inView($('.gbp-explorer'), visible => { if (!visible) stopAutoplay(); });

  show(views.findIndex(v => v.img === 'dashboard'), true);

  function goTo(screenId) {
    const screen = screens.find(s => s.id === screenId);
    show(screen.first, true);
    $('#backoffice').scrollIntoView({ behavior: reduced.matches ? 'auto' : 'smooth' });
  }

  /* Mur de tous les écrans */
  const mosaic = $('.gbp-mosaic');
  const filters = $('.gbp-filters');
  function renderWall(groupId) {
    const list = views.filter(v => !groupId || v.screen.group.id === groupId);
    const items = list.map(lightItem);
    mosaic.textContent = '';
    list.forEach((view, i) => {
      const button = el('button', { type: 'button', onclick: () => openLight(items, i) },
        el('img', { src: src(view.img), alt: '', loading: 'lazy', width: 1200, height: 750 }),
        el('span', {}, el('strong', { text: view.screen.label }), el('small', { text: view.screen.views.length > 1 ? view.label : view.screen.group.label })));
      tilt(button);
      const li = el('li', { class: 'gbp-tile', 'data-reveal': true }, button);
      li.style.setProperty('--i', i % 8);
      mosaic.append(li);
      revealer.observe(li);
    });
    $$('button', filters).forEach(b => b.setAttribute('aria-pressed', String(b.dataset.group === (groupId || ''))));
  }
  [{ id: '', label: 'Tout' }, ...window.GB_GROUPS].forEach(group => filters.append(el('button', {
    type: 'button', 'data-group': group.id,
    text: `${group.label} (${views.filter(v => !group.id || v.screen.group.id === group.id).length})`,
    onclick: () => { renderWall(group.id); measurePin(); }
  })));
  renderWall('');

  /* Idées nouvelles */
  window.GB_IDEAS.forEach(([title, place, on, text], i) => {
    const button = el('button', { type: 'button', 'aria-pressed': 'false', onclick: () => button.setAttribute('aria-pressed', String(button.getAttribute('aria-pressed') !== 'true')) },
      el('span', { class: 'gbp-face gbp-face-front' },
        el('b', { text: String(i + 1).padStart(2, '0') }), el('strong', { text: title }),
        el('small', { text: place }),
        el('span', { class: `gbp-state${on ? ' is-on' : ''}`, text: on ? 'Activée' : 'À activer' })),
      el('span', { class: 'gbp-face gbp-face-back' }, el('b', { text: '⬡' }), el('span', { text })));
    const li = el('li', { class: 'gbp-card', 'data-reveal': true }, button);
    li.style.setProperty('--i', i % 5);
    $('.gbp-cards').append(li);
    revealer.observe(li);
  });

  /* Parcours du quotidien */
  const storyTabs = $('.gbp-story-tabs');
  const timeline = $('.gbp-timeline');
  function showStory(n) {
    $$('button', storyTabs).forEach((b, i) => { b.setAttribute('aria-selected', String(i === n)); b.tabIndex = i === n ? 0 : -1; });
    timeline.textContent = '';
    window.GB_STORIES[n].steps.forEach(([screenId, title, text], i) => {
      const screen = screens.find(s => s.id === screenId);
      const li = el('li', { class: 'gbp-step' },
        el('b', { text: String(i + 1) }), el('strong', { text: title }), el('p', { text }),
        el('button', { type: 'button', 'aria-label': `Voir l’écran ${screen.label}`, onclick: () => goTo(screenId) },
          el('img', { src: src(screen.views[0].img), alt: '', loading: 'lazy', width: 1200, height: 750 })));
      li.style.setProperty('--i', i);
      timeline.append(li);
    });
  }
  window.GB_STORIES.forEach((story, i) => storyTabs.append(el('button', { type: 'button', role: 'tab', text: story.label, onclick: () => showStory(i) })));
  showStory(0);

  $$('[role="tablist"]').forEach(list => list.addEventListener('keydown', e => {
    if (e.key !== 'ArrowRight' && e.key !== 'ArrowLeft') return;
    const tabs = $$('[role="tab"]', list);
    const index = tabs.indexOf(document.activeElement);
    if (index < 0) return;
    e.preventDefault();
    e.stopPropagation();
    const next = (index + (e.key === 'ArrowRight' ? 1 : -1) + tabs.length) % tabs.length;
    tabs[next].click();
    requestAnimationFrame(() => setTimeout(() => $$('[role="tab"]', list)[next].focus(), 50));
  }));

  $$('.gbp-phones figure').forEach(figure => {
    const img = $('img', figure);
    figure.addEventListener('click', () => openLight([{ title: $('figcaption', figure).textContent, image: img.getAttribute('src'), phone: true }], 0));
  });

  /* Mode présentation */
  const presentButton = $('.gbp-present');
  const hud = $('.gbp-hud');
  const wipe = $('.gbp-wipe');
  let moving = false;

  function updateHud() {
    if (hud.hidden) return;
    $('.gbp-hud-label').textContent = `${sections.indexOf(currentSection) + 1} / ${sections.length} · ${currentSection.dataset.title}`;
  }

  function jump(direction) {
    if (moving) return;
    // Dans la galerie horizontale, les flèches passent d'abord d'une page à l'autre.
    if (currentSection.id === 'site' && travel) {
      const top = pin.getBoundingClientRect().top;
      const x = -top;
      const stops = $$('.gbp-page', track).map(p => Math.max(0, Math.min(travel, p.offsetLeft + p.offsetWidth / 2 - window.innerWidth / 2)));
      const target = direction > 0 ? stops.find(s => s > x + 8) : stops.slice().reverse().find(s => s < x - 8);
      if (x > -8 && x < travel + 8 && target !== undefined) {
        window.scrollTo({ top: window.scrollY + top + target, behavior: reduced.matches ? 'auto' : 'smooth' });
        return;
      }
    }
    const next = sections[sections.indexOf(currentSection) + direction];
    if (!next) return;
    const anchor = next.id === 'backoffice' ? $('.gbp-office-tools') : next;
    const go = () => {
      const offset = anchor === next ? 0 : 16;
      window.scrollTo({ top: anchor.getBoundingClientRect().top + window.scrollY - offset, behavior: 'instant' });
    };
    if (reduced.matches) { go(); return; }
    moving = true;
    wipe.classList.add('is-running');
    setTimeout(go, 430);
    setTimeout(() => { wipe.classList.remove('is-running'); moving = false; }, 920);
  }

  function setPresenting(on) {
    root.classList.toggle('is-presenting', on);
    hud.hidden = !on;
    presentButton.setAttribute('aria-pressed', String(on));
    if (on) {
      updateHud();
      root.requestFullscreen?.().catch(() => {});
      $('.gbp-hud-next').focus({ preventScroll: true });
    } else if (document.fullscreenElement) {
      document.exitFullscreen();
    }
  }
  presentButton.addEventListener('click', () => setPresenting(!root.classList.contains('is-presenting')));
  document.addEventListener('fullscreenchange', () => { if (!document.fullscreenElement && root.classList.contains('is-presenting')) setPresenting(false); });
  $('.gbp-hud-prev').addEventListener('click', () => jump(-1));
  $('.gbp-hud-next').addEventListener('click', () => jump(1));

  document.addEventListener('keydown', e => {
    if (box.open) {
      if (e.key === 'ArrowRight') showLight(boxIndex + 1);
      if (e.key === 'ArrowLeft') showLight(boxIndex - 1);
      return;
    }
    if (e.key === 'Escape') {
      setMenu(false);
      if (root.classList.contains('is-presenting')) setPresenting(false);
      return;
    }
    if (e.target.matches('input, textarea, select') || e.altKey || e.ctrlKey || e.metaKey) return;
    const presenting = root.classList.contains('is-presenting');
    const inOffice = currentSection.id === 'backoffice';
    if (presenting && (e.key === 'ArrowRight' || e.key === 'PageDown')) { e.preventDefault(); jump(1); }
    else if (presenting && (e.key === 'ArrowLeft' || e.key === 'PageUp')) { e.preventDefault(); jump(-1); }
    else if ((presenting || e.target.closest?.('.gbp-explorer')) && inOffice && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
      e.preventDefault();
      stopAutoplay();
      show(current + (e.key === 'ArrowDown' ? 1 : -1));
    }
  });
})();
