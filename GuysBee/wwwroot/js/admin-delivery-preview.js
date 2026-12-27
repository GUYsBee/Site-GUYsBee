// Aperçu des frais de livraison : recalculé à chaque frappe, sans enregistrer.
(function () {
    var timer = null;
    var request = 0;

    function compute() {
        var card = document.querySelector('[data-gb-delivery-preview]');
        if (!card) return;
        var form = card.closest('form');
        var current = ++request;
        var error = card.querySelector('[data-gb-delivery-error]');

        fetch(card.dataset.url, { method: 'POST', body: new FormData(form), credentials: 'same-origin' })
            .then(function (r) {
                if (!r.ok || r.redirected) throw new Error(r.status);
                return r.text();
            })
            .then(function (html) {
                if (current !== request) return;
                error.hidden = true;
                card.querySelector('[data-gb-delivery-result]').innerHTML = html;
            })
            .catch(function () {
                if (current === request) error.hidden = false;
            });
    }

    function schedule(e) {
        var card = document.querySelector('[data-gb-delivery-preview]');
        if (!card || e.target.form !== card.closest('form')) return;
        clearTimeout(timer);
        timer = setTimeout(compute, 400);
    }

    document.addEventListener('input', schedule);
    document.addEventListener('change', schedule);
    // « Entrée » dans le panier test recalcule au lieu d'enregistrer la boutique.
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && e.target.closest('[data-gb-delivery-preview]')) {
            e.preventDefault();
            compute();
        }
    });
    document.addEventListener('gb:content-replaced', compute);
    compute();
})();
