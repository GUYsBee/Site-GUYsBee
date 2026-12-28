function publicText(french, english) {
    return document.documentElement.lang === 'en' ? english : french;
}

document.addEventListener('DOMContentLoaded', function () {
    var header = document.querySelector('.gb-header');
    var menu = document.querySelector('#gb-nav > .gb-menu:first-child');
    if (!header || !menu) { return; }
    var desktop = window.matchMedia('(min-width: 861px)');

    function fitHeader() {
        header.classList.remove('gb-header-stacked');
        var first = menu.firstElementChild;
        if (desktop.matches && first && menu.lastElementChild.offsetTop > first.offsetTop) {
            header.classList.add('gb-header-stacked');
        }
    }

    fitHeader();
    window.addEventListener('resize', fitHeader);
    // Les polices et le logo chargés après coup changent la place disponible.
    window.addEventListener('load', fitHeader);
    if (document.fonts) { document.fonts.ready.then(fitHeader); }
});

document.addEventListener('DOMContentLoaded', function () {
    var toggle = document.querySelector('.gb-nav-toggle');
    var nav = document.getElementById('gb-nav');
    if (!toggle || !nav) { return; }
    var desktop = window.matchMedia('(min-width: 861px)');
    var items = Array.prototype.slice.call(nav.querySelectorAll('.gb-menu-item-parent'));

    document.documentElement.classList.add('gb-nav-ready');
    nav.classList.remove('gb-nav-open');
    toggle.setAttribute('aria-expanded', 'false');

    function alignSubmenu(item) {
        var submenu = item.querySelector('.gb-submenu');
        if (!submenu) { return; }
        submenu.classList.remove('gb-submenu-align-center', 'gb-submenu-align-end');
        var width = document.documentElement.clientWidth;
        var rect = submenu.getBoundingClientRect();
        if (rect.right > width - 12 || rect.left < 12) {
            var parentRect = item.getBoundingClientRect();
            submenu.classList.add(parentRect.left + parentRect.width / 2 < width / 2
                ? 'gb-submenu-align-center'
                : 'gb-submenu-align-end');
        }
    }

    function setSubmenu(item, open) {
        var link = item.querySelector('.gb-menu-link');
        if (!link) { return; }
        if (open) {
            items.forEach(function (other) {
                if (other !== item) { setSubmenu(other, false); }
            });
        }
        item.classList.toggle('gb-sub-open', open);
        link.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (!open) { item.dataset.gbSubPinned = 'false'; }
        if (open) { window.requestAnimationFrame(function () { alignSubmenu(item); }); }
    }

    function closeSubmenus(except) {
        items.forEach(function (item) {
            if (item !== except) { setSubmenu(item, false); }
        });
    }

    items.forEach(function (item) {
        var link = item.querySelector('.gb-menu-link');
        var submenu = item.querySelector('.gb-submenu');
        if (!link || !submenu) { return; }
        item.classList.remove('gb-sub-open');
        item.dataset.gbSubPinned = 'false';

        link.addEventListener('click', function (event) {
            if (!desktop.matches && item.dataset.gbSubPinned !== 'true') {
                event.preventDefault();
                setSubmenu(item, true);
                item.dataset.gbSubPinned = 'true';
            }
        });

        item.addEventListener('mouseenter', function () {
            if (desktop.matches) { setSubmenu(item, true); }
        });

        item.addEventListener('mouseleave', function () {
            if (desktop.matches && item.dataset.gbSubPinned !== 'true' && !item.contains(document.activeElement)) {
                setSubmenu(item, false);
            }
        });

        item.addEventListener('focusout', function () {
            window.setTimeout(function () {
                if (!item.contains(document.activeElement)) { setSubmenu(item, false); }
            }, 0);
        });

        function openAndFocus(event) {
            if (event.key !== 'ArrowDown') { return; }
            event.preventDefault();
            setSubmenu(item, true);
            item.dataset.gbSubPinned = 'true';
            var firstLink = submenu.querySelector('.gb-submenu-link');
            if (firstLink) { firstLink.focus(); }
        }
        link.addEventListener('keydown', openAndFocus);
    });

    toggle.addEventListener('click', function () {
        var open = nav.classList.toggle('gb-nav-open');
        toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (!open) { closeSubmenus(); }
    });

    document.addEventListener('click', function (event) {
        if (!nav.contains(event.target)) { closeSubmenus(); }
    });

    document.addEventListener('keydown', function (event) {
        if (event.key !== 'Escape') { return; }
        var item = items.find(function (candidate) { return candidate.classList.contains('gb-sub-open'); });
        if (!item) { return; }
        var link = item.querySelector('.gb-menu-link');
        setSubmenu(item, false);
        if (link) { link.focus(); }
    });

    desktop.addEventListener('change', function () {
        closeSubmenus();
        nav.classList.remove('gb-nav-open');
        toggle.setAttribute('aria-expanded', 'false');
    });
});

document.addEventListener('click', function (e) {
    var thumb = e.target.closest('.gb-photos-thumb');
    if (!thumb || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey) { return; }
    var box = thumb.closest('[data-gb-photos]');
    var main = box && box.querySelector('[data-gb-photos-main]');
    if (!main) { return; }
    e.preventDefault();
    main.srcset = thumb.getAttribute('data-srcset');
    main.src = thumb.getAttribute('data-src');
    main.alt = thumb.getAttribute('data-alt');
    box.querySelectorAll('.gb-photos-thumb').forEach(function (other) { other.removeAttribute('aria-current'); });
    thumb.setAttribute('aria-current', 'true');
});

document.addEventListener('DOMContentLoaded', function () {
    var gallery = document.querySelector('[data-gb-lightbox]');
    if (!gallery || !window.HTMLDialogElement) { return; }
    var images = Array.prototype.slice.call(gallery.querySelectorAll('img'));
    if (!images.length) { return; }

    var dialog = document.createElement('dialog');
    dialog.className = 'gb-lightbox';
    dialog.setAttribute('aria-label', publicText('Visionneuse de photos', 'Photo viewer'));
    dialog.innerHTML =
        '<button type="button" class="gb-lightbox-close" aria-label="' + publicText('Fermer', 'Close') + '">&times;</button>' +
        '<button type="button" class="gb-lightbox-nav gb-lightbox-prev" aria-label="' + publicText('Photo précédente', 'Previous photo') + '">&#8249;</button>' +
        '<figure class="gb-lightbox-figure"><img class="gb-lightbox-img" alt="" />' +
        '<figcaption class="gb-lightbox-caption"></figcaption></figure>' +
        '<button type="button" class="gb-lightbox-nav gb-lightbox-next" aria-label="' + publicText('Photo suivante', 'Next photo') + '">&#8250;</button>' +
        '<p class="gb-lightbox-count" aria-live="polite"></p>';
    document.body.appendChild(dialog);

    var big = dialog.querySelector('.gb-lightbox-img');
    var caption = dialog.querySelector('.gb-lightbox-caption');
    var count = dialog.querySelector('.gb-lightbox-count');
    var index = 0;

    function show(i) {
        index = (i + images.length) % images.length;
        var img = images[index];
        big.src = img.dataset.full || img.src;
        big.alt = img.alt;
        caption.textContent = img.dataset.caption || '';
        count.textContent = (index + 1) + ' / ' + images.length;
        var next = images[(index + 1) % images.length];
        if (next) { new Image().src = next.dataset.full || next.src; }
    }

    gallery.addEventListener('click', function (e) {
        var img = e.target.closest('img');
        if (!img) { return; }
        show(images.indexOf(img));
        dialog.showModal();
    });
    dialog.querySelector('.gb-lightbox-prev').addEventListener('click', function (e) { e.stopPropagation(); show(index - 1); });
    dialog.querySelector('.gb-lightbox-next').addEventListener('click', function (e) { e.stopPropagation(); show(index + 1); });
    dialog.querySelector('.gb-lightbox-close').addEventListener('click', function () { dialog.close(); });
    dialog.addEventListener('click', function (e) { if (e.target === dialog) { dialog.close(); } });
    dialog.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowLeft') { show(index - 1); }
        else if (e.key === 'ArrowRight') { show(index + 1); }
    });

    var startX = null;
    dialog.addEventListener('touchstart', function (e) { startX = e.touches[0].clientX; }, { passive: true });
    dialog.addEventListener('touchend', function (e) {
        if (startX === null) { return; }
        var dx = e.changedTouches[0].clientX - startX;
        if (Math.abs(dx) > 40) { show(index + (dx < 0 ? 1 : -1)); }
        startX = null;
    });
});

document.addEventListener('DOMContentLoaded', function () {
    var heroes = document.querySelectorAll('[data-gb-hero]');
    if (!heroes.length) { return; }

    var reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    heroes.forEach(function (hero) {
        var slides = Array.prototype.slice.call(hero.querySelectorAll('.gb-hero-media'));
        if (slides.length < 2) { return; }
        // Dans l'aperçu de l'administration, les photos ne changent qu'à la demande.
        if (window.frameElement && window.frameElement.hasAttribute('data-gb-hero-frame')) { return; }

        var current = 0;
        var timer = null;

        function showNext() {
            if (document.hidden) { return; }
            slides[current].classList.remove('gb-hero-active');
            slides[current].setAttribute('aria-hidden', 'true');
            current = (current + 1) % slides.length;
            slides[current].classList.add('gb-hero-active');
            slides[current].setAttribute('aria-hidden', 'false');
        }

        function updateRotation() {
            window.clearInterval(timer);
            timer = reducedMotion.matches ? null : window.setInterval(showNext, 6000);
        }

        reducedMotion.addEventListener('change', updateRotation);
        updateRotation();
    });
});

document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-gb-qty-step]');
    if (!btn) { return; }
    var input = btn.closest('.gb-qty').querySelector('input[name="quantity"]');
    var min = parseInt(input.min, 10) || 1;
    var max = parseInt(input.max, 10) || 99;
    var value = (parseInt(input.value, 10) || min) + parseInt(btn.getAttribute('data-gb-qty-step'), 10);
    input.value = Math.max(min, Math.min(max, value));
});

// Grise « − » ou « + » quand la limite est atteinte (le bouton reste accessible au clavier).
(function () {
    function sync(box) {
        var input = box.querySelector('input[name="quantity"]');
        if (!input) { return; }
        var value = parseInt(input.value, 10) || 1;
        box.querySelectorAll('.gb-qty-btn').forEach(function (btn) {
            var down = (btn.getAttribute('data-gb-qty-step') || btn.getAttribute('data-cart-step')) < 0;
            var atLimit = down ? value <= (parseInt(input.min, 10) || 1) : value >= (parseInt(input.max, 10) || 99);
            btn.setAttribute('aria-disabled', atLimit ? 'true' : 'false');
        });
    }
    function onEvent(e) {
        var box = e.target.closest && e.target.closest('.gb-qty');
        // Différé : les autres scripts mettent d'abord la quantité à jour.
        if (box) { window.setTimeout(function () { sync(box); }, 0); }
    }
    document.addEventListener('click', onEvent);
    document.addEventListener('change', onEvent);
    document.querySelectorAll('.gb-qty').forEach(sync);
})();

document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.matches || !form.matches('form.gb-shop-inline') || !window.fetch) { return; }
    e.preventDefault();
    var button = form.querySelector('button[type="submit"]');
    if (button) { button.disabled = true; }

    fetch(form.action, {
        method: 'POST',
        body: new FormData(form),
        headers: { 'X-Requested-With': 'fetch' },
        credentials: 'same-origin'
    }).then(function (r) {
        if (!r.ok) { throw new Error(r.status); }
        return r.json();
    }).then(function (data) {
        var link = document.querySelector('.gb-cart-link');
        if (link) {
            var badge = link.querySelector('.gb-cart-badge');
            if (!badge) {
                badge = document.createElement('span');
                badge.className = 'gb-cart-badge';
                link.appendChild(badge);
            }
            badge.textContent = data.count;
            link.setAttribute('aria-label', publicText('Panier', 'Basket') + ' (' + data.count + ')');
        }
        showCartToast(data.message);
    }).catch(function () {
        form.submit();
    }).then(function () {
        if (button) { button.disabled = false; }
    });
});

function showCartToast(message) {
    var toast = document.getElementById('gb-cart-toast');
    if (!toast) {
        toast = document.createElement('div');
        toast.id = 'gb-cart-toast';
        toast.className = 'gb-toast';
        toast.setAttribute('role', 'status');
        toast.setAttribute('aria-live', 'polite');
        document.body.appendChild(toast);
    }
    toast.textContent = message;
    toast.classList.add('gb-toast-show');
    clearTimeout(toast._timer);
    toast._timer = setTimeout(function () { toast.classList.remove('gb-toast-show'); }, 2500);
}
function updateCartLoyalty(parts) {
    (parts || []).forEach(updateCartLoyaltyBox);
    var total = (parts || []).find(function (part) { return part.scope === 'total'; });
    var nextGift = document.querySelector('[data-cart-next-gift]');
    if (!total || !nextGift) { return; }
    nextGift.hidden = !total.summary.nextName;
    nextGift.querySelector('[data-cart-next-gift-name]').textContent = total.summary.nextName || '';
    nextGift.querySelector('[data-cart-next-gift-amount]').textContent = total.summary.nextAmount || '';
}
// Lignes « Offert » du panier : reconstruites à chaque changement de quantité.
function updateCartGifts(gifts) {
    var template = document.querySelector('[data-cart-gift-template]');
    if (!template || !gifts) { return; }
    var list = template.parentElement;
    list.querySelectorAll(':scope > [data-cart-gift]').forEach(function (row) { row.remove(); });
    gifts.forEach(function (gift) {
        var row = template.content.firstElementChild.cloneNode(true);
        var photo = row.querySelector('[data-gift-photo]');
        photo.hidden = !gift.photo;
        if (gift.photo) { photo.src = gift.photo; }
        row.querySelector('[data-gift-icon]').hidden = !!gift.photo;
        row.querySelector('[data-gift-source]').textContent = gift.source;
        row.querySelector('[data-gift-name]').textContent = gift.name;
        list.insertBefore(row, template);
    });
}
function updateCartLoyaltyBox(loyalty) {
    var row = document.querySelector('[data-cart-loyalty="' + loyalty.scope + '"]');
    if (!row) { return; }
    // Pas « [data-bee] » : le chemin de la carte s'en sert aussi pour placer son abeille.
    var rucher = row.querySelector('.gb-bee');
    if (rucher) {
        // Récapitulatif : le rucher du panier, son abeille à compléter et le prochain cadeau.
        row.hidden = !loyalty.bee;
        row.querySelector('[data-loyalty-next]').hidden = !loyalty.summary.nextName;
        row.querySelector('[data-loyalty-next-name]').textContent = loyalty.summary.nextName || '';
        row.querySelector('[data-loyalty-next-amount]').textContent = loyalty.summary.nextAmount || '';
        updateLoyaltyBee(rucher, loyalty.bee);
        return;
    }
    row.hidden = !loyalty.bee;
    updateLoyaltySummary(row, loyalty.summary);
    var card = row.closest('[data-loyalty-card]');
    card.hidden = !card.querySelector('[data-cart-loyalty]:not([hidden])');
    updateLoyaltyPath(row, loyalty.bee);
}
var loyaltyCelebrations = new WeakMap();

function updateLoyaltyCelebration(element, hero, filled, newTier, newSlot) {
    var current = loyaltyCelebrations.get(element);
    if (current && (newTier !== undefined || !filled.has(current.tier))) {
        if (current.landing) { current.landing.cancel(); }
        current.animation.cancel();
    }
    if (newTier === undefined || !hero.animate || window.matchMedia('(prefers-reduced-motion: reduce)').matches) { return; }

    element.classList.add('gb-bee-celebrating');
    // Vol de joie en zigzag, puis l'abeille se pose : moins de 5 s (WCAG 2.2.2).
    var animation = hero.animate([
        { transform: 'scale(.9)' },
        { transform: 'translateY(-8px) scale(1.12)', offset: .1 },
        { transform: 'translate(-7px, -11px) rotate(-9deg) scale(1.1)', offset: .22 },
        { transform: 'translate(7px, -13px) rotate(9deg) scale(1.1)', offset: .34 },
        { transform: 'translate(-6px, -10px) rotate(-7deg) scale(1.08)', offset: .46 },
        { transform: 'translate(6px, -11px) rotate(7deg) scale(1.08)', offset: .58 },
        { transform: 'translateY(-9px) rotate(0deg) scale(1.07)', offset: .7 },
        { transform: 'translateY(1px) scale(1.02, .97)', offset: .84 },
        { transform: 'translateY(-2px) scale(1.02)', offset: .92 },
        { transform: 'none' }
    ], { duration: 2600, easing: 'ease-in-out' });
    var resident = newSlot && newSlot.querySelector('.gb-bee-hive-resident');
    var landing = resident && resident.animate([
        { transform: 'translate(-60%, -70%) rotate(-25deg) scale(.4)', opacity: 0 },
        { transform: 'translate(-30%, -55%) rotate(15deg) scale(.8)', opacity: 1, offset: .45 },
        { transform: 'translate(-10%, -20%) rotate(-10deg) scale(1.05)', offset: .7 },
        { transform: 'translateY(4%) scale(1.08, .92)', offset: .85 },
        { transform: 'none' }
    ], { duration: 2200, delay: 400, easing: 'ease-out', fill: 'backwards' });
    var celebration = { animation: animation, landing: landing, tier: newTier };
    loyaltyCelebrations.set(element, celebration);
    function finish() {
        if (loyaltyCelebrations.get(element) !== celebration) { return; }
        loyaltyCelebrations.delete(element);
        element.classList.remove('gb-bee-celebrating');
    }
    animation.finished.then(finish, finish);
}

function updateLoyaltyParts(art, step) {
    art.querySelectorAll('[data-bee-part]').forEach(function (part) {
        part.classList.toggle('gb-bee-part-on', Number(part.dataset.beePart) <= step);
    });
}

function updateLoyaltyBee(element, bee) {
    element.hidden = !bee;
    var hives = element.querySelector('[data-bee-hives]');
    var hero = element.querySelector('[data-bee-hero]');
    var filled = new Set();
    if (!bee) {
        hives.replaceChildren();
        updateLoyaltyCelebration(element, hero, filled);
        return;
    }
    element.classList.toggle('gb-bee-complete', bee.complete);
    element.querySelector('[data-bee-title]').textContent = bee.title;
    element.querySelector('[data-bee-progress]').textContent = bee.progress;
    updateLoyaltyParts(hero, bee.complete ? 0 : bee.step);
    var previouslyFilled = new Set();
    hives.querySelectorAll('[data-hive-state="filled"]').forEach(function (slot) {
        previouslyFilled.add(slot.dataset.hiveTier);
    });
    var newTier;
    var newSlot;
    var template = element.querySelector('[data-bee-hive-template]');
    bee.hives.forEach(function (hive, index) {
        var slot = hives.children[index];
        if (!slot) {
            hives.appendChild(template.content.cloneNode(true));
            slot = hives.children[index];
        }
        slot.dataset.hiveState = hive.state;
        slot.dataset.hiveTier = hive.tierKey;
        if (hive.state === 'filled') {
            filled.add(hive.tierKey);
            if (!previouslyFilled.has(hive.tierKey)) { newTier = hive.tierKey; newSlot = slot; }
        }
        updateLoyaltyParts(slot, hive.state === 'next' ? bee.step : 0);
        slot.querySelector('[data-hive-threshold]').textContent = hive.threshold;
        slot.querySelector('[data-hive-name]').textContent = hive.name;
        slot.querySelector('[data-hive-status]').textContent = hive.status;
    });
    while (hives.children.length > bee.hives.length) { hives.lastElementChild.remove(); }
    updateLoyaltyCelebration(element, hero, filled, newTier, newSlot);
}
function updateLoyaltySummary(row, summary) {
    row.querySelector('[data-loyalty-won]').hidden = summary.won.length === 0;
    row.querySelector('[data-loyalty-won-title]').textContent = summary.wonTitle;
    var list = row.querySelector('[data-loyalty-won-list]');
    list.replaceChildren.apply(list, summary.won.map(function (name) {
        var item = document.createElement('li');
        item.textContent = name;
        return item;
    }));
    var next = row.querySelector('[data-loyalty-next]');
    if (next) {
        next.hidden = !summary.nextName;
        next.querySelector('[data-loyalty-next-name]').textContent = summary.nextName || '';
        next.querySelector('[data-loyalty-next-amount]').textContent = summary.nextAmount || '';
    }
    var done = row.querySelector('[data-loyalty-done]');
    done.hidden = !summary.done;
    done.textContent = summary.done || '';
}
// Chemin de ruches d'une ligne du programme de fidélité (même découpage que _LoyaltyCard.cshtml).
function updateLoyaltyPath(element, bee) {
    if (!bee) { return; }
    var list = element.querySelector('[data-path-steps]');
    var template = element.querySelector('[data-path-step-template]');
    var reached = new Set();
    list.querySelectorAll('.gb-path-step[data-state="filled"]').forEach(function (step) {
        reached.add(step.dataset.hiveTier);
    });
    var steps = Array.from(list.querySelectorAll('.gb-path-step'));
    function place(item, fill, beeAt) {
        item.dataset.fill = fill;
        if (beeAt === null) { delete item.dataset.bee; } else { item.dataset.bee = beeAt; }
    }
    var complete = bee.filled === bee.hives.length;
    bee.hives.forEach(function (hive, index) {
        var step = steps[index];
        if (!step) {
            list.appendChild(template.content.cloneNode(true));
            step = list.lastElementChild;
        }
        step.dataset.state = hive.state;
        step.dataset.hiveTier = hive.tierKey;
        var current = index === bee.filled;
        var final = complete && index === bee.hives.length - 1;
        place(step, index < bee.filled || final ? 6 : current ? bee.step : 0,
            final ? 6 : current ? bee.step : null);
        step.classList.toggle('gb-path-reached', hive.state === 'filled' && !reached.has(hive.tierKey));
        step.querySelector('[data-hive-threshold]').textContent = hive.threshold;
        step.querySelector('[data-hive-name]').textContent = hive.name;
        step.querySelector('[data-hive-status]').textContent = hive.status;
        step.title = hive.name;
    });
    steps.slice(bee.hives.length).forEach(function (step) { step.remove(); });
}
(function(){var t=new WeakMap();function post(f){return fetch(f.action,{method:'POST',body:new FormData(f),headers:{'X-Requested-With':'fetch'},credentials:'same-origin'}).then(function(r){if(!r.ok){throw new Error(r.status);}return r.json();});}function badge(c){var l=document.querySelector('.gb-cart-link');if(!l){return;}var b=l.querySelector('.gb-cart-badge');if(!b&&c>0){b=document.createElement('span');b.className='gb-cart-badge';l.appendChild(b);}if(b){if(c>0){b.textContent=c;}else{b.remove();}}l.setAttribute('aria-label','Panier, '+c+' article(s)');}function apply(i,d){var y=i.getBoundingClientRect().top,T=document.querySelector('[data-cart-total]');if(T){T.textContent=d.total;}updateCartLoyalty(d.loyalty);updateCartGifts(d.gifts);badge(d.count);if(d.empty){location.reload();return;}if(d.quantity===0){i.remove();return;}var L=i.querySelector('[data-cart-line]');if(L){L.textContent=d.lineTotal;}i.classList.remove('gb-cart-busy');window.scrollBy({top:i.getBoundingClientRect().top-y,behavior:'instant'});}function send(i,f){i.classList.add('gb-cart-busy');post(f).then(function(d){apply(i,d);}).catch(function(){f.submit();});}document.addEventListener('click',function(e){var b=e.target.closest('[data-cart-step]');if(!b){return;}var f=b.closest('form'),i=b.closest('[data-cart-item]'),n=f.querySelector('input[name=quantity]');var v=(parseInt(n.value,10)||1)+parseInt(b.getAttribute('data-cart-step'),10);if(v<1){return;}n.value=Math.min(99,v);clearTimeout(t.get(f));t.set(f,setTimeout(function(){send(i,f);},150));});document.addEventListener('change',function(e){var n=e.target;if(!n.matches||!n.matches('.gb-cart-form input[name=quantity]')){return;}var v=parseInt(n.value,10);n.value=isNaN(v)||v<1?1:Math.min(99,v);send(n.closest('[data-cart-item]'),n.closest('form'));});document.addEventListener('submit',function(e){var f=e.target;if(!f.matches||!f.matches('form.gb-cart-form')||!window.fetch){return;}e.preventDefault();send(f.closest('[data-cart-item]'),f);});})();
