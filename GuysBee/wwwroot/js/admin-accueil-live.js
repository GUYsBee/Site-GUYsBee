// Retouche en direct de la page d'accueil : la vraie page, dans un cadre, avec des éléments à toucher.
(function () {
    var editor = null;
    var storageKey = 'gbHomeLive';

    // La réduction est posée dans une feuille de style à part : aucun style sur les balises.
    var desktopWidth = 1280;
    var scaleSheet = new CSSStyleSheet();
    document.adoptedStyleSheets = document.adoptedStyleSheets.concat(scaleSheet);
    var stageSize = new ResizeObserver(function (entries) {
        var width = entries[entries.length - 1].target.clientWidth;
        if (width) scaleSheet.replaceSync('.gb-admin .gb-home-live-stage { --gb-live-scale: ' + Math.min(1, width / desktopWidth) + '; }');
    });

    function init() {
        var root = document.getElementById('gbHomeLive');
        if (!root || root.hasAttribute('data-gb-ready')) return;
        root.setAttribute('data-gb-ready', '');
        if (editor) editor.dispose();

        var config = JSON.parse(root.querySelector('[data-gb-live-config]').textContent);
        var labels = config.labels;
        var frame = root.querySelector('iframe');
        var preview = root.querySelector('.gb-home-live-preview');
        var status = root.querySelector('[data-gb-live-status]');
        var restored = readState();
        var page = null;
        var items = [];

        editor = window.gbLiveEditor({
            root: root,
            preview: preview,
            labels: labels,
            saveUrl: config.saveUrl,
            decimalSeparator: config.decimalSeparator,
            changed: paint,
            opened: highlight,
            closed: function (id) {
                highlight(null);
                if (items[id]) items[id].querySelector(':scope > .gb-live-edit').focus({ preventScroll: true });
            },
            // La liste des blocs montre encore les anciens textes : on recharge tout.
            saved: function (message) {
                writeState({ message: message, scroll: page ? page.defaultView.scrollY : 0, window: window.scrollY, wide: preview.classList.contains('is-wide') });
                window.location.reload();
            }
        });

        function highlight(id) {
            items.forEach(function (item, i) { item.classList.toggle('is-gb-active', i === id); });
        }

        function itemKeys(item) {
            var keys = [];
            function take(node, attribute) {
                (node.getAttribute(attribute) || '').split(' ').forEach(function (key) {
                    if (key && editor.field(key) && keys.indexOf(key) < 0) keys.push(key);
                });
            }
            var nodes = [item].concat(Array.prototype.slice.call(item.querySelectorAll('[data-gb-field], [data-gb-more]')))
                .filter(function (node) { return node.closest('[data-gb-item]') === item; });
            nodes.forEach(function (node) { take(node, 'data-gb-field'); });
            nodes.forEach(function (node) { take(node, 'data-gb-more'); });
            return keys;
        }

        function open(index, target) {
            var item = items[index];
            var keys = itemKeys(item);
            if (!keys.length && !item.getAttribute('data-gb-note')) {
                status.textContent = labels.nothing;
                return;
            }
            status.textContent = '';
            var touched = target && target.closest('[data-gb-field]');
            editor.open({ id: index, title: item.getAttribute('data-gb-item'), fields: keys, note: item.getAttribute('data-gb-note') },
                touched ? touched.getAttribute('data-gb-field') : null);
        }

        function setText(node, field, text) {
            if (field.type !== 'paragraphs') {
                node.textContent = text;
                return;
            }
            node.textContent = '';
            text.split('\n').filter(function (line) { return line.trim(); }).forEach(function (line) {
                var p = node.ownerDocument.createElement('p');
                p.textContent = line;
                node.appendChild(p);
            });
        }

        // Seuls les éléments retouchés sont réécrits ; les autres gardent leur mise en forme d'origine.
        function paintNode(node, changed, write) {
            if (!changed) {
                if (node.gbHtml !== undefined) node.innerHTML = node.gbHtml;
                delete node.gbHtml;
                return;
            }
            if (node.gbHtml === undefined) node.gbHtml = node.innerHTML;
            write();
        }

        function number(text) { return Number(String(text).replace(',', '.')); }

        function paint() {
            if (!page) return;
            page.querySelectorAll('[data-gb-field]').forEach(function (node) {
                var field = editor.field(node.getAttribute('data-gb-field'));
                if (!field) return;
                var value = editor.value(node.getAttribute('data-gb-field'));
                // Le bouton de retouche peut se trouver dans la balise : il est conservé.
                var button = node.querySelector(':scope > .gb-live-edit');
                paintNode(node, value !== field.original, function () {
                    setText(node, field, value || node.getAttribute('data-gb-empty') || '');
                });
                if (!button) return;
                var copy = node.querySelector(':scope > .gb-live-edit');
                if (!copy) node.appendChild(button);
                else if (copy !== button) copy.replaceWith(button);
            });
            page.querySelectorAll('[data-gb-min]').forEach(function (node) {
                var keys = node.getAttribute('data-gb-min').split(' ').filter(function (key) { return editor.field(key); });
                var changed = keys.some(function (key) { return editor.value(key) !== editor.field(key).original; });
                paintNode(node, changed, function () {
                    node.textContent = keys.map(function (key) { return editor.value(key); })
                        .sort(function (a, b) { return number(a) - number(b); })[0];
                });
            });
        }

        function addFields(fields) {
            Object.keys(fields).forEach(function (key) {
                var f = fields[key];
                var price = f.type === 'price';
                editor.add(key, f.label, f.value, {
                    kind: f.kind, id: f.id, type: f.type, context: f.context, required: f.required, max: f.max,
                    price: price,
                    multiline: f.type === 'multiline' || f.type === 'paragraphs',
                    short: price || f.kind === 'format',
                    startsRow: f.kind === 'format'
                });
            });
        }

        function prepare() {
            var doc = frame.contentDocument;
            var data = doc && doc.getElementById('gbHomeLiveData');
            if (!data) {
                status.textContent = labels.unavailable;
                return;
            }
            if (doc === page) return;
            page = doc;
            addFields(JSON.parse(data.textContent));

            var style = doc.createElement('link');
            style.rel = 'stylesheet';
            style.href = '/css/apercu-accueil.css';
            doc.head.appendChild(style);

            items = Array.prototype.slice.call(doc.querySelectorAll('[data-gb-item]'));
            items.forEach(function (item, index) {
                item.setAttribute('data-gb-index', index);
                var button = doc.createElement('button');
                button.type = 'button';
                button.className = 'gb-live-edit';
                button.textContent = '✎';
                button.title = labels.edit;
                button.setAttribute('aria-label', labels.edit + ' : ' + item.getAttribute('data-gb-item'));
                item.appendChild(button);
            });

            // Dans l'aperçu, rien ne navigue et rien ne s'envoie.
            doc.addEventListener('click', function (event) {
                var target = event.target;
                var item = target.closest('[data-gb-item]');
                if (target.closest('a[href]')) event.preventDefault();
                if (!item || target.closest('summary')) return;
                event.preventDefault();
                event.stopPropagation();
                open(Number(item.getAttribute('data-gb-index')), target);
            }, true);
            doc.addEventListener('submit', function (event) {
                event.preventDefault();
                event.stopPropagation();
            }, true);

            var opened = editor.openedId();
            if (opened !== null) highlight(opened);
            paint();
            status.textContent = restored.message || labels.ready;
            if (restored.scroll) doc.defaultView.scrollTo({ top: restored.scroll, behavior: 'instant' });
            if (restored.window) window.scrollTo(0, restored.window);
            restored = {};
        }

        function showDevice(device) {
            frame.classList.toggle('is-phone', device === 'phone');
            preview.classList.toggle('is-wide', device === 'wide');
            root.querySelectorAll('[data-gb-live-device]').forEach(function (button) {
                button.setAttribute('aria-pressed', button.getAttribute('data-gb-live-device') === device ? 'true' : 'false');
            });
        }

        root.querySelectorAll('[data-gb-live-device]').forEach(function (button) {
            button.addEventListener('click', function () { showDevice(button.getAttribute('data-gb-live-device')); });
        });
        if (restored.wide) showDevice('wide');
        stageSize.disconnect();
        stageSize.observe(root.querySelector('.gb-home-live-stage'));

        frame.addEventListener('load', prepare);
        if (frame.contentDocument && frame.contentDocument.readyState === 'complete' && frame.contentDocument.getElementById('gbHomeLiveData')) prepare();

        root.gbLeaveMessage = labels.leave;
    }

    function readState() {
        try {
            var state = JSON.parse(sessionStorage.getItem(storageKey)) || {};
            sessionStorage.removeItem(storageKey);
            return state;
        } catch (error) {
            return {};
        }
    }

    function writeState(state) {
        try { sessionStorage.setItem(storageKey, JSON.stringify(state)); } catch (error) { /* le rechargement suffit */ }
    }

    // Enregistrer un bloc recharge l'aperçu : on prévient avant de perdre des retouches.
    // Les envois qui quittent la page sont déjà couverts par l'avertissement du navigateur.
    document.addEventListener('submit', function (event) {
        var root = document.getElementById('gbHomeLive');
        var form = event.target;
        if (!root || !editor || !editor.pending().length || form.method !== 'post') return;
        if (form.hasAttribute('data-gb-noajax') || form.querySelector('input[type=file], textarea.gb-richtext')) return;
        if (window.confirm(root.gbLeaveMessage)) return;
        event.preventDefault();
        event.stopImmediatePropagation();
    }, true);

    document.addEventListener('gb:content-replaced', init);
    init();
})();
