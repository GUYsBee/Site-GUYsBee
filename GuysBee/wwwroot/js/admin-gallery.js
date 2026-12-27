// Ordre des photos supplémentaires : l'ordre des vignettes est celui envoyé à l'enregistrement.
document.addEventListener('click', function (e) {
    var button = e.target.closest('[data-gb-photos-move]');
    if (!button) { return; }
    var item = button.closest('.gb-photos-admin-item');
    var earlier = button.getAttribute('data-gb-photos-move') === '-1';
    var other = earlier ? item.previousElementSibling : item.nextElementSibling;
    if (!other) { return; }
    item.parentNode.insertBefore(earlier ? item : other, earlier ? other : item);
    button.focus();
});
