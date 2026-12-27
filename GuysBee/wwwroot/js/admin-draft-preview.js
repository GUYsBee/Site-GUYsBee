// « Prévisualiser » : montre la page du site avec la saisie en cours, sans enregistrer,
// dans les fenêtres de modification comme pour les formulaires des pages.
(function () {
    var request = 0;
    var pending = null;

    function parts(modal) {
        var view = modal.querySelector('.gb-draft-view');
        var body = modal.querySelector('.modal-body');
        if (!view) {
            view = document.querySelector('[data-gb-draft-template]').content.firstElementChild.cloneNode(true);
            modal.querySelector('.modal-footer').before(view);
        }
        return { body: body, view: view, button: modal.querySelector('[data-gb-draft-toggle]') };
    }

    function show(modal, on) {
        var p = parts(modal);
        modal.classList.toggle('gb-draft-on', on);
        if (p.body) p.body.hidden = on;
        p.view.hidden = !on;
        if (p.button) {
            p.button.setAttribute('aria-pressed', on ? 'true' : 'false');
            p.button.textContent = on ? '\u2190 ' + p.button.dataset.editLabel : p.button.dataset.previewLabel;
        }
        if (!on) {
            request++;
            p.view.querySelector('[data-gb-draft-frame]').removeAttribute('srcdoc');
        }
    }

    function normalize(text) {
        return (text || '').replace(/\s+/g, ' ').trim().toLowerCase();
    }

    function searchedTerm(form) {
        var names = ['title', 'name', 'label', 'question', 'author', 'caption', 'message'];
        for (var i = 0; i < names.length; i++) {
            var field = form.querySelector('[name="' + names[i] + '" i], [name="Input.' + names[i] + '" i]');
            if (field && normalize(field.value)) return normalize(field.value);
        }
        return '';
    }

    function outline(element) {
        element.style.outline = '3px dashed #c98500';
        element.style.outlineOffset = '6px';
    }

    // Montre et entoure la fiche en cours dans la page, et y simule la photo choisie.
    function focusItem(doc, term, photo) {
        if (!term) return { visible: true, photo: false };

        var selectors = ['main h1, main h2, main h3, main h4, main summary', 'main strong, main figcaption, main dt, .gb-annonce *', 'main p, main li, main a, header a'];
        var found = null;
        for (var s = 0; s < selectors.length && !found; s++) {
            found = Array.prototype.find.call(doc.querySelectorAll(selectors[s]), function (el) {
                return normalize(el.textContent).indexOf(term) >= 0;
            });
        }
        found = found || Array.prototype.find.call(doc.querySelectorAll('main img[alt]'), function (img) {
            return normalize(img.alt).indexOf(term) >= 0;
        });
        if (!found) return { visible: false, photo: false };

        for (var parent = found.closest('details'); parent; parent = parent.parentElement && parent.parentElement.closest('details')) parent.open = true;
        var card = found.closest('article, li, figure, details, [class*="card"]') || found;
        outline(card);
        found.scrollIntoView({ block: 'center' });

        var image = photo && (card.tagName === 'IMG' ? card : card.querySelector('img'));
        if (image) {
            var holder = image.closest('picture');
            if (holder) holder.querySelectorAll('source').forEach(function (source) { source.remove(); });
            image.removeAttribute('srcset');
            image.src = URL.createObjectURL(photo);
        }
        return { visible: found.getClientRects().length > 0, photo: !!image };
    }

    function render(modal, form, url, term) {
        var view = parts(modal).view;
        var frame = view.querySelector('[data-gb-draft-frame]');
        var message = view.querySelector('[data-gb-draft-message]');
        var labels = view.dataset;
        var current = ++request;

        if (window.tinymce) window.tinymce.triggerSave();
        var data = new FormData(form);
        Array.from(data.entries()).forEach(function (entry) {
            if (entry[1] instanceof File) data.delete(entry[0]);
        });

        // Ce qui est masqué, désactivé ou en brouillon est montré quand même, avec une mention.
        var hidden = false;
        Array.prototype.forEach.call(form.elements, function (box) {
            if (box.type === 'checkbox' && /^(input\.)?(is(visible|published|active)|enabled)$/i.test(box.name) && !box.checked) {
                data.set(box.name, 'true');
                hidden = true;
            }
        });
        var status = form.querySelector('select[name=status]');
        if (status && status.value !== 'Published' && status.value !== '1') {
            data.set('status', 'Published');
            hidden = true;
        }

        var file = Array.from(form.querySelectorAll('input[type=file]'))
            .map(function (input) { return input.files[0]; })
            .find(Boolean);
        var announcement = /\/annonce/i.test(form.action);

        show(modal, true);
        message.textContent = labels.loading;
        frame.removeAttribute('srcdoc');

        fetch(form.action, { method: 'POST', body: data, credentials: 'same-origin', headers: { 'X-GB-Apercu': url } })
            .then(function (response) {
                var error = response.headers.get('X-GB-Apercu-Erreur');
                if (!response.ok || response.redirected) throw error;
                return response.text().then(function (html) { return { html: html, error: error }; });
            })
            .then(function (result) {
                if (current !== request) return;
                frame.onload = function () {
                    if (current !== request || !frame.getAttribute('srcdoc')) return;
                    var doc = frame.contentDocument;
                    // Les messages flottants du site cacheraient la fiche à vérifier.
                    doc.querySelectorAll('dialog[open]').forEach(function (dialog) { dialog.close(); });
                    // L'aperçu reste sur la page : ses liens et formulaires sont sans effet.
                    doc.addEventListener('click', function (e) { if (e.target.closest('a[href]')) e.preventDefault(); }, true);
                    doc.addEventListener('submit', function (e) { e.preventDefault(); e.stopPropagation(); }, true);
                    // Une annonce déjà fermée par ce navigateur est montrée quand même.
                    var banner = announcement && doc.querySelector('[data-gb-annonce]');
                    if (banner) {
                        banner.hidden = false;
                        outline(banner);
                    }
                    var item = banner ? { visible: true, photo: false } : focusItem(doc, term, file);
                    var notes = [];
                    if (result.error) notes.push(labels.refused + ' ' + decodeURIComponent(result.error));
                    if (hidden) notes.push(labels.hiddenNote);
                    if (!item.visible) notes.push(labels.missingNote);
                    if (file) notes.push(item.photo ? labels.photoNote : labels.photoLater);
                    message.textContent = notes.join(' ');
                };
                frame.srcdoc = result.html;
                fit(view);
            })
            .catch(function (error) {
                if (current !== request) return;
                message.textContent = typeof error === 'string' ? labels.refused + ' ' + decodeURIComponent(error) : labels.failed;
            });
    }

    // « Ordinateur » : page rendue en 1280 px de large puis réduite à la largeur disponible.
    function fit(view) {
        var stage = view.querySelector('.gb-draft-stage');
        var scale = view.dataset.device === 'wide' && stage.clientWidth ? Math.min(1, stage.clientWidth / 1280) : 1;
        stage.style.setProperty('--gb-draft-scale', scale);
    }

    document.addEventListener('click', function (e) {
        var toggle = e.target.closest('[data-gb-draft-toggle]');
        if (toggle) {
            var modal = toggle.closest('.modal');
            var form = modal.querySelector('.modal-body form');
            if (modal.classList.contains('gb-draft-on')) show(modal, false);
            else if (form.reportValidity()) {
                render(modal, form, toggle.dataset.gbDraftToggle,
                    searchedTerm(form) || normalize(modal.querySelector('.modal-title').textContent));
            }
            return;
        }

        var button = e.target.closest('[data-gb-page-preview]');
        if (button) {
            if (!button.form.reportValidity()) return;
            var overlay = document.getElementById('gbDraftModal');
            pending = button.form;
            window.bootstrap.Modal.getOrCreateInstance(overlay).show();
            render(overlay, button.form, button.dataset.gbPagePreview, normalize(button.dataset.term) || searchedTerm(button.form));
            return;
        }

        if (e.target.closest('[data-gb-draft-save]')) {
            var target = pending;
            var dialog = document.getElementById('gbDraftModal');
            dialog.addEventListener('hidden.bs.modal', function () { target.requestSubmit(); }, { once: true });
            window.bootstrap.Modal.getOrCreateInstance(dialog).hide();
            return;
        }

        var device = e.target.closest('[data-gb-draft-device]');
        if (device) {
            var view = device.closest('.gb-draft-view');
            view.dataset.device = device.dataset.gbDraftDevice;
            view.querySelectorAll('[data-gb-draft-device]').forEach(function (b) {
                b.setAttribute('aria-pressed', b === device ? 'true' : 'false');
            });
            fit(view);
        }
    });

    window.addEventListener('resize', function () {
        document.querySelectorAll('.gb-draft-on .gb-draft-view').forEach(fit);
    });

    document.addEventListener('shown.bs.modal', function (e) {
        e.target.querySelectorAll('.gb-draft-view:not([hidden])').forEach(fit);
    });
    document.addEventListener('hidden.bs.modal', function (e) {
        if (!e.target.querySelector('.gb-draft-view')) return;
        show(e.target, false);
        // La fenêtre commune reste toujours en grand format.
        if (e.target.id === 'gbDraftModal') e.target.classList.add('gb-draft-on');
    });
    // « Enregistrer » depuis l'aperçu : la saisie doit être de nouveau visible si un champ est à corriger.
    document.addEventListener('invalid', function (e) {
        var modal = e.target.closest && e.target.closest('.modal.gb-draft-on');
        if (modal) show(modal, false);
    }, true);
})();
