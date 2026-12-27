(function () {
    var calendar = document.querySelector('.gb-calendar-compact');
    if (!calendar) return;

    var items = Array.prototype.slice.call(calendar.querySelectorAll('.gb-calendar-item'));
    items.forEach(function (item) {
        var summary = item.querySelector(':scope > summary');
        if (!summary) return;

        summary.addEventListener('click', function (event) {
            event.preventDefault();

            var rowTop = item.getBoundingClientRect().top;
            var shouldOpen = !item.open;
            items.forEach(function (candidate) {
                if (Math.abs(candidate.getBoundingClientRect().top - rowTop) < 2) {
                    candidate.open = shouldOpen;
                }
            });
        });
    });
}());
