document.querySelectorAll('[data-gb-print]').forEach(function (button) {
    button.addEventListener('click', function () { window.print(); });
});
