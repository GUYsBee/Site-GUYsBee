// Retouche en direct : champs de saisie, changements en attente et envoi sur le site.
// Utilisé par la carte à partager (admin-carte-live.js) et la page d'accueil (admin-accueil-live.js).
window.gbLiveEditor = function (options) {
    var root = options.root;
    var labels = options.labels;
    var editor = root.querySelector('[data-gb-carte-editor]');
    var editorFields = root.querySelector('[data-gb-carte-editor-fields]');
    var changes = root.querySelector('[data-gb-carte-changes]');
    var changeList = root.querySelector('[data-gb-carte-change-list]');
    var saveButton = root.querySelector('[data-gb-carte-save]');
    var saveStatus = root.querySelector('[data-gb-carte-save-status]');

    var fields = {};
    var edits = {};
    var opened = null; // { zone, before }

    function has(map, key) { return Object.prototype.hasOwnProperty.call(map, key); }

    function value(key) {
        var field = fields[key];
        if (!field) return '';
        if (field.input) return field.input.value.trim();
        return has(edits, key) ? edits[key] : field.original;
    }

    function add(key, label, original, fieldOptions) {
        var field = fieldOptions || {};
        field.label = label;
        field.original = original || '';
        fields[key] = field;
        if (edits[key] === field.original) delete edits[key];
    }

    function readPrice(text) {
        var clean = text.replace('€', '').replace(',', '.').trim();
        if (!/^(\d+(\.\d*)?|\.\d+)$/.test(clean) || !(Number(clean) > 0)) return null;
        return Number(clean).toFixed(2).replace('.', options.decimalSeparator);
    }

    function setValue(key, text) {
        var field = fields[key];
        if (field.input) field.input.value = text;
        else if (text === field.original) delete edits[key];
        else edits[key] = text;
    }

    function element(tag, className, text) {
        var node = document.createElement(tag);
        if (className) node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    function fieldRow(key, index) {
        var field = fields[key];
        var row = element('div', 'gb-carte-editor-field' + (field.short ? ' gb-carte-editor-short' : '') + (field.startsRow ? ' gb-carte-editor-start' : ''));
        var id = 'gbCarteLive' + index;
        var label = element('label', 'form-label', field.label);
        label.htmlFor = id;
        var input = element(field.multiline ? 'textarea' : 'input', 'form-control');
        input.id = id;
        if (field.multiline) input.rows = 3;
        input.value = value(key);
        input.setAttribute('data-gb-carte-live', key);
        input.setAttribute('autocomplete', 'off');
        if (field.price) input.setAttribute('inputmode', 'decimal');
        else input.maxLength = field.max;
        var error = element('p', 'gb-carte-editor-error');
        error.id = id + 'Error';
        error.setAttribute('role', 'alert');
        input.setAttribute('aria-describedby', 'gbCarteLiveHint ' + error.id);

        input.addEventListener('input', function () {
            var text = input.value.trim();
            var problem = '';
            if (field.price) {
                text = readPrice(input.value);
                if (text === null) problem = labels.badPrice;
            } else if (field.required && !text) {
                problem = labels.emptyName;
            }
            error.textContent = problem;
            input.setAttribute('aria-invalid', problem ? 'true' : 'false');
            // Tant que la saisie est incorrecte, l'aperçu garde la dernière valeur valable.
            if (problem) return;
            saveStatus.textContent = '';
            setValue(key, text);
            refresh();
        });

        [label, input, error].forEach(function (node) { row.appendChild(node); });
        return row;
    }

    // zone : { id, title, fields: [clés], note }
    function open(zone, focusKey) {
        var before = {};
        zone.fields.forEach(function (key) {
            var field = fields[key];
            before[key] = field.input ? field.input.value : value(key);
        });
        opened = { zone: zone, before: before };
        root.querySelector('[data-gb-carte-editor-title]').textContent = zone.title;
        editorFields.textContent = '';
        zone.fields.forEach(function (key, i) { editorFields.appendChild(fieldRow(key, i)); });
        var onSite = zone.fields.some(function (key) { return fields[key].kind; });
        var hintText = onSite ? labels.siteField : zone.fields.length ? labels.imageField : '';
        var hint = element('p', 'gb-admin-help gb-carte-editor-hint', hintText);
        hint.id = 'gbCarteLiveHint';
        editorFields.appendChild(hint);
        if (zone.note) editorFields.appendChild(element('p', 'gb-admin-help gb-carte-editor-hint', zone.note));
        editor.hidden = false;
        options.preview.classList.add('is-editing');
        if (options.opened) options.opened(zone.id);
        var target = editorFields.querySelector('[data-gb-carte-live="' + focusKey + '"]') || editorFields.querySelector('input, textarea');
        if (target) {
            target.focus({ preventScroll: true });
            target.select();
        }
        editor.scrollIntoView({ block: 'nearest' });
    }

    function close(cancel) {
        if (!opened) return;
        var id = opened.zone.id;
        if (cancel) {
            Object.keys(opened.before).forEach(function (key) { setValue(key, opened.before[key]); });
        }
        opened = null;
        editor.hidden = true;
        options.preview.classList.remove('is-editing');
        refresh();
        if (options.closed) options.closed(id);
    }

    root.querySelector('[data-gb-carte-editor-done]').addEventListener('click', function () { close(false); });
    root.querySelector('[data-gb-carte-editor-cancel]').addEventListener('click', function () { close(true); });
    editor.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') close(true);
        else if (event.key === 'Enter' && event.target.tagName === 'INPUT') close(false);
    });

    /* ---------- Changements à reporter sur le site ---------- */

    function pending() {
        return Object.keys(edits).filter(function (key) { return fields[key] && fields[key].kind; });
    }

    function short(text) {
        var line = String(text || '∅').replace(/\s+/g, ' ');
        return line.length > 60 ? line.slice(0, 59) + '…' : line;
    }

    function refresh() {
        var keys = pending();
        changeList.textContent = '';
        keys.forEach(function (key) {
            var field = fields[key];
            var context = typeof field.context === 'function' ? field.context() : field.context;
            var what = context ? context + ' — ' + field.label : field.label;
            changeList.appendChild(element('li', '', what + ' : ' + short(field.original) + ' → ' + short(edits[key])));
        });
        changes.hidden = !keys.length;
        if (options.changed) options.changed();
    }

    root.querySelector('[data-gb-carte-revert]').addEventListener('click', function () {
        pending().forEach(function (key) { delete edits[key]; });
        saveStatus.textContent = '';
        close(false);
        refresh();
    });

    saveButton.addEventListener('click', function () {
        close(false);
        var sent = pending().map(function (key) {
            var field = fields[key];
            return { key: key, kind: field.kind, id: field.id, value: edits[key], original: field.original };
        });
        if (!sent.length) return;
        var token = document.querySelector('input[name="__RequestVerificationToken"]').value;
        saveButton.disabled = true;
        saveStatus.textContent = labels.saving;
        fetch(options.saveUrl, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify(sent)
        }).then(function (response) {
            if (!response.ok) throw new Error(response.status);
            return response.json();
        }).then(function (result) {
            saveStatus.textContent = result.message;
            if (!result.ok) return;
            sent.forEach(function (edit) {
                fields[edit.key].original = edit.value;
                if (edits[edit.key] === edit.value) delete edits[edit.key];
            });
            refresh();
            if (options.saved) options.saved(result.message);
        }).catch(function () {
            saveStatus.textContent = labels.saveFailed;
        }).then(function () {
            saveButton.disabled = false;
        });
    });

    function warnBeforeLeaving(event) {
        if (!pending().length) return;
        event.preventDefault();
        event.returnValue = '';
    }
    window.addEventListener('beforeunload', warnBeforeLeaving);

    return {
        add: add,
        value: value,
        open: open,
        refresh: refresh,
        set: function (key, text) { if (fields[key]) setValue(key, text); },
        pending: pending,
        field: function (key) { return fields[key]; },
        openedId: function () { return opened ? opened.zone.id : null; },
        dispose: function () { window.removeEventListener('beforeunload', warnBeforeLeaving); }
    };
};
