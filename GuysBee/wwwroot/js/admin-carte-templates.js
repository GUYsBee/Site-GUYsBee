// Retient la présentation de la carte : la dernière sur cet appareil, et des modèles nommés sur le site.
window.gbCarteTemplates = function (root, data, hooks) {
    var labels = data.labels;
    var STORAGE_KEY = 'gbCarte.last';
    var ATTRIBUTES = [
        'data-gb-carte-text', 'data-gb-carte-background', 'data-gb-carte-qr', 'data-gb-carte-qr-link',
        'data-gb-carte-format-id', 'data-gb-carte-offer', 'data-gb-carte-badge', 'data-gb-carte-badge-text',
        'data-gb-design', 'data-gb-carte-color', 'data-gb-carte-gift'
    ];
    var RADIOS = ['gbCarteFormat', 'gbCarteLayout', 'gbCarteTheme'];
    var SELECTOR = ATTRIBUTES.map(function (a) { return '[' + a + ']:not([type="radio"])'; }).join(', ');

    var select = root.querySelector('[data-gb-carte-template]');
    var nameInput = root.querySelector('[data-gb-carte-template-name]');
    var status = root.querySelector('[data-gb-carte-template-status]');
    var applyButton = root.querySelector('[data-gb-carte-template-apply]');
    var deleteButton = root.querySelector('[data-gb-carte-template-delete]');
    var templates = data.templates;

    function keyOf(control) {
        var attribute = ATTRIBUTES.filter(function (a) { return control.hasAttribute(a); })[0];
        return attribute.replace('data-gb-', '') + '=' + control.getAttribute(attribute);
    }

    function defaultOf(control) {
        if (control.tagName === 'SELECT') {
            var option = Array.prototype.filter.call(control.options, function (o) { return o.defaultSelected; })[0];
            return (option || control.options[0]).value;
        }
        return control.type === 'hidden' ? '' : control.defaultValue;
    }

    function radios(name) { return Array.prototype.slice.call(root.querySelectorAll('input[name="' + name + '"]')); }

    // Seuls les réglages différents de l'origine sont retenus : le reste suit le site.
    function capture() {
        var values = {};
        root.querySelectorAll(SELECTOR).forEach(function (control) {
            if (control.type === 'checkbox') {
                if (control.checked !== control.defaultChecked) values[keyOf(control)] = control.checked;
            } else if (control.value !== defaultOf(control)) {
                values[keyOf(control)] = control.value;
            }
        });
        RADIOS.forEach(function (name) {
            radios(name).forEach(function (radio) {
                if (radio.checked && !radio.defaultChecked) values[name] = radio.value;
            });
        });
        return { v: 1, language: data.language, values: values, titles: hooks.live.imageEdits() };
    }

    function apply(snapshot) {
        var values = snapshot.values || {};
        // Les textes saisis dans une langue ne sont pas reportés sur l'autre.
        var sameLanguage = !snapshot.language || snapshot.language === data.language;
        root.querySelectorAll(SELECTOR).forEach(function (control) {
            var key = keyOf(control);
            var kept = Object.prototype.hasOwnProperty.call(values, key)
                && (sameLanguage || !control.hasAttribute('data-gb-carte-text'));
            if (control.type === 'checkbox') control.checked = kept ? values[key] === true : control.defaultChecked;
            else {
                control.value = kept ? String(values[key]) : defaultOf(control);
                if (control.tagName === 'SELECT' && control.selectedIndex < 0) control.value = defaultOf(control);
            }
        });
        RADIOS.forEach(function (name) {
            // Un choix disparu (fête supprimée) laisse la valeur d'origine.
            var wanted = radios(name).some(function (radio) { return radio.value === values[name]; }) ? values[name] : null;
            radios(name).forEach(function (radio) {
                radio.checked = wanted ? radio.value === wanted : radio.defaultChecked;
            });
        });
        hooks.live.setImageEdits(sameLanguage ? snapshot.titles || {} : {});
        hooks.syncRanges();
        hooks.design.refresh();
        hooks.holidays.refresh();
        hooks.redraw();
    }

    /* ---------- Dernière présentation (sur cet appareil) ---------- */

    function store() {
        try { localStorage.setItem(STORAGE_KEY, JSON.stringify(capture())); } catch (error) { }
    }

    var timer = 0;
    function remember() {
        clearTimeout(timer);
        timer = setTimeout(store, 300);
    }

    ['input', 'change', 'click'].forEach(function (type) { root.addEventListener(type, remember); });
    window.addEventListener('pagehide', store);

    function restore() {
        try {
            var saved = JSON.parse(localStorage.getItem(STORAGE_KEY) || 'null');
            if (saved && saved.v === 1) apply(saved);
        } catch (error) { }
    }

    /* ---------- Modèles nommés (sur le site) ---------- */

    function named(name) {
        return templates.filter(function (t) { return t.name.toLocaleLowerCase() === name.toLocaleLowerCase(); })[0];
    }

    function list(selected) {
        select.textContent = '';
        templates.forEach(function (template) {
            var option = document.createElement('option');
            option.value = option.textContent = template.name;
            option.selected = template.name === selected;
            select.appendChild(option);
        });
        if (!templates.length) {
            var none = document.createElement('option');
            none.value = '';
            none.textContent = labels.noTemplate;
            select.appendChild(none);
        }
        select.disabled = applyButton.disabled = deleteButton.disabled = !templates.length;
    }

    function send(url, body, selected) {
        var token = document.querySelector('input[name="__RequestVerificationToken"]').value;
        status.textContent = labels.saving;
        return fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify(body)
        }).then(function (response) {
            if (!response.ok) throw new Error(response.status);
            return response.json();
        }).then(function (result) {
            templates = result.templates;
            list(selected);
            status.textContent = result.message;
            return result.ok;
        }).catch(function () {
            status.textContent = labels.saveFailed;
            return false;
        });
    }

    root.querySelector('[data-gb-carte-template-save]').addEventListener('click', function () {
        var name = nameInput.value.trim();
        if (!name) {
            status.textContent = labels.templateNeedsName;
            nameInput.focus();
            return;
        }
        var existing = named(name);
        if (existing && !window.confirm(labels.templateReplace.replace('{0}', existing.name))) return;
        send(data.templateUrl, { name: name, settings: capture() }, name).then(function (ok) {
            if (ok) nameInput.value = '';
        });
    });

    applyButton.addEventListener('click', function () {
        var template = named(select.value);
        if (!template) return;
        apply(template.settings);
        store();
        status.textContent = labels.templateUsed;
    });

    deleteButton.addEventListener('click', function () {
        var name = select.value;
        if (!name || !window.confirm(labels.templateDelete.replace('{0}', name))) return;
        send(data.deleteTemplateUrl, { name: name, settings: {} });
    });

    root.querySelector('[data-gb-carte-reset]').addEventListener('click', function () {
        apply({ values: {} });
        store();
        status.textContent = labels.resetDone;
    });

    nameInput.addEventListener('keydown', function (event) {
        if (event.key !== 'Enter') return;
        event.preventDefault();
        root.querySelector('[data-gb-carte-template-save]').click();
    });

    list();
    return { restore: restore };
};
