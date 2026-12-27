// Apparence de la carte : ambiance, couleurs, polices, photos, mise en page, ordre et étiquettes.
// Tout est lu dans les champs du formulaire, ce qui permet de l'enregistrer dans un modèle.
window.gbCarteDesign = function (root, data) {
    var labels = data.labels;
    var COLORS = ['dark', 'accent', 'paper', 'card', 'price'];
    var THEMES = {
        miel: {
            dark: '#2b2118', accent: '#f5b700', paper: '#fff6dd', card: '#ffffff', price: '#9a5b00',
            paperEnd: '#ffe7a8', tint: '#ffe9ae', offerPrice: '#ffd96b', muted: '#6b6253',
            comb: 'rgba(227, 155, 18, .14)', placeholder: '#fce29a'
        },
        nuit: { dark: '#0d1322', accent: '#f2c14e', paper: '#1b2438', card: '#253250', price: '#f2c14e', paperEnd: '#121a2b' },
        nature: { dark: '#1f3a2b', accent: '#e9b949', paper: '#f1f5e8', card: '#ffffff', price: '#3f6b2a', paperEnd: '#d9e6c8' },
        printemps: { dark: '#5b2a4a', accent: '#f29fb5', paper: '#fff3f6', card: '#ffffff', price: '#a23b66', paperEnd: '#fcdbe4' },
        fetes: { dark: '#5a0f16', accent: '#e8c36a', paper: '#fbf3e6', card: '#fffdf8', price: '#8c1d24', paperEnd: '#f0dfc2' },
        lavande: { dark: '#2e2557', accent: '#c7b3f5', paper: '#f4f0ff', card: '#ffffff', price: '#5b3fa6', paperEnd: '#e3daf9' },
        epure: { dark: '#1f1f1f', accent: '#f5b700', paper: '#ffffff', card: '#f6f3ec', price: '#1f1f1f', paperEnd: '#ffffff' }
    };
    // Les fêtes (couleurs, dessins, décor) viennent du serveur.
    data.holidays.forEach(function (h) {
        THEMES[h.id] = Object.assign({}, h.colors, { motif: h.motif, ornament: h.ornament });
        if (!THEMES[h.id].card) THEMES[h.id].card = '#ffffff';
        if (!THEMES[h.id].price) THEMES[h.id].price = '#9a5b00';
    });

    var photosById = {};
    data.photos.forEach(function (p) { photosById[p.id] = p; });
    var fontsById = {};
    data.fonts.forEach(function (f) { fontsById[f.id] = f; });

    function field(name) { return root.querySelector('[data-gb-design="' + name + '"]'); }
    var themeInputs = root.querySelectorAll('[data-gb-design="theme"]');
    var colorInputs = {};
    COLORS.forEach(function (key) { colorInputs[key] = root.querySelector('[data-gb-carte-color="' + key + '"]'); });

    function theme() {
        var checked = Array.prototype.filter.call(themeInputs, function (i) { return i.checked; })[0];
        return THEMES[checked && checked.value] || THEMES.miel;
    }

    /* ---------- Couleurs, toujours lisibles ---------- */

    function rgb(hex) { return [1, 3, 5].map(function (i) { return parseInt(hex.substr(i, 2), 16); }); }
    function alpha(hex, a) { return 'rgba(' + rgb(hex).join(', ') + ', ' + a + ')'; }
    function mix(a, b, ratio) {
        var x = rgb(a), y = rgb(b);
        return '#' + x.map(function (v, i) { return Math.round(v + (y[i] - v) * ratio).toString(16).padStart(2, '0'); }).join('');
    }
    function luminance(hex) {
        var c = rgb(hex).map(function (v) {
            v /= 255;
            return v <= .03928 ? v / 12.92 : Math.pow((v + .055) / 1.055, 2.4);
        });
        return .2126 * c[0] + .7152 * c[1] + .0722 * c[2];
    }
    function contrast(a, b) {
        var x = luminance(a), y = luminance(b);
        return (Math.max(x, y) + .05) / (Math.min(x, y) + .05);
    }
    // La couleur choisie si elle se lit sur ce fond, sinon blanc ou brun foncé.
    function readable(color, background, minimum) {
        if (contrast(color, background) >= (minimum || 4.5)) return color;
        return contrast('#ffffff', background) >= contrast('#1f1a14', background) ? '#ffffff' : '#1f1a14';
    }

    function palette() {
        var preset = theme();
        var base = {};
        var custom = false;
        COLORS.forEach(function (key) {
            base[key] = colorInputs[key].value.toLowerCase();
            if (base[key] !== preset[key]) custom = true;
        });
        var extra = custom ? {} : preset;
        var tint = extra.tint || mix(base.accent, '#ffffff', .65);
        var onCard = readable(base.dark, base.card);
        return {
            dark: base.dark,
            accent: base.accent,
            paper: base.paper,
            paperEnd: extra.paperEnd || mix(base.paper, base.accent, .2),
            card: base.card,
            onDark: readable('#ffffff', base.dark),
            accentOnDark: readable(base.accent, base.dark, 3),
            tintOnDark: readable(tint, base.dark),
            offerPriceOnDark: readable(extra.offerPrice || mix(base.accent, '#ffffff', .35), base.dark),
            onPaper: readable(base.dark, base.paper),
            onCard: onCard,
            priceOnCard: readable(base.price, base.card),
            promoOnCard: readable('#a8321f', base.card),
            mutedOnCard: readable(extra.muted || mix(onCard, base.card, .3), base.card),
            onAccent: readable(base.dark, base.accent),
            comb: extra.comb || alpha(base.accent, .14),
            motifOnPaper: contrast(base.accent, base.paper) >= 1.8 ? base.accent : mix(base.accent, base.dark, .4),
            headerComb: alpha(base.accent, .16),
            divider: alpha(base.accent, .35),
            dots: alpha(readable(base.price, base.card), .35),
            placeholder: extra.placeholder || mix(base.accent, base.card, .55),
            placeholderLine: alpha(base.price, .35),
            shade: function (a) { return alpha(base.dark, a); }
        };
    }

    function syncColors() {
        var preset = theme();
        COLORS.forEach(function (key) { colorInputs[key].value = preset[key]; });
    }

    /* ---------- Photos ---------- */

    var target = root.querySelector('[data-gb-carte-photo-target]');
    var preview = root.querySelector('[data-gb-carte-photo-preview]');
    var noPhoto = root.querySelector('[data-gb-carte-photo-none]');
    var sliders = root.querySelectorAll('[data-gb-carte-focus]');
    var dialog = root.querySelector('[data-gb-carte-picker]');
    var grid = root.querySelector('[data-gb-carte-picker-grid]');
    var syncToggle = null; // libellé du bouton photo de la fenêtre de correction

    function chosenPhotos() {
        try { return JSON.parse(field('photos').value || '{}') || {}; } catch (error) { return {}; }
    }

    function productOf(key) {
        return data.products.filter(function (p) { return 'p' + p.id === key; })[0];
    }

    function defaultPhotoId(key) {
        if (key === 'header') return data.backgroundId;
        var product = productOf(key);
        return product ? product.photoId : null;
    }

    // Photo retenue (0 : aucune) et cadrage, pour le haut de l'image ou un produit.
    function photoChoice(key, chosen) {
        var saved = (chosen || chosenPhotos())[key] || {};
        var id = saved.id === 0 || photosById[saved.id] ? saved.id : defaultPhotoId(key);
        return { id: id || 0, x: saved.x === undefined ? 50 : saved.x, y: saved.y === undefined ? 50 : saved.y, zoom: saved.zoom || 1 };
    }

    function photo(key, chosen) {
        var choice = photoChoice(key, chosen);
        var item = photosById[choice.id];
        if (!item) return null;
        return { url: key === 'header' ? item.large : item.src, focus: choice };
    }

    function changed(input) { input.dispatchEvent(new Event('input', { bubbles: true })); }

    function storePhoto(key, values) {
        var chosen = chosenPhotos();
        if (values) chosen[key] = values;
        else delete chosen[key];
        field('photos').value = Object.keys(chosen).length ? JSON.stringify(chosen) : '';
        changed(field('photos'));
    }

    function refreshPhotoPanel() {
        var choice = photoChoice(target.value);
        var item = photosById[choice.id];
        preview.hidden = !item;
        noPhoto.hidden = !!item;
        if (item) {
            preview.src = item.thumb;
            preview.alt = item.alt;
        }
        sliders.forEach(function (slider) {
            slider.value = choice[slider.getAttribute('data-gb-carte-focus')];
            slider.disabled = !item;
        });
        if (syncToggle) syncToggle();
    }

    function choosePhoto(key, id) {
        if (id === undefined) storePhoto(key, null);
        else storePhoto(key, { id: id, x: 50, y: 50, zoom: 1 });
        var background = root.querySelector('[data-gb-carte-background]');
        if (key === 'header' && id && background && !background.checked) {
            background.checked = true;
            changed(background);
        }
        refreshPhotoPanel();
    }

    function photoHidden(key, chosen) { return ((chosen || chosenPhotos())[key] || {}).id === 0; }

    // Affiche ou retire la photo sans ouvrir la liste ; le choix et le cadrage précédents sont retrouvés.
    function photoToggle(key) {
        var background = key === 'header' ? root.querySelector('[data-gb-carte-background]') : null;
        if (key === 'header' ? !background : field('size').value === 'none') return null;
        function visible() { return background ? background.checked : !photoHidden(key); }
        function text() { return visible() ? labels.hidePhoto : labels.showPhoto; }
        var button = actionButton(text(), function () {
            if (background) {
                background.checked = !background.checked;
                changed(background);
                background.dispatchEvent(new Event('change', { bubbles: true }));
            } else {
                var saved = chosenPhotos()[key];
                storePhoto(key, visible() ? { id: 0, before: saved } : saved.before);
                refreshPhotoPanel();
            }
            button.textContent = text();
        });
        syncToggle = function () { button.textContent = text(); };
        return button;
    }

    function targetName(key) {
        if (key === 'header') return labels.headerPhoto;
        var product = productOf(key);
        return labels.photoFor + ' ' + (product ? product.name : '');
    }

    function element(tag, className, text) {
        var node = document.createElement(tag);
        if (className) node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    function actionButton(text, action, className) {
        var button = element('button', className || 'btn btn-outline-dark btn-sm', text);
        button.type = 'button';
        button.addEventListener('click', action);
        return button;
    }

    function openPicker(key) {
        target.value = key;
        refreshPhotoPanel();
        var current = photoChoice(key).id;
        root.querySelector('[data-gb-carte-picker-title]').textContent = targetName(key);
        grid.textContent = '';
        function pick(id) {
            return function () {
                choosePhoto(key, id);
                dialog.close();
            };
        }
        var top = element('div', 'gb-carte-photo-choices');
        top.appendChild(actionButton(labels.originalPhoto, pick(undefined)));
        if (key !== 'header') top.appendChild(actionButton(labels.noPhoto, pick(0)));
        grid.appendChild(top);

        var product = productOf(key);
        var own = product ? product.photoIds.map(function (id) { return photosById[id]; }).filter(Boolean) : [];
        var others = data.photos.filter(function (p) { return own.indexOf(p) < 0; });
        function list(items, heading) {
            if (!items.length) return;
            if (heading) grid.appendChild(element('h3', 'gb-carte-photo-heading', heading));
            var group = element('div', 'gb-carte-photo-list');
            items.forEach(function (item) {
                var button = actionButton('', pick(item.id), 'gb-carte-photo-option');
                button.setAttribute('aria-pressed', item.id === current ? 'true' : 'false');
                var img = element('img');
                img.src = item.thumb;
                img.alt = item.alt;
                img.loading = 'lazy';
                button.appendChild(img);
                group.appendChild(button);
            });
            grid.appendChild(group);
        }
        list(own, labels.productPhotos);
        list(others, own.length ? data.labels.otherPhotos : '');
        dialog.showModal();
    }

    target.addEventListener('change', refreshPhotoPanel);
    sliders.forEach(function (slider) {
        slider.addEventListener('input', function () {
            var choice = photoChoice(target.value);
            choice[slider.getAttribute('data-gb-carte-focus')] = Number(slider.value);
            storePhoto(target.value, choice);
        });
    });
    root.querySelector('[data-gb-carte-photo-pick]').addEventListener('click', function () { openPicker(target.value); });
    root.querySelector('[data-gb-carte-photo-reset]').addEventListener('click', function () { choosePhoto(target.value); });
    root.querySelector('[data-gb-carte-picker-close]').addEventListener('click', function () { dialog.close(); });

    /* ---------- Ordre ---------- */

    var BLOCKS = {
        range: { items: data.ranges, key: 'id', name: 'name', field: 'rangeOrder' },
        group: { items: data.groups, key: 'key', name: 'title', field: 'groupOrder' }
    };

    // Les blocs sans rang connu (nouveaux) suivent les autres.
    function ordered(kind) {
        var block = BLOCKS[kind];
        var order = field(block.field).value.split(',').filter(Boolean);
        function rank(item) {
            var i = order.indexOf(String(item[block.key]));
            return i < 0 ? order.length : i;
        }
        return block.items.slice().sort(function (a, b) { return rank(a) - rank(b); });
    }

    function renderOrder(kind, focus) {
        var block = BLOCKS[kind];
        var list = root.querySelector('[data-gb-carte-order="' + kind + '"]');
        var items = ordered(kind);
        list.textContent = '';
        items.forEach(function (item, index) {
            var li = element('li', 'gb-carte-order-item');
            li.appendChild(element('span', '', item[block.name]));
            [[-1, '↑', labels.moveUp], [1, '↓', labels.moveDown]].forEach(function (move) {
                var button = actionButton(move[1], function () {
                    var keys = items.map(function (i) { return String(i[block.key]); });
                    keys.splice(index + move[0], 0, keys.splice(index, 1)[0]);
                    field(block.field).value = keys.join(',');
                    changed(field(block.field));
                    renderOrder(kind, { key: String(item[block.key]), direction: move[0] });
                });
                button.setAttribute('aria-label', move[2] + ' : ' + item[block.name]);
                button.disabled = index + move[0] < 0 || index + move[0] >= items.length;
                li.appendChild(button);
            });
            list.appendChild(li);
            if (focus && focus.key === String(item[block.key])) {
                var buttons = li.querySelectorAll('button');
                var wanted = buttons[focus.direction < 0 ? 0 : 1];
                (wanted.disabled ? buttons[focus.direction < 0 ? 1 : 0] : wanted).focus();
            }
        });
    }

    /* ---------- Étiquettes ---------- */

    var BADGES = { new: labels.badgeNew, favorite: labels.badgeFavorite, promo: labels.badgePromo };

    function gift(productId) {
        var box = root.querySelector('[data-gb-carte-gift="' + productId + '"]');
        return !!box && box.checked;
    }

    function badge(productId, hasPromo) {
        var select = root.querySelector('[data-gb-carte-badge="' + productId + '"]');
        var value = select ? select.value : '';
        if (value === 'custom') return root.querySelector('[data-gb-carte-badge-text="' + productId + '"]').value.trim();
        if (value) return BADGES[value] || '';
        if (gift(productId)) return field('giftLabel').value.trim();
        return hasPromo && field('autoPromo') && field('autoPromo').checked ? labels.badgePromo : '';
    }

    function syncBadges() {
        root.querySelectorAll('[data-gb-carte-badge]').forEach(function (select) {
            var text = root.querySelector('[data-gb-carte-badge-text="' + select.getAttribute('data-gb-carte-badge') + '"]');
            text.hidden = select.value !== 'custom';
        });
    }

    root.addEventListener('change', function (event) {
        if (event.target.getAttribute('data-gb-design') === 'theme') syncColors();
        if (event.target.hasAttribute('data-gb-carte-badge')) syncBadges();
        if (event.target.hasAttribute('data-gb-carte-background') || event.target === field('size')) {
            if (syncToggle) syncToggle();
        }
    });
    root.querySelector('[data-gb-carte-colors-reset]').addEventListener('click', function () {
        syncColors();
        changed(colorInputs.dark);
    });

    /* ---------- Raccourcis depuis l'aperçu ---------- */

    function showPanel(name) {
        var panel = root.querySelector('[data-gb-carte-panel="' + name + '"]');
        panel.open = true;
        return panel;
    }

    function shortcuts(zoneId, container) {
        var row = element('div', 'gb-carte-editor-shortcuts');
        var productId = zoneId.indexOf('product:') === 0 ? zoneId.slice('product:'.length) : null;
        if (productId || zoneId === 'header') {
            var key = productId ? 'p' + productId : 'header';
            var toggle = photoToggle(key);
            row.appendChild(actionButton(productId ? labels.changePhoto : labels.changeHeaderPhoto, function () {
                openPicker(key);
            }));
            if (toggle) row.appendChild(toggle);
        }
        if (productId) {
            row.appendChild(actionButton(labels.changeBadge, function () {
                showPanel('decor');
                var select = root.querySelector('[data-gb-carte-badge="' + productId + '"]');
                select.scrollIntoView({ block: 'center' });
                select.focus({ preventScroll: true });
            }));
        }
        if (row.children.length) container.appendChild(row);
    }

    function fontFace(id) {
        var font = fontsById[id];
        return font && font.url ? { family: font.family, url: font.url } : null;
    }

    // « » : ce que prévoit l'ambiance ; « none » : rien.
    function decor(name) {
        var value = field(name).value;
        if (value === 'none') return '';
        return value || theme()[name] || '';
    }

    function current() {
        var title = field('titleFont').value, body = field('bodyFont').value;
        var chosen = chosenPhotos();
        return {
            colors: palette(),
            titleStack: fontsById[title] ? fontsById[title].stack : null,
            bodyStack: fontsById[body] ? fontsById[body].stack : null,
            fontFaces: [fontFace(title), fontFace(body)].filter(Boolean),
            titleScale: Number(field('titleSize').value) || 1,
            columns: Number(field('columns').value) || 0,
            place: field('place').value,
            shape: field('shape').value,
            size: field('size').value,
            logo: field('logo').checked,
            comb: field('comb').checked,
            drips: field('drips').checked,
            motif: decor('motif'),
            motifAmount: Number(field('motifAmount').value) || 1,
            motifSize: Number(field('motifSize').value) || 1,
            ornament: decor('ornament'),
            offersFirst: field('offersFirst').checked,
            ranges: ordered('range'),
            groups: ordered('group'),
            photo: function (key) { return photo(key, chosen); },
            photoHidden: function (key) { return photoHidden(key, chosen); },
            badge: badge,
            gift: gift
        };
    }

    function refresh() {
        syncBadges();
        refreshPhotoPanel();
        renderOrder('range');
        renderOrder('group');
    }

    refresh();
    return { current: current, refresh: refresh, shortcuts: shortcuts };
};
