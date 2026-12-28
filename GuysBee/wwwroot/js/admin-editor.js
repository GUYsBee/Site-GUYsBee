// Initialisation de l'éditeur visuel pour toutes les zones de texte `.gb-richtext`.
// TinyMCE est servi localement (aucun appel à un service tiers).
document.addEventListener('DOMContentLoaded', function () {
    var english = document.documentElement.lang === 'en';
    var photoBlockMax = 12;
    if (typeof tinymce === 'undefined') {
        var firstArea = document.querySelector('textarea.gb-richtext, textarea.gb-richtext-compact');
        if (firstArea) {
            var notice = document.createElement('p');
            notice.className = 'gb-admin-help';
            notice.setAttribute('role', 'status');
            notice.textContent = english
                ? 'The visual editor is unavailable. You can still edit and save the HTML.'
                : 'L’éditeur visuel est indisponible. Vous pouvez toujours modifier et enregistrer le HTML.';
            firstArea.insertAdjacentElement('beforebegin', notice);
        }
        return;
    }

    var canUpload = !!document.querySelector('textarea.gb-richtext[data-upload-url]');

    // Reprend les polices choisies pour le site : ce qui est vu dans l'éditeur est ce qui s'affichera.
    var fonts = window.gbEditorFonts || {};
    function fontFor(el) { return (el.dataset.font === 'brand' ? fonts.brand : null) || fonts.text || 'sans-serif'; }
    var IMG_CSS = 'img { max-width: 100%; height: auto; display: block; margin: 1rem 0; border-radius: 8px; }'
        + '.gb-content-photo-block { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 150px), 1fr)); gap: 8px; clear: both; margin: 1.25rem 0; padding: 8px; border: 2px dashed #c98a00; border-radius: 12px; background: #fff8e8; }'
        + '.gb-content-photo-block img { width: 100%; margin: 0; aspect-ratio: 4 / 3; object-fit: cover; }';

    function escapeHtml(value) {
        return value.replace(/[&<>"']/g, function (character) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[character];
        });
    }

    function uploadPhoto(file, uploadUrl) {
        var data = new FormData();
        var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
        data.append('file', file);
        if (tokenInput) { data.append('__RequestVerificationToken', tokenInput.value); }
        return fetch(uploadUrl, { method: 'POST', body: data, credentials: 'same-origin' })
            .then(function (response) {
                return response.json().then(function (json) { return { ok: response.ok, json: json }; });
            })
            .then(function (result) {
                if (!result.ok || !result.json.location) {
                    throw new Error(result.json.error || (english ? 'Upload failed.' : 'Envoi impossible.'));
                }
                return result.json;
            });
    }

    function selectedPhotoBlock(editor) {
        var node = editor.selection.getNode();
        var block = node && node.closest ? node.closest('[data-gb-photo-block]') : null;
        return block && editor.getBody().contains(block) ? block : null;
    }

    function movePhotoBlock(editor, direction) {
        var block = selectedPhotoBlock(editor);
        if (!block) { return; }
        editor.undoManager.transact(function () {
            if (direction < 0 && block.previousElementSibling) {
                block.parentNode.insertBefore(block, block.previousElementSibling);
            } else if (direction > 0 && block.nextElementSibling) {
                block.parentNode.insertBefore(block, block.nextElementSibling.nextSibling);
            }
            editor.selection.select(block.querySelector('img') || block);
            editor.nodeChanged();
        });
    }

    function removePhotoBlock(editor) {
        var block = selectedPhotoBlock(editor);
        if (!block) { return; }
        editor.undoManager.transact(function () {
            var after = block.nextSibling;
            editor.dom.remove(block);
            if (after) editor.selection.select(after, true);
            editor.nodeChanged();
        });
    }

    function addPhotoBlock(editor) {
        var uploadUrl = editor.getElement().dataset.uploadUrl;
        if (!uploadUrl) {
            editor.notificationManager.open({
                text: english ? 'Photo upload is unavailable in this editor.' : 'L’ajout de photos est indisponible dans cet éditeur.',
                type: 'warning'
            });
            return;
        }
        var targetBlock = selectedPhotoBlock(editor);
        var available = photoBlockMax - (targetBlock ? targetBlock.querySelectorAll('img').length : 0);
        if (available <= 0) {
            editor.notificationManager.open({
                text: english ? 'This photo block already contains 12 photos.' : 'Ce bloc contient déjà 12 photos.',
                type: 'warning'
            });
            return;
        }
        var picker = document.createElement('input');
        picker.type = 'file';
        picker.accept = 'image/jpeg,image/png,image/webp';
        picker.multiple = true;
        picker.dataset.gbNoCrop = '';
        picker.hidden = true;
        document.body.appendChild(picker);
        picker.addEventListener('change', function (event) {
            event.stopPropagation();
            var bookmark = editor.selection.getBookmark(2, true);
            var files = Array.from(picker.files || []);
            picker.remove();
            if (!files.length) { return; }
            if (files.length > available) {
                editor.notificationManager.open({
                    text: english
                        ? 'A photo block can contain at most 12 photos. Only the first available photos will be added.'
                        : 'Un bloc peut contenir 12 photos au maximum. Seules les premières photos disponibles seront ajoutées.',
                    type: 'warning'
                });
                files = files.slice(0, available);
            }
            editor.setProgressState(true);
            Promise.allSettled(files.map(function (file) { return uploadPhoto(file, uploadUrl); }))
                .then(function (results) {
                    var photos = results.filter(function (result) { return result.status === 'fulfilled'; })
                        .map(function (result) { return result.value; });
                    var errors = results.filter(function (result) { return result.status === 'rejected'; })
                        .map(function (result) { return result.reason && result.reason.message; })
                        .filter(Boolean);
                    editor.selection.moveToBookmark(bookmark);
                    if (photos.length) {
                        var images = photos.map(function (photo) {
                            return '<img src="' + escapeHtml(photo.location)
                                + '" srcset="' + escapeHtml(photo.srcset || '')
                                + '" sizes="(min-width: 800px) 48rem, calc(100vw - 2rem)" alt="'
                                + escapeHtml(photo.alt || '') + '" loading="lazy" decoding="async">';
                        }).join('');
                        editor.undoManager.transact(function () {
                            if (targetBlock && editor.getBody().contains(targetBlock)) {
                                targetBlock.insertAdjacentHTML('beforeend', images);
                                editor.selection.select(targetBlock.querySelector('img') || targetBlock);
                            } else {
                                editor.insertContent('<div class="gb-content-photo-block" data-gb-photo-block="true">' + images + '</div><p><br></p>');
                            }
                        });
                    }
                    if (errors.length) {
                        editor.notificationManager.open({ text: errors.join(' '), type: 'warning' });
                    }
                })
                .finally(function () { editor.setProgressState(false); });
        }, { once: true });
        picker.addEventListener('cancel', function () { picker.remove(); }, { once: true });
        picker.click();
    }

    function addPhotoBlockControls(editor) {
        editor.ui.registry.addButton('gbphotoblock', {
            icon: 'image',
            text: english ? 'Photo block' : 'Bloc photos',
            onAction: function () { addPhotoBlock(editor); }
        });
        editor.ui.registry.addButton('gbphotoblockup', {
            text: english ? 'Move up' : 'Monter',
            onAction: function () { movePhotoBlock(editor, -1); },
            onSetup: function (button) {
                var update = function () {
                    var block = selectedPhotoBlock(editor);
                    button.setEnabled(!!block && !!block.previousElementSibling);
                };
                editor.on('NodeChange', update);
                update();
                return function () { editor.off('NodeChange', update); };
            }
        });
        editor.ui.registry.addButton('gbphotoblockdown', {
            text: english ? 'Move down' : 'Descendre',
            onAction: function () { movePhotoBlock(editor, 1); },
            onSetup: function (button) {
                var update = function () {
                    var block = selectedPhotoBlock(editor);
                    button.setEnabled(!!block && !!block.nextElementSibling);
                };
                editor.on('NodeChange', update);
                update();
                return function () { editor.off('NodeChange', update); };
            }
        });
        editor.ui.registry.addButton('gbphotoblockremove', {
            icon: 'remove',
            text: english ? 'Remove block' : 'Retirer le bloc',
            onAction: function () { removePhotoBlock(editor); },
            onSetup: function (button) {
                var update = function () { button.setEnabled(!!selectedPhotoBlock(editor)); };
                editor.on('NodeChange', update);
                update();
                return function () { editor.off('NodeChange', update); };
            }
        });
    }

    function setupEditor(editor) {
        addPhotoBlockControls(editor);
        editor.on('init', function () {
            var el = editor.getElement();
            var css = (fonts.css || '') + IMG_CSS + (fonts.title ? ' h1, h2, h3 { font-family: ' + fonts.title + '; }' : '');
            editor.dom.addStyle(css);
            editor.getDoc().documentElement.lang = el.lang || document.documentElement.lang;
            editor.getBody().style.fontFamily = fontFor(el);
            if (el.dataset.font === 'brand') {
                var select = document.getElementById('BrandFont');
                if (select) {
                    select.addEventListener('change', function () {
                        editor.getBody().style.fontFamily = (fonts.stacks && fonts.stacks[select.value]) || fonts.brand || fonts.text || 'sans-serif';
                    });
                    select.dispatchEvent(new Event('change'));
                }
            }
        });
    }

    var full = {
        license_key: 'gpl',
        height: 420,
        min_height: 200,
        resize: true,
        menubar: false,
        branding: false,
        promotion: false,
        elementpath: false,
        plugins: 'lists link image table charmap wordcount',
        toolbar: 'undo redo | ' + (canUpload ? 'gbphotoblock | ' : '') + 'blocks fontsize | bold italic underline strikethrough | forecolor backcolor | alignleft aligncenter alignright alignjustify | bullist numlist outdent indent | link '
            + (canUpload ? 'image gbphotoblockup gbphotoblockdown gbphotoblockremove ' : '')
            + 'table charmap | removeformat',
        font_size_formats: '12px 14px 16px 18px 20px 24px 28px 32px 40px 48px',
        block_formats: english ? 'Paragraph=p; Heading 2=h2; Heading 3=h3; Quote=blockquote' : 'Paragraphe=p; Titre 2=h2; Titre 3=h3; Citation=blockquote',
        link_default_target: '_blank',
        relative_urls: false,
        convert_urls: false,
        // Le HTML est de toute façon assaini côté serveur avant enregistrement.
        paste_data_images: false,
        image_title: true,
        image_dimensions: false,
        images_file_types: 'jpg,jpeg,png,webp',
        automatic_uploads: true,
        images_upload_handler: function (blobInfo) {
            var area = document.querySelector('textarea.gb-richtext[data-upload-url]');
            var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
            if (!area) { return Promise.reject({ message: english ? 'Photo upload is unavailable here.' : 'Envoi de photo indisponible ici.', remove: true }); }
            var data = new FormData();
            data.append('file', blobInfo.blob(), blobInfo.filename());
            if (tokenInput) { data.append('__RequestVerificationToken', tokenInput.value); }
            return fetch(area.dataset.uploadUrl, { method: 'POST', body: data, credentials: 'same-origin' })
                .then(function (r) { return r.json().then(function (j) { return { ok: r.ok, j: j }; }); })
                .then(function (res) {
                    if (!res.ok || !res.j.location) { throw { message: res.j.error || (english ? 'Upload failed.' : 'Envoi impossible.'), remove: true }; }
                    return res.j.location;
                });
        },
        setup: setupEditor,
        content_style: 'body { font-size: 16px; line-height: 1.5; }'
    };

    var compact = {
        license_key: 'gpl',
        height: 220,
        min_height: 120,
        resize: true,
        menubar: false,
        branding: false,
        promotion: false,
        elementpath: false,
        plugins: 'lists link',
        toolbar: 'fontsize | bold italic underline | forecolor backcolor | alignleft aligncenter alignright | bullist numlist | link | removeformat',
        font_size_formats: '12px 14px 16px 18px 20px 24px 28px 32px',
        link_default_target: '_blank',
        relative_urls: false,
        convert_urls: false,
        setup: setupEditor,
        content_style: 'body { font-size: 15px; line-height: 1.5; }'
    };

    function initEditors(root, inModal) {
        [['textarea.gb-richtext', full], ['textarea.gb-richtext-compact', compact]].forEach(function (kind) {
            root.querySelectorAll(kind[0]).forEach(function (area) {
                if (!!area.closest('.modal') === inModal && !tinymce.get(area.id)) {
                    tinymce.init(Object.assign({ target: area }, kind[1]));
                }
            });
        });
    }

    // TinyMCE en français, sauf si l'administration est affichée en anglais.
    if (!english) {
        var french = { language: 'fr_FR', language_url: tinymce.baseURL + '/../tinymce-i18n/langs7/fr_FR.js' };
        Object.assign(full, french);
        Object.assign(compact, french);
    }

    initEditors(document, false);
    // Dans une fenêtre, l'éditeur n'est créé qu'à son ouverture (dimensions correctes, page plus rapide).
    document.addEventListener('shown.bs.modal', function (e) { initEditors(e.target, true); });
    // Après un enregistrement sans rechargement, les zones de texte sont neuves : on recrée leurs éditeurs.
    document.addEventListener('gb:content-replaced', function () {
        tinymce.get().forEach(function (editor) {
            if (!editor.getElement().isConnected) { editor.remove(); }
        });
        initEditors(document, false);
    });
});
