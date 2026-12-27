// Panneau « Voir le rendu » : la vraie page du site à côté du formulaire, rechargée après chaque enregistrement.
(function () {
    var panel = document.querySelector('[data-gb-preview-panel]');
    if (!panel) return;

    var frame = panel.querySelector('[data-gb-preview-frame]');
    var stage = panel.querySelector('[data-gb-preview-stage]');
    var status = panel.querySelector('[data-gb-preview-status]');
    var openLink = panel.querySelector('[data-gb-preview-open]');
    var wideScreen = window.matchMedia('(min-width: 1200px)');
    var pageUrl = null;
    var opener = null;

    function toggle() { return document.querySelector('[data-gb-preview-toggle]'); }

    function remember(key, value) {
        try { localStorage.setItem(key, value); } catch (e) { /* stockage refusé : l'état n'est pas retenu */ }
    }
    function recall(key) {
        try { return localStorage.getItem(key); } catch (e) { return null; }
    }

    function syncToggle() {
        var button = toggle();
        if (button) button.setAttribute('aria-expanded', panel.hidden ? 'false' : 'true');
    }

    // Sur petit écran le panneau couvre tout : le reste de la page n'est plus accessible au clavier.
    function syncLayout() {
        var covering = !panel.hidden && !wideScreen.matches;
        document.querySelectorAll('.gb-admin-main, .gb-sidebar').forEach(function (el) { el.inert = covering; });
        document.body.classList.toggle('gb-preview-open', !panel.hidden);
        fit();
    }

    function load(url) {
        status.textContent = status.dataset.loading;
        openLink.href = url;
        frame.src = url;
    }

    function open(url) {
        panel.hidden = false;
        load(url);
        syncLayout();
        syncToggle();
    }

    function close() {
        panel.hidden = true;
        frame.removeAttribute('src');
        syncLayout();
        syncToggle();
        remember('gbPreviewOpen', '0');
        var target = opener && document.contains(opener) ? opener : toggle();
        if (target) target.focus();
    }

    function reload() {
        try {
            if (frame.contentWindow.location.href !== 'about:blank') {
                status.textContent = status.dataset.loading;
                frame.contentWindow.location.reload();
                return;
            }
        } catch (e) { /* cadre parti sur un autre site */ }
        load(openLink.getAttribute('href'));
    }

    function setDevice(device) {
        panel.dataset.device = device;
        panel.querySelectorAll('[data-gb-preview-device]').forEach(function (b) {
            b.setAttribute('aria-pressed', b.dataset.gbPreviewDevice === device ? 'true' : 'false');
        });
        remember('gbPreviewDevice', device);
        fit();
    }

    // « Ordinateur » : page rendue en 1280 px de large puis réduite à la largeur disponible.
    function fit() {
        var wide = panel.dataset.device === 'wide';
        var scale = wide && stage.clientWidth ? Math.min(1, stage.clientWidth / 1280) : 1;
        stage.style.setProperty('--gb-preview-scale', scale);
    }

    function isSitePage(link) {
        if (link.origin !== location.origin || link.hasAttribute('download')) return false;
        return !/^\/(admin|uploads|media|lib|css|js)(\/|$)|\.[a-z0-9]{2,5}$/i.test(link.pathname);
    }

    document.addEventListener('click', function (e) {
        if (e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;

        var button = e.target.closest('[data-gb-preview-toggle]');
        if (button) {
            if (panel.hidden) {
                opener = button;
                pageUrl = button.dataset.url;
                open(pageUrl);
                remember('gbPreviewOpen', '1');
                panel.querySelector('[data-gb-preview-close]').focus({ preventScroll: true });
            } else {
                close();
            }
            return;
        }

        // Les liens « Voir » de l'écran s'ouvrent dans le panneau plutôt que dans un nouvel onglet.
        var link = e.target.closest('.gb-admin-main a[target="_blank"]');
        if (link && toggle() && isSitePage(link)) {
            e.preventDefault();
            opener = link;
            pageUrl = toggle().dataset.url;
            open(link.getAttribute('href'));
            panel.querySelector('[data-gb-preview-close]').focus({ preventScroll: true });
        }
    });

    panel.addEventListener('click', function (e) {
        var device = e.target.closest('[data-gb-preview-device]');
        if (device) setDevice(device.dataset.gbPreviewDevice);
        if (e.target.closest('[data-gb-preview-refresh]')) reload();
        if (e.target.closest('[data-gb-preview-close]')) close();
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && !panel.hidden && panel.contains(document.activeElement)) close();
    });

    frame.addEventListener('load', function () {
        status.textContent = '';
        try {
            var doc = frame.contentDocument;
            var here = frame.contentWindow.location;
            if (here.href !== 'about:blank') openLink.href = here.pathname + here.search;
            doc.addEventListener('keydown', function (e) { if (e.key === 'Escape') close(); });
        } catch (e) { /* cadre parti sur un autre site */ }
    });

    document.addEventListener('gb:content-replaced', function () {
        syncToggle();
        if (panel.hidden) return;
        var button = toggle();
        if (button && button.dataset.url !== pageUrl) {
            pageUrl = button.dataset.url;
            load(pageUrl);
        } else {
            reload();
        }
        syncLayout();
    });

    wideScreen.addEventListener('change', syncLayout);
    if (window.ResizeObserver) new ResizeObserver(fit).observe(stage);

    setDevice(recall('gbPreviewDevice') === 'wide' ? 'wide' : 'phone');
    // Rouvert d'office seulement s'il tient à côté du formulaire, pour ne pas le masquer sur téléphone.
    var initial = toggle();
    if (initial && recall('gbPreviewOpen') === '1' && wideScreen.matches) {
        pageUrl = initial.dataset.url;
        open(pageUrl);
    }
})();
