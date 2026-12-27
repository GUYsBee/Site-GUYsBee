// Retouche en direct de la carte : champs de la carte et zones à toucher sur l'aperçu.
window.gbCarteLive = function (root, data, redraw) {
    var SVG = 'http://www.w3.org/2000/svg';
    var labels = data.labels;
    var overlay = root.querySelector('[data-gb-carte-hotspots]');
    var zones = [];
    var api;

    var editor = window.gbLiveEditor({
        root: root,
        preview: root.querySelector('.gb-carte-preview'),
        labels: labels,
        saveUrl: data.saveUrl,
        decimalSeparator: data.decimalSeparator,
        changed: function () {
            root.querySelectorAll('[data-gb-carte-field]').forEach(function (node) {
                node.textContent = editor.value(node.getAttribute('data-gb-carte-field'));
            });
            redraw();
        },
        opened: function (id) {
            highlight(id);
            if (api.shortcuts) api.shortcuts(id, root.querySelector('[data-gb-carte-editor-fields]'));
        },
        closed: function (id) {
            var g = zoneElement(id);
            if (!g) return;
            g.classList.remove('is-active');
            g.focus({ preventScroll: true });
        }
    });
    var value = editor.value;
    var add = editor.add;

    /* ---------- Les champs modifiables ---------- */

    function site(kind, id, options) {
        options.kind = kind;
        options.id = id;
        return options;
    }

    [['headline', 70], ['tagline', 70], ['invitation', 60], ['contact', 90], ['social', 90], ['qrCaption', 24], ['banner', 60]].forEach(function (t) {
        add('text:' + t[0], labels[t[0]], '', { input: root.querySelector('[data-gb-carte-text="' + t[0] + '"]'), max: t[1] });
    });
    add('title:products', labels.sectionTitle, labels.products, { max: 40 });
    add('title:offers', labels.sectionTitle, data.labels.offers, { max: 40 });
    // Titres propres à l'image (jamais enregistrés sur le site), retenus dans les modèles.
    var imageKeys = ['title:products', 'title:offers'].concat(data.groups.map(function (g) { return 'group:' + g.key; }));

    data.ranges.forEach(function (r) {
        var options = { max: 60, required: true };
        add('range:' + r.id, labels.rangeName, r.name, r.id ? site('range', r.id, options) : options);
    });

    data.products.forEach(function (p) {
        var productName = function () { return value('product:' + p.id); };
        add('product:' + p.id, labels.productName, p.name, site('product', p.id, { max: 80, required: true, context: productName }));
        p.formats.forEach(function (f) {
            var context = function () { return productName() + ' · ' + value('format:' + f.id); };
            add('format:' + f.id, labels.formatName, f.label, site('format', f.id, { max: 40, required: true, context: productName, short: true, startsRow: true }));
            add('price:' + f.id, f.oldPrice ? labels.promoPrice : labels.price, f.price,
                site(f.oldPrice ? 'promo' : 'price', f.id, { price: true, context: context, short: true }));
            if (f.oldPrice) add('old:' + f.id, labels.usualPrice, f.oldPrice, site('price', f.id, { price: true, context: context, short: true }));
        });
    });

    var SITE_KINDS = { w: 'workshop', s: 'service', p: 'plan' };
    data.groups.forEach(function (g) {
        add('group:' + g.key, labels.sectionTitle, g.title, { max: 40 });
        g.items.forEach(function (o) {
            var kind = SITE_KINDS[o.key.charAt(0)];
            var id = Number(o.key.slice(1));
            var context = function () { return value(o.key + ':name'); };
            add(o.key + ':name', labels.offerName, o.name, site(kind, id, { max: 100, required: true }));
            if (kind === 'workshop') add(o.key + ':price', labels.price, o.amount, site('workshopPrice', id, { price: true, context: context }));
            if (kind === 'service') add(o.key + ':price', labels.offerPrice, o.price, site('servicePrice', id, { max: 60, context: context }));
        });
    });

    function offerPrice(o) {
        var kind = o.key.charAt(0);
        if (kind === 'w') return value(o.key + ':price') + ' €' + o.suffix;
        return kind === 's' ? value(o.key + ':price') : o.price;
    }

    /* ---------- Zones sur l'aperçu ---------- */

    function zoneElement(id) {
        return Array.prototype.filter.call(overlay.children, function (g) { return g.getAttribute('data-zone') === id; })[0];
    }

    function highlight(id) {
        Array.prototype.forEach.call(overlay.children, function (g) {
            g.classList.toggle('is-active', g.getAttribute('data-zone') === id);
        });
    }

    function setZones(list, height) {
        var focused = overlay.contains(document.activeElement) ? document.activeElement.getAttribute('data-zone') : null;
        zones = list;
        overlay.setAttribute('viewBox', '0 0 1080 ' + height);
        while (overlay.firstChild) overlay.removeChild(overlay.firstChild);
        list.forEach(function (zone) {
            var g = document.createElementNS(SVG, 'g');
            g.setAttribute('class', 'gb-carte-zone' + (editor.openedId() === zone.id ? ' is-active' : ''));
            g.setAttribute('role', 'button');
            g.setAttribute('tabindex', '0');
            g.setAttribute('data-zone', zone.id);
            g.setAttribute('aria-label', labels.edit + ' : ' + zone.title);
            var rect = document.createElementNS(SVG, 'rect');
            ['x', 'y', 'width', 'height'].forEach(function (name, i) { rect.setAttribute(name, zone.rect[i]); });
            rect.setAttribute('rx', '14');
            g.appendChild(rect);
            overlay.appendChild(g);
        });
        if (focused && zoneElement(focused)) zoneElement(focused).focus({ preventScroll: true });
    }

    // Le champ touché reçoit le curseur ; à défaut, le premier.
    function fieldAt(zone, event) {
        if (!event || !overlay.getScreenCTM()) return null;
        var point = overlay.createSVGPoint();
        point.x = event.clientX;
        point.y = event.clientY;
        point = point.matrixTransform(overlay.getScreenCTM().inverse());
        var hit = zone.fields.filter(function (f) {
            var r = f.rect;
            return r && point.x >= r[0] && point.x <= r[0] + r[2] && point.y >= r[1] && point.y <= r[1] + r[3];
        })[0];
        return hit ? hit.key : null;
    }

    function activate(target, event) {
        var g = target.closest('.gb-carte-zone');
        if (!g) return;
        var zone = zones.filter(function (z) { return z.id === g.getAttribute('data-zone'); })[0];
        if (!zone) return;
        var keys = zone.fields.map(function (f) { return f.key; });
        editor.open({ id: zone.id, title: zone.title, fields: keys, note: zone.note }, fieldAt(zone, event));
    }

    overlay.addEventListener('click', function (event) { activate(event.target, event); });
    overlay.addEventListener('keydown', function (event) {
        if (event.key !== 'Enter' && event.key !== ' ') return;
        event.preventDefault();
        activate(event.target);
    });

    function imageEdits() {
        var result = {};
        imageKeys.forEach(function (key) {
            var field = editor.field(key);
            if (field && value(key) !== field.original) result[key] = value(key);
        });
        return result;
    }

    function setImageEdits(edits) {
        imageKeys.forEach(function (key) {
            var field = editor.field(key);
            if (field) editor.set(key, typeof edits[key] === 'string' ? edits[key] : field.original);
        });
        editor.refresh();
    }

    api = { value: value, offerPrice: offerPrice, setZones: setZones, imageEdits: imageEdits, setImageEdits: setImageEdits };
    return api;
};
