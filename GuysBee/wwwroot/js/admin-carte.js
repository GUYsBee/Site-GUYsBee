// Dessine l'image « carte GUY's Bee » à partager : produits, prix et activités.
(function () {
    var root = document.getElementById('gbCarte');
    var source = document.getElementById('gbCarteData');
    if (!root || !source) return;

    var data = JSON.parse(source.textContent);
    var labels = data.labels;
    var canvas = root.querySelector('[data-gb-carte-canvas]');
    var ctx = canvas.getContext('2d');
    var status = root.querySelector('[data-gb-carte-status]');
    var downloadButton = root.querySelector('[data-gb-carte-download]');
    var shareButton = root.querySelector('[data-gb-carte-share]');

    var W = 1080;
    var MARGIN = 48;
    var GAP = 22;
    var SECTION = 70;
    var INK = '#2B2118';
    var AMBER = '#F5B700';
    var HONEY = '#9A5B00';
    var CREAM = '#FFF6DD';
    var BODY = 'system-ui, -apple-system, "Segoe UI", Roboto, sans-serif';
    var titleStack = data.titleFontStack || 'Georgia, "Times New Roman", serif';
    var images = {};

    function font(size, weight, family) { return (weight || 400) + ' ' + size + 'px ' + (family || BODY); }
    function titleFont(size) { return font(size, 700, titleStack); }

    function loadImage(url) {
        return new Promise(function (resolve) {
            var img = new Image();
            img.onload = function () { images[url] = img; resolve(); };
            img.onerror = function () { resolve(); };
            img.src = url;
        });
    }

    function loadAssets() {
        var urls = [data.logo, data.background].concat(data.products.map(function (p) { return p.photo; }));
        var tasks = urls.filter(Boolean).map(loadImage);
        if (data.titleFontFile && window.FontFace) {
            var face = new FontFace('GBCarteTitle', 'url("' + data.titleFontFile + '")');
            tasks.push(face.load().then(function (loaded) {
                document.fonts.add(loaded);
                titleStack = '"GBCarteTitle", ' + titleStack;
            }, function () { }));
        }
        return Promise.all(tasks);
    }

    function roundRect(x, y, w, h, radius) {
        var r = Array.isArray(radius) ? radius : [radius, radius, radius, radius];
        ctx.beginPath();
        ctx.moveTo(x + r[0], y);
        ctx.arcTo(x + w, y, x + w, y + h, r[1]);
        ctx.arcTo(x + w, y + h, x, y + h, r[2]);
        ctx.arcTo(x, y + h, x, y, r[3]);
        ctx.arcTo(x, y, x + w, y, r[0]);
        ctx.closePath();
    }

    function cover(img, x, y, w, h) {
        var scale = Math.max(w / img.width, h / img.height);
        var sw = w / scale, sh = h / scale;
        ctx.drawImage(img, (img.width - sw) / 2, (img.height - sh) / 2, sw, sh, x, y, w, h);
    }

    function hexagon(x, y, r) {
        ctx.beginPath();
        for (var i = 0; i < 6; i++) {
            var a = Math.PI / 3 * i + Math.PI / 6;
            ctx[i ? 'lineTo' : 'moveTo'](x + r * Math.cos(a), y + r * Math.sin(a));
        }
        ctx.closePath();
    }

    function honeycomb(x, y, w, h, r, color) {
        ctx.save();
        ctx.beginPath();
        ctx.rect(x, y, w, h);
        ctx.clip();
        ctx.strokeStyle = color;
        ctx.lineWidth = 2;
        var dx = Math.sqrt(3) * r, dy = 1.5 * r;
        for (var row = 0; row * dy < h + r; row++) {
            for (var col = 0; col * dx < w + dx; col++) {
                hexagon(x + col * dx + (row % 2 ? dx / 2 : 0), y + row * dy, r);
                ctx.stroke();
            }
        }
        ctx.restore();
    }

    function ellipsize(text, width) {
        if (ctx.measureText(text).width <= width) return text;
        while (text.length > 1 && ctx.measureText(text + '…').width > width) text = text.slice(0, -1);
        return text.trim() + '…';
    }

    function wrap(text, width, maxLines) {
        var words = String(text || '').split(/\s+/).filter(Boolean);
        var lines = [];
        var line = '';
        for (var i = 0; i < words.length; i++) {
            var next = line ? line + ' ' + words[i] : words[i];
            if (!line || ctx.measureText(next).width <= width) { line = next; continue; }
            if (lines.length === maxLines - 1) { line = line + ' ' + words.slice(i).join(' '); break; }
            lines.push(line);
            line = words[i];
        }
        if (line) lines.push(ellipsize(line, width));
        return lines;
    }

    // Réduit la police jusqu'à ce que le texte tienne sur une ligne.
    function fitText(text, x, y, width, size, make) {
        do { ctx.font = make(size); size -= 2; } while (size > 14 && ctx.measureText(text).width > width);
        ctx.fillText(ellipsize(text, width), x, y);
    }

    function selection() {
        var checked = {};
        root.querySelectorAll('[data-gb-carte-format-id]:checked').forEach(function (i) { checked[i.getAttribute('data-gb-carte-format-id')] = true; });
        var offers = {};
        root.querySelectorAll('[data-gb-carte-offer]:checked').forEach(function (i) { offers[i.getAttribute('data-gb-carte-offer')] = true; });
        var texts = {};
        root.querySelectorAll('[data-gb-carte-text]').forEach(function (i) { texts[i.getAttribute('data-gb-carte-text')] = i.value.trim(); });
        var background = root.querySelector('[data-gb-carte-background]');
        return {
            height: Number(root.querySelector('[data-gb-carte-format]:checked').value),
            texts: texts,
            background: background && background.checked ? images[data.background] : null,
            products: data.products.map(function (p) {
                return { name: p.name, photo: images[p.photo], formats: p.formats.filter(function (f) { return checked[f.id]; }) };
            }).filter(function (p) { return p.formats.length; }),
            groups: data.groups.map(function (g) {
                return { title: g.title, items: g.items.filter(function (o) { return offers[o.key]; }) };
            }).filter(function (g) { return g.items.length; })
        };
    }

    /* ---------- Produits ---------- */

    function formatRowHeight(f) { return f.oldPrice ? 62 : 38; }

    function measureProduct(p, textWidth, nameSize) {
        ctx.font = titleFont(nameSize);
        var lines = wrap(p.name, textWidth, 2);
        var height = 20 + lines.length * (nameSize + 6) + 8
            + p.formats.reduce(function (sum, f) { return sum + formatRowHeight(f); }, 0) + 16;
        return { lines: lines, height: height };
    }

    function drawProductText(p, m, x, y, width, nameSize, centered) {
        ctx.fillStyle = INK;
        ctx.font = titleFont(nameSize);
        ctx.textAlign = centered ? 'center' : 'left';
        var ty = y + 20 + nameSize * .85;
        m.lines.forEach(function (line) {
            ctx.fillText(line, centered ? x + width / 2 : x, ty);
            ty += nameSize + 6;
        });
        ty = y + 20 + m.lines.length * (nameSize + 6) + 8;
        p.formats.forEach(function (f) {
            var base = ty + 27;
            ctx.textAlign = 'right';
            ctx.font = font(27, 800);
            ctx.fillStyle = f.oldPrice ? '#A8321F' : HONEY;
            ctx.fillText(f.price, x + width, base);
            var priceWidth = ctx.measureText(f.price).width;
            if (f.oldPrice) {
                ctx.font = font(20, 400);
                ctx.fillStyle = '#6B6253';
                ctx.fillText(f.oldPrice, x + width, base + 24);
                var oldWidth = ctx.measureText(f.oldPrice).width;
                ctx.fillRect(x + width - oldWidth, base + 17, oldWidth, 2);
            }
            ctx.textAlign = 'left';
            ctx.font = font(23, 500);
            ctx.fillStyle = INK;
            var label = ellipsize(f.label, width - priceWidth - 14);
            ctx.fillText(label, x, base);
            var from = x + ctx.measureText(label).width + 8;
            ctx.fillStyle = 'rgba(154, 91, 0, .35)';
            for (var dot = from; dot < x + width - priceWidth - 8; dot += 9) ctx.fillRect(dot, base - 4, 3, 3);
            ty += formatRowHeight(f);
        });
    }

    function drawPhoto(img, x, y, w, h, radius) {
        ctx.save();
        roundRect(x, y, w, h, radius);
        ctx.clip();
        if (img) {
            cover(img, x, y, w, h);
        } else {
            ctx.fillStyle = '#FCE29A';
            ctx.fillRect(x, y, w, h);
            honeycomb(x, y, w, h, 26, 'rgba(154, 91, 0, .35)');
        }
        ctx.restore();
    }

    function card(x, y, w, h) {
        ctx.save();
        ctx.shadowColor = 'rgba(99, 69, 34, .22)';
        ctx.shadowBlur = 24;
        ctx.shadowOffsetY = 8;
        ctx.fillStyle = '#FFFFFF';
        roundRect(x, y, w, h, 24);
        ctx.fill();
        ctx.restore();
    }

    // Largeur minimale pour que chaque format et son prix restent lisibles en entier.
    function formatRowsWidth(products) {
        var widest = 0;
        products.forEach(function (p) {
            p.formats.forEach(function (f) {
                ctx.font = font(23, 500);
                var label = ctx.measureText(f.label).width;
                ctx.font = font(27, 800);
                widest = Math.max(widest, label + ctx.measureText(f.price).width + 24);
            });
        });
        return widest;
    }

    // Choisit la disposition (photo au-dessus ou à côté) qui donne les plus grandes photos dans la place disponible.
    function layoutProducts(products, width, maxHeight) {
        var n = products.length;
        var rowsWidth = formatRowsWidth(products);
        var best = null, smallest = null;
        function offer(candidate) {
            if (!smallest || candidate.height < smallest.height) smallest = candidate;
            if (candidate.height <= maxHeight + .5 && (!best || candidate.score > best.score)) best = candidate;
        }

        [true, false].forEach(function (vertical) {
            for (var cols = 1; cols <= Math.min(n, vertical ? 4 : 2); cols++) {
                if (vertical && cols === 1 && n > 1) continue;
                var cardW = (width - (cols - 1) * GAP) / cols;
                var nameSize = cardW < 280 ? 28 : 34;
                var photoW = vertical ? cardW : Math.max(140, Math.min(280, cardW * .38));
                var textW = (vertical ? cardW : cardW - photoW) - 40;
                // Un libellé exceptionnellement long reste abrégé plutôt que de bloquer la disposition.
                if (textW < 180 || (cols > 1 && textW < Math.min(rowsWidth, 300))) continue;
                var measured = products.map(function (p) { return measureProduct(p, textW, nameSize); });
                var rows = [];
                for (var i = 0; i < n; i += cols) {
                    rows.push(Math.max.apply(null, measured.slice(i, i + cols).map(function (m) { return m.height; })));
                }
                var textTotal = rows.reduce(function (a, b) { return a + b; }, 0) + (rows.length - 1) * GAP;
                var photoH;
                if (vertical) {
                    photoH = Math.min(cardW, (maxHeight - textTotal) / rows.length);
                    if (photoH < 150) continue;
                    rows = rows.map(function (h) { return h + photoH; });
                } else {
                    var spare = (maxHeight - (rows.length - 1) * GAP) / rows.length;
                    rows = rows.map(function (h) { return Math.max(h, Math.min(photoW * 1.2, spare)); });
                    photoH = Math.min.apply(null, rows);
                }
                offer({
                    vertical: vertical, cols: cols, cardW: cardW, photoW: photoW, photoH: photoH,
                    nameSize: nameSize, textW: textW, measured: measured, rows: rows,
                    score: photoW * photoH,
                    height: rows.reduce(function (a, b) { return a + b; }, 0) + (rows.length - 1) * GAP
                });
            }
        });
        return best || smallest;
    }

    function drawProducts(products, layout, width, y) {
        products.forEach(function (p, i) {
            var row = Math.floor(i / layout.cols);
            var inRow = Math.min(layout.cols, products.length - row * layout.cols);
            var rowW = inRow * layout.cardW + (inRow - 1) * GAP;
            var x = (width - rowW) / 2 + (i % layout.cols) * (layout.cardW + GAP);
            var top = y + layout.rows.slice(0, row).reduce(function (a, b) { return a + b + GAP; }, 0);
            var h = layout.rows[row];
            var m = layout.measured[i];
            card(x, top, layout.cardW, h);
            if (layout.vertical) {
                drawPhoto(p.photo, x, top, layout.cardW, layout.photoH, [24, 24, 0, 0]);
                drawProductText(p, m, x + 20, top + layout.photoH, layout.textW, layout.nameSize, true);
            } else {
                drawPhoto(p.photo, x, top, layout.photoW, h, [24, 0, 0, 24]);
                drawProductText(p, m, x + layout.photoW + 20, top + (h - m.height) / 2, layout.textW, layout.nameSize, false);
            }
        });
    }

    /* ---------- Activités ---------- */

    function layoutOffers(groups, width) {
        var colW = (width - 40) / groups.length;
        var columns = groups.map(function (g) {
            ctx.font = titleFont(29);
            var title = wrap(g.title, colW - 30, 2);
            var height = title.length * 34 + 12;
            var items = g.items.map(function (o) {
                ctx.font = font(23, 600);
                var lines = wrap(o.name, colW - 30, 2);
                height += lines.length * 28 + (o.price ? 30 : 0) + 14;
                return { lines: lines, price: o.price };
            });
            return { title: title, items: items, height: height };
        });
        return { colW: colW, columns: columns, height: Math.max.apply(null, columns.map(function (c) { return c.height; })) + 34 };
    }

    function drawOffers(layout, width, y) {
        ctx.fillStyle = INK;
        roundRect(0, y, width, layout.height, 28);
        ctx.fill();
        layout.columns.forEach(function (column, i) {
            var x = 20 + i * layout.colW;
            var cx = x + layout.colW / 2;
            if (i) {
                ctx.fillStyle = 'rgba(245, 183, 0, .35)';
                ctx.fillRect(x, y + 24, 2, layout.height - 48);
            }
            ctx.textAlign = 'center';
            ctx.fillStyle = AMBER;
            ctx.font = titleFont(29);
            var ty = y + 22;
            column.title.forEach(function (line) { ctx.fillText(line, cx, ty + 26); ty += 34; });
            ty += 12;
            column.items.forEach(function (item) {
                ctx.font = font(23, 600);
                ctx.fillStyle = '#FFFFFF';
                item.lines.forEach(function (line) { ctx.fillText(line, cx, ty + 22); ty += 28; });
                if (item.price) {
                    ctx.font = font(21, 500);
                    ctx.fillStyle = '#FFD96B';
                    ctx.fillText(ellipsize(item.price, layout.colW - 30), cx, ty + 22);
                    ty += 30;
                }
                ty += 14;
            });
        });
    }

    /* ---------- Page ---------- */

    function sectionTitle(text, width, y) {
        ctx.textAlign = 'center';
        ctx.fillStyle = INK;
        ctx.font = titleFont(42);
        ctx.fillText(text, width / 2, y + 44);
        var half = ctx.measureText(text).width / 2 + 22;
        ctx.fillStyle = AMBER;
        [-1, 1].forEach(function (side) {
            var start = width / 2 + side * half;
            ctx.fillRect(Math.min(start, start + side * 70), y + 28, 70, 5);
            hexagon(start + side * 88, y + 30.5, 11);
            ctx.fill();
        });
    }

    function layoutBody(s, width, height) {
        var fixed = 0;
        var offers = null;
        if (s.groups.length) {
            offers = layoutOffers(s.groups, width);
            fixed += SECTION + offers.height;
        }
        var products = null;
        if (s.products.length) {
            fixed += SECTION + (offers ? GAP : 0);
            products = layoutProducts(s.products, width, height - fixed);
        }
        return { offers: offers, products: products, height: fixed + (products ? products.height : 0) };
    }

    function drawBody(s, top, height) {
        var width = W - MARGIN * 2;
        var scale = 1;
        var layout = layoutBody(s, width, height);
        // Trop de contenu : on réduit l'ensemble, en profitant de la largeur ainsi gagnée.
        for (var i = 0; i < 6 && layout.height * scale > height + 1; i++) {
            scale = Math.max(.3, Math.min(scale * .96, height / layout.height));
            layout = layoutBody(s, width / scale, height / scale);
        }
        scale = Math.min(scale, height / layout.height);
        var virtualW = width / scale;
        ctx.save();
        ctx.translate((W - virtualW * scale) / 2, top + Math.max(0, (height - layout.height * scale) / 2));
        ctx.scale(scale, scale);
        var y = 0;
        if (layout.products) {
            sectionTitle(labels.products, virtualW, y);
            y += SECTION;
            drawProducts(s.products, layout.products, virtualW, y);
            y += layout.products.height + GAP;
        }
        if (layout.offers) {
            sectionTitle(labels.offers, virtualW, y);
            y += SECTION;
            drawOffers(layout.offers, virtualW, y);
        }
        ctx.restore();
        return scale;
    }

    function drawLogo(cx, cy, r) {
        ctx.save();
        ctx.shadowColor = 'rgba(0, 0, 0, .35)';
        ctx.shadowBlur = 20;
        ctx.fillStyle = '#FFFFFF';
        ctx.beginPath();
        ctx.arc(cx, cy, r, 0, Math.PI * 2);
        ctx.fill();
        ctx.shadowColor = 'transparent';
        var img = images[data.logo];
        if (img) {
            ctx.clip();
            var scale = (r * 1.86) / Math.max(img.width, img.height);
            ctx.drawImage(img, cx - img.width * scale / 2, cy - img.height * scale / 2, img.width * scale, img.height * scale);
        }
        ctx.restore();
        ctx.strokeStyle = AMBER;
        ctx.lineWidth = 7;
        ctx.beginPath();
        ctx.arc(cx, cy, r + 3, 0, Math.PI * 2);
        ctx.stroke();
    }

    function drawHeader(s, height) {
        ctx.fillStyle = INK;
        ctx.fillRect(0, 0, W, height);
        if (s.background) {
            cover(s.background, 0, 0, W, height);
            var shade = ctx.createLinearGradient(0, 0, W, 0);
            shade.addColorStop(0, 'rgba(43, 33, 24, .72)');
            shade.addColorStop(1, 'rgba(43, 33, 24, .88)');
            ctx.fillStyle = shade;
            ctx.fillRect(0, 0, W, height);
        }
        honeycomb(0, 0, W, height, 46, 'rgba(245, 183, 0, .16)');

        // Coulures de miel sous le bandeau.
        ctx.fillStyle = AMBER;
        ctx.beginPath();
        ctx.moveTo(0, height - 8);
        ctx.lineTo(W, height - 8);
        ctx.lineTo(W, height + 8);
        var drips = [22, 46, 18, 34, 14, 52, 24, 38, 16];
        var step = W / drips.length;
        for (var i = drips.length - 1; i >= 0; i--) {
            var mid = step * i + step / 2;
            ctx.lineTo(mid + 26, height + 8);
            ctx.bezierCurveTo(mid + 10, height + 8, mid + 18, height + drips[i], mid, height + drips[i]);
            ctx.bezierCurveTo(mid - 18, height + drips[i], mid - 10, height + 8, mid - 26, height + 8);
        }
        ctx.lineTo(0, height + 8);
        ctx.closePath();
        ctx.fill();

        var story = s.height === 1920;
        var radius = story ? 120 : 92;
        var x, width, y;
        if (story) {
            drawLogo(W / 2, 56 + radius, radius);
            x = W / 2;
            width = W - MARGIN * 2;
            y = 56 + radius * 2 + 82;
            ctx.textAlign = 'center';
        } else {
            drawLogo(MARGIN + radius, height / 2, radius);
            x = MARGIN + radius * 2 + 36;
            width = W - x - MARGIN;
            y = height / 2 - 42;
            ctx.textAlign = 'left';
        }
        ctx.fillStyle = AMBER;
        fitText(data.brand, x, y, width, story ? 92 : 82, titleFont);
        ctx.fillStyle = '#FFFFFF';
        fitText(s.texts.headline, x, y + (story ? 70 : 62), width, 42, titleFont);
        ctx.fillStyle = '#FFE9AE';
        fitText(s.texts.tagline, x, y + (story ? 120 : 108), width, 29, function (size) { return 'italic ' + font(size, 500); });
    }

    function drawFooter(s, height) {
        var top = s.height - height;
        ctx.fillStyle = INK;
        ctx.fillRect(0, top, W, height);
        ctx.fillStyle = AMBER;
        ctx.fillRect(0, top, W, 8);
        var rows = [
            { text: s.texts.invitation, size: 40, color: AMBER, make: titleFont, space: 54 },
            { text: s.texts.contact, size: 27, color: '#FFFFFF', make: function (size) { return font(size, 600); }, space: 40 },
            { text: s.texts.social, size: 24, color: '#FFE9AE', make: function (size) { return font(size, 400); }, space: 36 }
        ].filter(function (r) { return r.text; });
        var total = rows.reduce(function (sum, r) { return sum + r.space; }, 0);
        var y = top + 8 + (height - 8 - total) / 2;
        ctx.textAlign = 'center';
        rows.forEach(function (r) {
            ctx.fillStyle = r.color;
            fitText(r.text, W / 2, y + r.space * .74, W - MARGIN * 2, r.size, r.make);
            y += r.space;
        });
    }

    function describe(s) {
        return [data.brand, s.texts.headline]
            .concat(s.products.map(function (p) {
                return p.name + ' : ' + p.formats.map(function (f) { return f.label + ' ' + f.price; }).join(', ');
            }))
            .concat(s.groups.map(function (g) {
                return g.title + ' : ' + g.items.map(function (o) { return o.name + (o.price ? ' ' + o.price : ''); }).join(', ');
            }))
            .filter(Boolean).join('. ');
    }

    function render() {
        var s = selection();
        canvas.width = W;
        canvas.height = s.height;
        ctx.textBaseline = 'alphabetic';

        var paper = ctx.createLinearGradient(0, 0, 0, s.height);
        paper.addColorStop(0, CREAM);
        paper.addColorStop(1, '#FFE7A8');
        ctx.fillStyle = paper;
        ctx.fillRect(0, 0, W, s.height);
        honeycomb(0, 0, W, s.height, 62, 'rgba(227, 155, 18, .14)');

        var headerH = s.height === 1920 ? 540 : s.height === 1350 ? 290 : 250;
        var footerH = s.height === 1920 ? 230 : s.height === 1350 ? 170 : 152;
        var empty = !s.products.length && !s.groups.length;
        drawHeader(s, headerH);
        var top = headerH + 56;
        var scale = empty ? 1 : drawBody(s, top, s.height - footerH - 26 - top);
        drawFooter(s, footerH);

        canvas.setAttribute('aria-label', describe(s));
        status.textContent = empty ? labels.empty : scale < .6 ? labels.small : labels.ready;
        downloadButton.disabled = empty;
        shareButton.disabled = empty;
    }

    var pending = 0;
    function schedule() {
        cancelAnimationFrame(pending);
        pending = requestAnimationFrame(render);
    }

    function fileName() {
        var d = new Date();
        var day = d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
        var format = canvas.height === 1920 ? 'story' : canvas.height === 1350 ? 'portrait' : 'carre';
        return 'carte-guysbee-' + format + '-' + day + '.png';
    }

    function withImage(action) {
        canvas.toBlob(function (blob) {
            if (blob) action(blob);
            else status.textContent = labels.failed;
        }, 'image/png');
    }

    downloadButton.addEventListener('click', function () {
        withImage(function (blob) {
            var link = document.createElement('a');
            link.href = URL.createObjectURL(blob);
            link.download = fileName();
            document.body.appendChild(link);
            link.click();
            link.remove();
            setTimeout(function () { URL.revokeObjectURL(link.href); }, 1000);
        });
    });

    // Le partage direct vers les applications n'existe que sur certains appareils (téléphones surtout).
    if (navigator.canShare && window.File && navigator.canShare({ files: [new File([''], 'carte.png', { type: 'image/png' })] })) {
        shareButton.hidden = false;
        shareButton.addEventListener('click', function () {
            withImage(function (blob) {
                var file = new File([blob], fileName(), { type: 'image/png' });
                navigator.share({ files: [file], title: data.brand }).catch(function (error) {
                    if (error.name !== 'AbortError') status.textContent = labels.shareFailed;
                });
            });
        });
    }

    loadAssets().then(function () {
        root.addEventListener('input', schedule);
        root.addEventListener('change', schedule);
        render();
    }).catch(function () {
        status.textContent = labels.failed;
    });
})();
