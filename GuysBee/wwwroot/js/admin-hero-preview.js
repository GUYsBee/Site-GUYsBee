// Aperçu réel du bandeau : la page d'accueil est rendue à la largeur d'un appareil, puis réduite.
(function () {
    var widths = { computer: 1440, tablet: 820, phone: 390 };

    function init() {
        var preview = document.querySelector('[data-gb-hero-preview]');
        if (!preview) return;

        var stage = preview.querySelector('.gb-hero-preview-stage');
        var frame = preview.querySelector('[data-gb-hero-frame]');
        var missing = preview.querySelector('[data-gb-hero-missing]');
        var captions = preview.querySelectorAll('[data-gb-hero-caption]');
        var current = 0;

        function page() {
            var doc = frame.contentDocument;
            return doc && doc.readyState === 'complete' && doc.querySelector('.gb-main') ? doc : null;
        }

        function fit() {
            var doc = page();
            if (!doc || !stage.clientWidth) return;
            var banner = doc.querySelector('[data-gb-hero]');
            missing.hidden = !!banner;
            stage.hidden = !banner;
            if (!banner) return;

            var box = banner.getBoundingClientRect();
            var scale = Math.min(1, stage.clientWidth / widths[stage.dataset.device]);
            stage.style.setProperty('--gb-hero-preview-scale', scale);
            stage.style.setProperty('--gb-hero-preview-top', (box.top + frame.contentWindow.scrollY) + 'px');
            stage.style.setProperty('--gb-hero-preview-height', (box.height * scale) + 'px');
        }

        function show(index) {
            var doc = page();
            if (!captions.length) return;
            current = (index + captions.length) % captions.length;
            captions.forEach(function (caption, i) { caption.hidden = i !== current; });
            if (!doc) return;
            doc.querySelectorAll('[data-gb-hero] .gb-hero-media').forEach(function (photo, i) {
                photo.classList.toggle('gb-hero-active', i === current);
                photo.setAttribute('aria-hidden', i === current ? 'false' : 'true');
            });
        }

        function ready() {
            var doc = page();
            if (!doc) return;
            show(current);
            fit();
            // Les polices et les images changent la hauteur après le chargement.
            new frame.contentWindow.ResizeObserver(fit).observe(doc.body);
        }

        preview.addEventListener('click', function (e) {
            var step = e.target.closest('[data-gb-hero-step]');
            if (step) show(current + parseInt(step.dataset.gbHeroStep, 10));

            var device = e.target.closest('[data-gb-hero-device]');
            if (!device) return;
            stage.dataset.device = device.dataset.gbHeroDevice;
            preview.querySelectorAll('[data-gb-hero-device]').forEach(function (button) {
                button.setAttribute('aria-pressed', button === device ? 'true' : 'false');
            });
            fit();
        });

        frame.addEventListener('load', ready);
        new ResizeObserver(fit).observe(stage);
        ready();
    }

    document.addEventListener('gb:content-replaced', init);
    init();
})();
