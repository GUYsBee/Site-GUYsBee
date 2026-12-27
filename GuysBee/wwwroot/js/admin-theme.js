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

    // Texte sombre ou clair, comme le calcule le serveur (ButtonColor.TextOn).
    function textOn(hex) {
        var luminance = [1, 3, 5].reduce(function (sum, at, i) {
            var c = parseInt(hex.substr(at, 2), 16) / 255;
            c = c <= .03928 ? c / 12.92 : Math.pow((c + .055) / 1.055, 2.4);
            return sum + c * [.2126, .7152, .0722][i];
        }, 0);
        if ((luminance + .05) / .0667 >= 4.5) return '#2b2118';
        return 1.05 / (luminance + .05) >= 4.5 ? '#ffffff' : '#000000';
    }

    document.addEventListener('input', function (event) {
        var form = event.target.closest('[data-gb-color-form]');
        if (!form) return;
        if (event.target.type === 'color') form.querySelector('input[value="custom"]').checked = true;
        var picked = form.querySelector('input[name="color"]:checked');
        if (!picked) return;
        var color = picked.value === 'custom' ? form.querySelector('input[name="custom"]').value : picked.value;
        form.querySelector('[data-gb-color-sample]').setAttribute('fill', color);
        form.querySelector('[data-gb-color-sample-text]').setAttribute('fill', textOn(color));
    });

    document.addEventListener('click', function (event) {
        var button = event.target.closest('[data-gb-theme-suggestion]');
        if (!button) return;
        document.querySelector('[data-gb-theme-banner]').value = button.textContent.trim();
        refresh();
    });
})();
