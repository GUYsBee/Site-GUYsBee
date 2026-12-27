(() => {
    const section = document.querySelector('[data-gb-impact]');
    if (!section) return;

    const form = document.querySelector('form[data-gb-idea-form]');
    const content = section.querySelector('[data-gb-impact-content]');
    const error = section.querySelector('[data-gb-impact-error]');
    let view = section.querySelector('[data-gb-impact-view][aria-pressed="true"]')?.dataset.gbImpactView ?? 'saisie';
    let request;
    let timer;
    let fullZone = 0;
    let wasFull = false;

    // Le plein écran porte sur le conteneur : il survit à l'actualisation de l'aperçu.
    content.classList.toggle('gb-impact-can-full', Boolean(document.fullscreenEnabled));
    const zones = () => [...content.querySelectorAll('.gb-impact-zone')];

    function syncFullScreen() {
        const full = document.fullscreenElement === content;
        if (!full) content.classList.remove('gb-impact-solo');
        zones().forEach((zone, index) => zone.classList.toggle('gb-impact-focus', full && index === fullZone));
        for (const button of content.querySelectorAll('[data-gb-impact-solo]'))
            button.setAttribute('aria-pressed', String(content.classList.contains('gb-impact-solo')));
    }

    // La taille des cadres change : la zone présentée doit rester visible.
    function recenter() {
        requestAnimationFrame(() => {
            for (const frame of content.querySelectorAll('iframe')) {
                const doc = frame.contentDocument;
                const element = doc?.querySelector('.gb-apercu-ici, .gb-apercu-zone');
                if (element) show(doc, element);
            }
        });
    }

    document.addEventListener('fullscreenchange', () => {
        const full = document.fullscreenElement === content;
        if (!full && !wasFull) return;
        wasFull = full;
        syncFullScreen();
        recenter();
        zones()[fullZone]?.querySelector(full ? '[data-gb-impact-exit]' : '[data-gb-impact-full]')?.focus();
    });

    function whenLoaded(frame) {
        return new Promise(resolve => {
            const doc = frame.contentDocument;
            if (doc && doc.readyState === 'complete' && doc.URL !== 'about:blank') resolve(doc);
            else frame.addEventListener('load', () => resolve(frame.contentDocument), { once: true });
        });
    }

    // Les liens restent inactifs pour ne pas quitter la page présentée.
    function prepare(doc) {
        const link = doc.createElement('link');
        link.rel = 'stylesheet';
        link.href = section.dataset.stylesheet;
        const ready = new Promise(resolve => { link.onload = link.onerror = resolve; });
        doc.head.append(link);
        doc.addEventListener('click', event => {
            if (event.target.closest('a, button[type="submit"]')) event.preventDefault();
        }, true);
        doc.addEventListener('submit', event => event.preventDefault(), true);
        return ready;
    }

    function show(doc, element) {
        const scroll = () => {
            const win = doc.defaultView;
            win?.scrollTo({ top: element.getBoundingClientRect().top + win.scrollY - 110, behavior: 'instant' });
        };
        scroll();
        // Les images chargées à la demande peuvent décaler la page.
        setTimeout(scroll, 700);
    }

    function mark(element, label) {
        element.classList.add('gb-apercu-zone');
        element.dataset.gbApercu = label;
    }

    function pathTo(element) {
        const path = [];
        for (let node = element; node.parentElement && node.tagName !== 'MAIN'; node = node.parentElement)
            path.unshift(Array.prototype.indexOf.call(node.parentElement.children, node));
        return path;
    }

    function follow(main, path) {
        return path.reduce((node, index) => node?.children[index], main);
    }

    async function decorate(pair) {
        const [before, after] = await Promise.all(
            ['before', 'after'].map(kind => whenLoaded(pair.querySelector(`[data-gb-impact-frame="${kind}"]`))));
        await Promise.all([prepare(before), prepare(after)]);

        const target = after.querySelector(pair.dataset.gbImpactPair);
        if (!target) return;
        mark(target, pair.dataset.label);
        show(after, target);

        if (pair.dataset.edits === 'true') {
            const old = before.querySelector(pair.dataset.gbImpactPair);
            if (!old) return;
            mark(old, pair.dataset.oldLabel);
            old.classList.add('gb-apercu-ancien');
            show(before, old);
            return;
        }

        // Repère dans la page « avant » l'endroit exact où le bloc s'insère.
        const previous = target.previousElementSibling;
        const anchor = follow(before.querySelector('main'), pathTo(previous ?? target.parentElement));
        if (!anchor) return;
        const here = before.createElement('div');
        here.className = 'gb-apercu-ici';
        here.textContent = pair.dataset.oldLabel;
        if (previous) anchor.after(here);
        else anchor.prepend(here);
        show(before, here);
    }

    function decorateAll() {
        for (const pair of content.querySelectorAll('[data-gb-impact-pair]'))
            decorate(pair).catch(reason => console.warn(reason));
        for (const frame of content.querySelectorAll('[data-gb-impact-frame="single"]'))
            whenLoaded(frame).then(prepare);
    }

    async function refresh() {
        clearTimeout(timer);
        request?.abort();
        request = new AbortController();
        const current = request;
        const data = new FormData(form);
        data.set('vue', view);
        try {
            const response = await fetch(section.dataset.gbImpact, { method: 'POST', body: data, signal: current.signal });
            if (!response.ok || response.redirected) throw new Error(`Aperçu : HTTP ${response.status}`);
            const html = await response.text();
            if (current.signal.aborted) return;
            const focused = content.contains(document.activeElement) ? document.activeElement.dataset.gbImpactView : null;
            content.innerHTML = html;
            error.hidden = true;
            if (focused) content.querySelector(`[data-gb-impact-view="${focused}"]`)?.focus();
            syncFullScreen();
            decorateAll();
        } catch (reason) {
            if (current.signal.aborted) return;
            console.warn(reason);
            error.hidden = false;
        }
    }

    content.addEventListener('click', event => {
        if (event.target.closest('[data-gb-impact-full]')) {
            fullZone = zones().indexOf(event.target.closest('.gb-impact-zone'));
            content.requestFullscreen().catch(reason => console.warn(reason));
            return;
        }
        if (event.target.closest('[data-gb-impact-exit]')) {
            document.exitFullscreen();
            return;
        }
        if (event.target.closest('[data-gb-impact-solo]')) {
            content.classList.toggle('gb-impact-solo');
            syncFullScreen();
            recenter();
            return;
        }
        const button = event.target.closest('[data-gb-impact-view]');
        if (!button) return;
        view = button.dataset.gbImpactView;
        refresh();
    });

    function edited() {
        view = 'saisie';
        clearTimeout(timer);
        timer = setTimeout(refresh, 900);
    }
    form.addEventListener('input', edited);
    form.addEventListener('change', edited);

    decorateAll();
})();
