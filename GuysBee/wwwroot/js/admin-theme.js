// Page « Thème du site » : l'aperçu suit le texte du bandeau.
(function () {
    var timer = 0;

    function refresh() {
        var input = document.querySelector('[data-gb-theme-banner]');
        var frame = document.querySelector('[data-gb-theme-frame]');
        if (!input || !frame) return;
        var url = new URL(frame.getAttribute('src'), window.location.href);
        url.searchParams.set('apercuBandeau', input.value);
        var next = url.pathname + url.search;
        if (frame.getAttribute('src') === next) return;
        frame.setAttribute('src', next);
        document.querySelector('[data-gb-theme-open]').setAttribute('href', next);
    }

    document.addEventListener('input', function (event) {
        if (!event.target.hasAttribute('data-gb-theme-banner')) return;
        clearTimeout(timer);
        timer = setTimeout(refresh, 600);
    });

    document.addEventListener('click', function (event) {
        var button = event.target.closest('[data-gb-theme-suggestion]');
        if (!button) return;
        document.querySelector('[data-gb-theme-banner]').value = button.textContent.trim();
        refresh();
    });
})();
