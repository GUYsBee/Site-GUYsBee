// Personnalisation des fêtes : textes prêts, idées cadeaux, réglages retenus par fête et affichage sur le site.
window.gbCarteHolidays = function (root, data, hooks) {
    var labels = data.labels;
    var urls = data.holidayUrls;
    var panel = root.querySelector('[data-gb-holiday]');
    var status = root.querySelector('[data-gb-holiday-status]');
    var TEXTS = ['headline', 'tagline', 'banner', 'invitation'];
    var DECOR = { motif: '', motifAmount: '1', motifSize: '1', ornament: '' };
    var COLORS = ['dark', 'accent', 'paper', 'card', 'price'];
    var byId = {};
    data.holidays.forEach(function (h) { byId[h.id] = h; });
    var versions = data.versions || {};
    var publication = data.publication;
    var baseline = '';
    var shown = null;

    function all(selector) { return Array.prototype.slice.call(root.querySelectorAll(selector)); }
    function checkedTheme() { return root.querySelector('input[name="gbCarteTheme"]:checked'); }
    function current() {
        var checked = checkedTheme();
        return (checked && byId[checked.value]) || null;
    }
    function text(name) { return root.querySelector('[data-gb-carte-text="' + name + '"]'); }
    function design(name) { return root.querySelector('[data-gb-design="' + name + '"]'); }
    function color(key) { return root.querySelector('[data-gb-carte-color="' + key + '"]'); }

    /* ---------- Réglages propres à une fête ---------- */

    function look() {
        var result = { texts: {}, decor: {}, gifts: [], giftLabel: design('giftLabel') ? design('giftLabel').value : '' };
        TEXTS.forEach(function (name) { result.texts[name] = text(name).value; });
        Object.keys(DECOR).forEach(function (name) { result.decor[name] = design(name).value; });
        all('[data-gb-carte-gift]:checked').forEach(function (box) { result.gifts.push(Number(box.getAttribute('data-gb-carte-gift'))); });
        return result;
    }

    function fill(values) {
        TEXTS.forEach(function (name) {
            if (values.texts && typeof values.texts[name] === 'string') text(name).value = values.texts[name];
        });
        Object.keys(DECOR).forEach(function (name) {
            design(name).value = (values.decor && values.decor[name]) || DECOR[name];
        });
        all('[data-gb-carte-gift]').forEach(function (box) {
            box.checked = (values.gifts || []).indexOf(Number(box.getAttribute('data-gb-carte-gift'))) >= 0;
        });
        if (design('giftLabel')) design('giftLabel').value = values.giftLabel || '';
        if (values.colors) COLORS.forEach(function (key) { if (values.colors[key]) color(key).value = values.colors[key]; });
    }

    // La version retenue pour cette fête, complétée par les propositions.
    function versionOf(h) {
        var v = versions[h.id] || {};
        return {
            texts: (v.texts && v.texts[data.language]) || h.texts[0],
            decor: v.decor,
            gifts: v.gifts,
            giftLabel: v.giftLabel || h.giftLabel,
            colors: v.colors
        };
    }

    function capture(h) {
        var now = look();
        var texts = Object.assign({}, (versions[h.id] || {}).texts);
        texts[data.language] = now.texts;
        var colors = {};
        COLORS.forEach(function (key) { colors[key] = color(key).value; });
        return { texts: texts, decor: now.decor, gifts: now.gifts, giftLabel: now.giftLabel, colors: colors };
    }

    // Les textes et le décor « de tous les jours » sont mis de côté pendant une fête, puis retrouvés.
    function onTheme() {
        var h = current();
        var stash = design('plain');
        if (h) {
            if (!stash.value) stash.value = JSON.stringify(look());
            fill(versionOf(h));
        } else if (stash.value) {
            try { fill(JSON.parse(stash.value)); } catch (error) { }
            stash.value = '';
        }
        refresh();
    }

    /* ---------- Mémoire sur le site ---------- */

    function post(url, body, keepalive) {
        var token = document.querySelector('input[name="__RequestVerificationToken"]').value;
        return fetch(url, {
            method: 'POST',
            keepalive: !!keepalive,
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify(body || {})
        }).then(function (response) {
            if (!response.ok) throw new Error(response.status);
            return response.json();
        });
    }

    var pending = {};
    var timer = 0;

    function flush(keepalive) {
        clearTimeout(timer);
        Object.keys(pending).forEach(function (id) {
            var version = pending[id];
            delete pending[id];
            post(urls.version, { id: id, version: version }, keepalive).then(function (result) {
                status.textContent = result.message;
            }).catch(function () {
                status.textContent = labels.saveFailed;
            });
        });
    }

    function track() {
        var h = current();
        if (!h) return;
        var version = capture(h);
        var json = JSON.stringify(version);
        if (json === baseline) return;
        baseline = json;
        versions[h.id] = pending[h.id] = version;
        clearTimeout(timer);
        timer = setTimeout(flush, 800);
    }

    /* ---------- Panneau de la fête ---------- */

    function formatDate(iso) { return iso.split('-').reverse().join('/'); }

    function shiftDays(iso, days) {
        var d = new Date(iso + 'T12:00:00Z');
        d.setUTCDate(d.getUTCDate() + days);
        return d.toISOString().slice(0, 10);
    }

    function showPublication() {
        var target = root.querySelector('[data-gb-holiday-site]');
        root.querySelector('[data-gb-holiday-unpublish]').hidden = !publication;
        if (!publication) {
            target.textContent = labels.siteNone;
            return;
        }
        var name = data.language === 'en' ? publication.nameEn : publication.name;
        target.textContent = labels.siteShowing.replace('{0}', name)
            .replace('{1}', formatDate(publication.start)).replace('{2}', formatDate(publication.end));
    }

    function proposals(h) {
        all('[data-gb-holiday-proposal]').forEach(function (select) {
            var name = select.getAttribute('data-gb-holiday-proposal');
            var value = text(name).value;
            var seen = [];
            select.textContent = '';
            var first = document.createElement('option');
            first.value = '';
            first.textContent = labels.holidayChoose;
            select.appendChild(first);
            h.texts.forEach(function (t) {
                if (!t[name] || seen.indexOf(t[name]) >= 0) return;
                seen.push(t[name]);
                var option = document.createElement('option');
                option.value = option.textContent = t[name];
                select.appendChild(option);
            });
            select.value = seen.indexOf(value) >= 0 ? value : '';
        });
    }

    function refresh() {
        var h = current();
        panel.hidden = !h;
        if (h) {
            root.querySelector('[data-gb-holiday-title]').textContent = labels.holidayTitle.replace('{0}', h.name);
            root.querySelector('[data-gb-holiday-when]').textContent = formatDate(h.date) + ' · ' + h.days;
            root.querySelector('[data-gb-holiday-delete]').hidden = !h.custom;
            proposals(h);
            if (shown !== h.id) {
                // Proposé : les deux semaines avant la fête, jusqu'au lendemain.
                var from = shiftDays(h.date, -14);
                root.querySelector('[data-gb-holiday-start]').value = from > data.today ? from : data.today;
                root.querySelector('[data-gb-holiday-end]').value = shiftDays(h.date, 1);
                status.textContent = versions[h.id] ? labels.holidaySaved : labels.holidayNotSaved;
            }
            showPublication();
        }
        shown = h && h.id;
        baseline = h ? JSON.stringify(capture(h)) : '';
    }

    function changed(input) { input.dispatchEvent(new Event('input', { bubbles: true })); }

    function select(id) {
        var radio = all('input[name="gbCarteTheme"]').filter(function (r) { return r.value === id; })[0];
        if (!radio) return;
        radio.checked = true;
        radio.dispatchEvent(new Event('change', { bubbles: true }));
    }

    /* ---------- Événements ---------- */

    root.addEventListener('change', function (event) {
        var target = event.target;
        if (target.name === 'gbCarteTheme') {
            onTheme();
        } else if (target.hasAttribute('data-gb-holiday-proposal')) {
            var field = text(target.getAttribute('data-gb-holiday-proposal'));
            if (!target.value) return;
            field.value = target.value;
            changed(field);
        } else {
            track();
        }
    });
    root.addEventListener('input', function (event) {
        if (event.target.name !== 'gbCarteTheme' && !event.target.hasAttribute('data-gb-holiday-proposal')) track();
    });
    window.addEventListener('pagehide', function () { flush(true); });

    all('[data-gb-holiday-pick]').forEach(function (button) {
        button.addEventListener('click', function () {
            select(button.getAttribute('data-gb-holiday-pick'));
            root.querySelector('[data-gb-carte-canvas]').scrollIntoView({ block: 'center', behavior: 'smooth' });
        });
    });

    root.querySelector('[data-gb-holiday-reset]').addEventListener('click', function () {
        var h = current();
        if (!h || !window.confirm(labels.holidayResetConfirm.replace('{0}', h.name))) return;
        delete versions[h.id];
        delete pending[h.id];
        fill({ texts: h.texts[0], giftLabel: h.giftLabel, colors: h.colors });
        shown = null;
        refresh();
        post(urls.reset, { id: h.id, version: {} }).then(function (result) { status.textContent = result.message; })
            .catch(function () { status.textContent = labels.saveFailed; });
        hooks.redraw();
    });

    root.querySelector('[data-gb-holiday-publish]').addEventListener('click', function () {
        var h = current();
        if (!h) return;
        status.textContent = labels.saving;
        post(urls.publish, {
            id: h.id,
            start: root.querySelector('[data-gb-holiday-start]').value,
            end: root.querySelector('[data-gb-holiday-end]').value,
            banner: text('banner').value,
            colors: { dark: color('dark').value, accent: color('accent').value, paper: color('paper').value }
        }).then(function (result) {
            status.textContent = result.message;
            if (!result.ok) return;
            publication = result.publication;
            showPublication();
        }).catch(function () { status.textContent = labels.saveFailed; });
    });

    root.querySelector('[data-gb-holiday-unpublish]').addEventListener('click', function () {
        post(urls.unpublish).then(function (result) {
            status.textContent = result.message;
            publication = null;
            showPublication();
        }).catch(function () { status.textContent = labels.saveFailed; });
    });

    function reload(id) {
        var url = new URL(window.location.href);
        if (id) url.searchParams.set('fete', id);
        else url.searchParams.delete('fete');
        window.location.assign(url.href);
    }

    root.querySelector('[data-gb-holiday-delete]').addEventListener('click', function () {
        var h = current();
        if (!h || !window.confirm(labels.holidayDeleteConfirm.replace('{0}', h.name))) return;
        delete pending[h.id];
        post(urls.remove, { id: h.id, version: {} }).then(function (result) {
            if (!result.ok) {
                status.textContent = result.message;
                return;
            }
            select('miel');
            reload();
        }).catch(function () { status.textContent = labels.saveFailed; });
    });

    root.querySelector('[data-gb-holiday-create]').addEventListener('click', function () {
        var newStatus = root.querySelector('[data-gb-holiday-new-status]');
        var appearance = hooks.design.current();
        var colors = {};
        COLORS.forEach(function (key) { colors[key] = color(key).value; });
        var now = look();
        newStatus.textContent = labels.saving;
        post(urls.create, {
            name: root.querySelector('[data-gb-holiday-new-name]').value,
            date: root.querySelector('[data-gb-holiday-new-date]').value,
            colors: colors,
            motif: appearance.motif,
            ornament: appearance.ornament,
            giftLabel: now.giftLabel,
            texts: now.texts
        }).then(function (result) {
            newStatus.textContent = result.message;
            if (result.ok) reload(result.id);
        }).catch(function () { newStatus.textContent = labels.saveFailed; });
    });

    function open() {
        if (!data.initialHoliday) return;
        select(data.initialHoliday);
        var url = new URL(window.location.href);
        url.searchParams.delete('fete');
        window.history.replaceState(null, '', url.href);
    }

    return { refresh: refresh, open: open };
};
