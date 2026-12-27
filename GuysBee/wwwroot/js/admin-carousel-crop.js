(function () {
    'use strict';

    function statusFor(button) {
        var actions = button.closest('.gb-carousel-crop-actions');
        return actions && actions.querySelector('[data-gb-carousel-crop-status]');
    }

    function updateChoiceButtons(scope) {
        var checked = scope.querySelector('input[name="mediaId"]:checked');
        scope.querySelectorAll('[data-gb-carousel-crop-choice]').forEach(function (button) {
            button.disabled = !checked;
        });
    }

    async function crop(button) {
        var form = button.closest('form');
        if (!form) { return; }

        var source = button;
        if (button.hasAttribute('data-gb-carousel-crop-choice')) {
            source = form.querySelector('input[name="mediaId"]:checked');
            if (!source) { return; }
        }

        var input = form.querySelector('input[type="file"][name="photo"]');
        var status = statusFor(button);
        var url = source && source.getAttribute('data-gb-carousel-crop-src');
        if (!input || !url) { return; }

        button.disabled = true;
        if (status) status.textContent = document.documentElement.lang === 'en'
            ? 'Preparing the photo…'
            : 'Préparation de la photo…';

        try {
            var response = await fetch(url, { credentials: 'same-origin' });
            if (!response.ok) throw new Error('HTTP ' + response.status);
            var blob = await response.blob();
            if (!blob.type.startsWith('image/')) throw new Error('not-image');

            var name = source.getAttribute('data-gb-carousel-crop-name') || 'carrousel.webp';
            var transfer = new DataTransfer();
            transfer.items.add(new File([blob], name, { type: blob.type, lastModified: Date.now() }));
            var cropSource = form.querySelector('input[name="cropSourceId"]');
            if (cropSource) cropSource.value = source.getAttribute('data-gb-carousel-crop-source') || '';
            input.dataset.gbCarouselCrop = 'true';
            input.files = transfer.files;
            input.dispatchEvent(new Event('change', { bubbles: true }));
            if (status) status.textContent = document.documentElement.lang === 'en'
                ? 'Crop the photo, then choose Apply.'
                : 'Recadrez la photo, puis choisissez « Valider ».';
        } catch (error) {
            if (status) status.textContent = document.documentElement.lang === 'en'
                ? 'The photo could not be opened. Reload the page and try again.'
                : 'La photo n’a pas pu être ouverte. Rechargez la page et réessayez.';
        } finally {
            updateChoiceButtons(form);
            button.disabled = false;
        }
    }

    document.addEventListener('change', function (event) {
        var radio = event.target;
        if (radio instanceof HTMLInputElement && radio.type === 'file' && radio.name === 'photo') {
            var cropForm = radio.closest('form');
            var cropSource = cropForm && cropForm.querySelector('input[name="cropSourceId"]');
            if (radio.dataset.gbCarouselCrop === 'true') delete radio.dataset.gbCarouselCrop;
            else if (cropSource) cropSource.value = '';
        }
        if (!(radio instanceof HTMLInputElement) || radio.name !== 'mediaId') { return; }
        var form = radio.closest('form');
        if (form) updateChoiceButtons(form);
    });

    document.addEventListener('click', function (event) {
        var button = event.target.closest('[data-gb-carousel-crop-current], [data-gb-carousel-crop-choice]');
        if (!button) { return; }
        event.preventDefault();
        crop(button);
    });
})();
