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
    var publishForm = root.querySelector('[data-gb-carte-publish]');
    var publishing = false;

    var W = 1080;
    var MARGIN = 48;
    var GAP = 22;
    var SECTION = 70;
    var DEFAULT_BODY = 'system-ui, -apple-system, "Segoe UI", Roboto, sans-serif';
    var BODY = DEFAULT_BODY;
    var siteTitleStack = data.titleFontStack || 'Georgia, "Times New Roman", serif';
    var titleStack = siteTitleStack;
    var images = {};
    var loading = {};
    var pendingImages = 0;
    var faces = {};
    var S; // réglages d'apparence du dessin en cours
    var C; // ses couleurs

    function font(size, weight, family) { return (weight || 400) + ' ' + size + 'px ' + (family || BODY); }
    function titleFont(size) { return font(size, 700, titleStack); }

    function loadImage(url) {
        if (!loading[url]) {
            loading[url] = new Promise(function (resolve) {
                var img = new Image();
                img.onload = function () { images[url] = img; resolve(); };
                img.onerror = function () { resolve(); };
                img.src = url;
            });
        }
        return loading[url];
    }

    // Photo choisie en cours de route : le dessin est repris dès qu'elle arrive.
    function image(url) {
        if (images[url]) return images[url];
        if (!loading[url]) {
            pendingImages++;
            loadImage(url).then(function () { pendingImages--; schedule(); });
        }
        return null;
    }

    function ensureFont(face) {
        if (faces[face.family] || !window.FontFace) return;
        faces[face.family] = new FontFace(face.family, 'url("' + face.url + '")').load()
            .then(function (loaded) { document.fonts.add(loaded); schedule(); }, function () { });
    }

    function loadAssets() {
        var urls = [data.logo, data.background].concat(data.products.map(function (p) { return p.photo; }));
        var tasks = urls.filter(Boolean).map(loadImage);
        if (data.titleFontFile && window.FontFace) {
            var face = new FontFace('GBCarteTitle', 'url("' + data.titleFontFile + '")');
            tasks.push(face.load().then(function (loaded) {
                document.fonts.add(loaded);
                siteTitleStack = '"GBCarteTitle", ' + siteTitleStack;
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

    // focus : point gardé au centre (en %) et zoom.
    function cover(img, x, y, w, h, focus) {
        var f = focus || { x: 50, y: 50, zoom: 1 };
        var scale = Math.max(w / img.width, h / img.height) * f.zoom;
        var sw = w / scale, sh = h / scale;
        ctx.drawImage(img, (img.width - sw) * f.x / 100, (img.height - sh) * f.y / 100, sw, sh, x, y, w, h);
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

    /* ---------- Dessins des fêtes ---------- */

    function disc(x, y, rx, ry, angle) {
        ctx.beginPath();
        ctx.ellipse(x, y, rx, ry || rx, angle || 0, 0, Math.PI * 2);
        ctx.fill();
    }

    function starShape(r, points, inner) {
        ctx.beginPath();
        for (var i = 0; i < points * 2; i++) {
            var a = Math.PI * i / points - Math.PI / 2;
            var d = i % 2 ? r * inner : r;
            ctx[i ? 'lineTo' : 'moveTo'](d * Math.cos(a), d * Math.sin(a));
        }
        ctx.closePath();
        ctx.fill();
    }

    // Chaque dessin tient dans un rayon r autour de (0, 0) ; « back » sert aux détails.
    var MOTIFS = {
        sparkle: function (r) { starShape(r * 1.2, 4, .22); },
        star: function (r) { starShape(r, 5, .45); },
        heart: function (r) {
            ctx.beginPath();
            ctx.moveTo(0, r * .9);
            ctx.bezierCurveTo(-r * 1.6, -r * .1, -r * .7, -r * 1.3, 0, -r * .45);
            ctx.bezierCurveTo(r * .7, -r * 1.3, r * 1.6, -r * .1, 0, r * .9);
            ctx.fill();
        },
        flower: function (r, back) {
            for (var i = 0; i < 5; i++) {
                var a = Math.PI * 2 * i / 5 - Math.PI / 2;
                disc(r * .55 * Math.cos(a), r * .55 * Math.sin(a), r * .45);
            }
            ctx.fillStyle = back;
            disc(0, 0, r * .28);
        },
        egg: function (r, back) {
            disc(0, 0, r * .72, r);
            ctx.strokeStyle = back;
            ctx.lineWidth = r * .16;
            ctx.beginPath();
            ctx.moveTo(-r * .66, r * .1);
            for (var i = 1; i <= 6; i++) ctx.lineTo(-r * .66 + r * .22 * i, i % 2 ? -r * .2 : r * .1);
            ctx.stroke();
        },
        crepe: function (r, back) {
            disc(0, 0, r);
            ctx.fillStyle = back;
            [[-.4, -.3, .14], [.3, -.45, .1], [.4, .2, .16], [-.2, .42, .11], [0, 0, .08]].forEach(function (p) { disc(p[0] * r, p[1] * r, p[2] * r); });
        },
        lily: function (r) {
            ctx.lineWidth = r * .14;
            ctx.beginPath();
            ctx.moveTo(-r * .7, r);
            ctx.quadraticCurveTo(-r * .5, -r, r * .8, -r * .7);
            ctx.stroke();
            [[-.25, -.2], [.2, -.35], [.68, -.3]].forEach(function (p) {
                var x = p[0] * r, y = p[1] * r;
                ctx.beginPath();
                ctx.arc(x, y, r * .25, Math.PI, 0);
                ctx.lineTo(x + r * .3, y + r * .28);
                ctx.lineTo(x - r * .3, y + r * .28);
                ctx.fill();
            });
        },
        bee: function (r, back) {
            var alpha = ctx.globalAlpha;
            ctx.globalAlpha = alpha * .6;
            disc(-r * .2, -r * .55, r * .35, r * .55, -.5);
            disc(r * .35, -r * .55, r * .35, r * .55, .5);
            ctx.globalAlpha = alpha;
            disc(0, r * .1, r * .9, r * .55);
            disc(r * .95, r * .05, r * .28);
            ctx.fillStyle = back;
            ctx.fillRect(-r * .4, -r * .38, r * .2, r * .96);
            ctx.fillRect(r * .1, -r * .42, r * .2, r * 1.04);
        },
        leaf: function (r, back) {
            ctx.beginPath();
            ctx.moveTo(0, -r);
            ctx.quadraticCurveTo(r, -r * .2, 0, r * .8);
            ctx.quadraticCurveTo(-r, -r * .2, 0, -r);
            ctx.fill();
            ctx.fillRect(-r * .06, r * .7, r * .12, r * .35);
            ctx.strokeStyle = back;
            ctx.lineWidth = r * .1;
            ctx.beginPath();
            ctx.moveTo(0, -r * .6);
            ctx.lineTo(0, r * .65);
            ctx.stroke();
        },
        snow: function (r) {
            ctx.lineWidth = r * .14;
            ctx.lineCap = 'round';
            ctx.beginPath();
            for (var i = 0; i < 6; i++) {
                var a = Math.PI / 3 * i;
                var x = Math.cos(a), y = Math.sin(a);
                ctx.moveTo(0, 0);
                ctx.lineTo(x * r, y * r);
                [-1, 1].forEach(function (side) {
                    ctx.moveTo(x * r * .55, y * r * .55);
                    ctx.lineTo(x * r * .55 + Math.cos(a + side * .8) * r * .32, y * r * .55 + Math.sin(a + side * .8) * r * .32);
                });
            }
            ctx.stroke();
        }
    };

    function drawMotif(x, y, r, tilt, color, back, opacity) {
        ctx.save();
        ctx.translate(x, y);
        ctx.rotate(tilt);
        ctx.globalAlpha = opacity;
        ctx.fillStyle = ctx.strokeStyle = color;
        MOTIFS[S.motif](r, back);
        ctx.restore();
    }

    // Semés dans le bandeau du haut, à des places fixes pour que l'image ne change pas d'un dessin à l'autre.
    function headerMotifs(height) {
        var places = [[.045, .14, 18], [.25, .09, 12], [.5, .13, 14], [.72, .09, 11], [.93, .2, 24], [.855, .55, 13],
            [.965, .72, 15], [.63, .84, 12], [.35, .87, 15], [.035, .84, 16], [.8, .83, 19]];
        if (S.motifAmount < 1) places = places.filter(function (p, i) { return i % 2 === 0; });
        if (S.motifAmount > 1) places = places.concat([[.14, .93, 11], [.19, .06, 10], [.39, .05, 12], [.61, .07, 15],
            [.83, .12, 10], [.9, .4, 12], [.975, .45, 9], [.89, .93, 12], [.52, .93, 11], [.24, .9, 13], [.012, .45, 10]]);
        places.forEach(function (p, i) {
            drawMotif(p[0] * W, p[1] * height, p[2] * S.motifSize, (i % 3 - 1) * .3, C.accent, C.dark, .5);
        });
    }

    // Dans les marges, de part et d'autre des fiches.
    function marginMotifs(top, bottom) {
        var count = Math.max(2, Math.round((bottom - top) / 150 * S.motifAmount));
        var step = (bottom - top) / count;
        for (var i = 0; i < count * 2; i++) {
            var side = i % 2;
            var y = top + step * (Math.floor(i / 2) + (side ? .75 : .25));
            drawMotif(side ? W - MARGIN / 2 : MARGIN / 2, y, (i % 3 ? 13 : 17) * Math.min(S.motifSize, 1.25), (i % 3 - 1) * .35, C.motifOnPaper, C.paper, .75);
        }
    }

    /* ---------- Guirlande et cadre ---------- */

    var GARLAND = 30; // place prise en haut de l'image
    var FRAME = 24; // place prise en bas par le cadre

    // Lampions pour l'hiver, fanions le reste de l'année.
    function drawGarland() {
        var swags = 5, span = W / swags;
        var lights = S.motif === 'snow' || S.motif === 'sparkle';
        ctx.save();
        ctx.strokeStyle = C.accentOnDark;
        ctx.lineWidth = 3;
        for (var s = 0; s < swags; s++) {
            ctx.beginPath();
            ctx.moveTo(s * span, 4);
            ctx.quadraticCurveTo(s * span + span / 2, 30, (s + 1) * span, 4);
            ctx.stroke();
            for (var k = 1; k < 6; k++) {
                var t = k / 6;
                var x = s * span + span * t;
                var y = 4 + 52 * t * (1 - t);
                ctx.fillStyle = k % 2 ? C.accentOnDark : C.onDark;
                if (lights) {
                    ctx.shadowColor = ctx.fillStyle;
                    ctx.shadowBlur = 14;
                    disc(x, y + 9, 6, 8);
                    ctx.shadowBlur = 0;
                } else {
                    ctx.beginPath();
                    ctx.moveTo(x - 11, y);
                    ctx.lineTo(x + 11, y);
                    ctx.lineTo(x, y + 22);
                    ctx.fill();
                }
            }
        }
        ctx.restore();
    }

    function drawFrame(height) {
        ctx.save();
        ctx.strokeStyle = C.accent;
        ctx.lineWidth = 10;
        ctx.strokeRect(9, 9, W - 18, height - 18);
        ctx.lineWidth = 2;
        ctx.strokeRect(22, 22, W - 44, height - 44);
        ctx.fillStyle = C.accent;
        [[26, 26], [W - 26, 26], [26, height - 26], [W - 26, height - 26]].forEach(function (corner) {
            if (S.motif) {
                disc(corner[0], corner[1], 22);
                drawMotif(corner[0], corner[1], 15, 0, C.onAccent, C.accent, 1);
                ctx.fillStyle = C.accent;
            } else {
                hexagon(corner[0], corner[1], 18);
                ctx.fill();
            }
        });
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

    // Réduit la police jusqu'à ce que le texte tienne sur une ligne ; rend la zone occupée.
    function fitText(text, x, y, width, size, make) {
        do { ctx.font = make(size); size -= 2; } while (size > 14 && ctx.measureText(text).width > width);
        var shown = ellipsize(text, width);
        ctx.fillText(shown, x, y);
        return lineBox(x, y, ctx.measureText(shown).width, size + 2);
    }

    /* ---------- Zones modifiables ---------- */

    var zones = [];

    // Convertit un rectangle du dessin en cours en coordonnées de l'image.
    function box(x, y, w, h) {
        var m = ctx.getTransform();
        return [m.a * x + m.e, m.d * y + m.f, m.a * w, m.d * h];
    }

    function lineBox(x, baseline, width, size) {
        var left = ctx.textAlign === 'center' ? x - width / 2 : ctx.textAlign === 'right' ? x - width : x;
        return box(left, baseline - size, width, size * 1.3);
    }

    function zone(id, title, rect, fields, note) {
        zones.push({ id: id, title: title, rect: rect, fields: fields, note: note });
    }

    /* ---------- QR code ---------- */

    var qrImages = {}; // null : la création a échoué
    var qrTimer = 0;

    function webLink(value) {
        if (!value) return null;
        if (!/^https?:\/\//i.test(value)) {
            if (value.indexOf('://') >= 0) return null;
            value = 'https://' + value;
        }
        try {
            var url = new URL(value);
            return url.hostname.indexOf('.') > 0 && !url.username && !url.password ? url.href : null;
        } catch (error) {
            return null;
        }
    }

    function qrState() {
        clearTimeout(qrTimer);
        if (!root.querySelector('[data-gb-carte-qr]').checked) return null;
        var link = webLink(root.querySelector('[data-gb-carte-qr-link]').value.trim());
        if (!link) return { message: labels.qrMissing };
        var url = data.qrUrl + '&link=' + encodeURIComponent(link);
        if (url in qrImages) return qrImages[url] ? { image: qrImages[url], link: link } : { message: labels.qrFailed };
        // On attend la fin de la saisie avant de demander le QR code.
        qrTimer = setTimeout(function () {
            var img = new Image();
            img.onload = function () { qrImages[url] = img; schedule(); };
            img.onerror = function () { qrImages[url] = null; schedule(); };
            img.src = url;
        }, 400);
        return { message: labels.qrPending };
    }

    function selection() {
        var checked = {};
        root.querySelectorAll('[data-gb-carte-format-id]:checked').forEach(function (i) { checked[i.getAttribute('data-gb-carte-format-id')] = true; });
        var offers = {};
        root.querySelectorAll('[data-gb-carte-offer]:checked').forEach(function (i) { offers[i.getAttribute('data-gb-carte-offer')] = true; });
        var texts = {};
        root.querySelectorAll('[data-gb-carte-text]').forEach(function (i) { texts[i.getAttribute('data-gb-carte-text')] = i.value.trim(); });
        var background = root.querySelector('[data-gb-carte-background]');
        var layoutChoice = root.querySelector('[data-gb-carte-layout]:checked');
        var byRange = !!layoutChoice && layoutChoice.value === 'range';
        var products = [];
        S.ranges.forEach(function (r) {
            data.products.filter(function (p) { return p.rangeId === r.id; }).forEach(function (p) {
                var formats = p.formats.filter(function (f) { return checked[f.id]; }).map(function (f) {
                    return {
                        id: f.id, label: live.value('format:' + f.id), price: live.value('price:' + f.id) + ' €',
                        oldPrice: f.oldPrice ? live.value('old:' + f.id) + ' €' : null
                    };
                });
                if (!formats.length) return;
                products.push({
                    id: p.id, rangeId: p.rangeId, name: live.value('product:' + p.id), photo: S.photo('p' + p.id),
                    noPhoto: S.photoHidden('p' + p.id),
                    badge: S.badge(p.id, formats.some(function (f) { return f.oldPrice; })), gift: S.gift(p.id), formats: formats
                });
            });
        });
        var sections = byRange
            ? S.ranges.map(function (r) {
                return {
                    key: 'range:' + r.id, title: live.value('range:' + r.id),
                    products: products.filter(function (p) { return p.rangeId === r.id; })
                };
            })
            : [{ key: 'title:products', title: live.value('title:products'), products: products }];
        return {
            height: Number(root.querySelector('[data-gb-carte-format]:checked').value),
            texts: texts,
            qr: qrState(),
            background: background && background.checked ? S.photo('header') : null,
            byRange: byRange,
            products: products,
            sections: sections.filter(function (s) { return s.products.length; }),
            offersTitle: live.value('title:offers'),
            groups: S.groups.map(function (g) {
                return {
                    key: g.key, title: live.value('group:' + g.key),
                    items: g.items.filter(function (o) { return offers[o.key]; }).map(function (o) {
                        return { key: o.key, name: live.value(o.key + ':name'), price: live.offerPrice(o) };
                    })
                };
            }).filter(function (g) { return g.items.length; })
        };
    }

    /* ---------- Produits ---------- */

    function formatRowHeight(f) { return f.oldPrice ? 62 : 38; }

    function measureProduct(p, textWidth, nameSize) {
        ctx.font = titleFont(nameSize);
        var lines = wrap(p.name, textWidth, 2);
        // Sans photo, l'étiquette a besoin de sa propre ligne.
        var extra = (S.size === 'none' || p.noPhoto) && p.badge ? 40 : 0;
        var height = extra + 20 + lines.length * (nameSize + 6) + 8
            + p.formats.reduce(function (sum, f) { return sum + formatRowHeight(f); }, 0) + 16;
        return { lines: lines, height: height, extra: extra };
    }

    // Rend les champs modifiables du produit, avec leur emplacement.
    function drawProductText(p, m, x, y, width, nameSize, centered) {
        y += m.extra;
        ctx.fillStyle = C.onCard;
        ctx.font = titleFont(nameSize);
        ctx.textAlign = centered ? 'center' : 'left';
        var ty = y + 20 + nameSize * .85;
        var fields = [{ key: 'product:' + p.id, rect: box(x, y + 16, width, m.lines.length * (nameSize + 6) + 8) }];
        m.lines.forEach(function (line) {
            ctx.fillText(line, centered ? x + width / 2 : x, ty);
            ty += nameSize + 6;
        });
        ty = y + 20 + m.lines.length * (nameSize + 6) + 8;
        p.formats.forEach(function (f) {
            var base = ty + 27;
            ctx.textAlign = 'right';
            ctx.font = font(27, 800);
            ctx.fillStyle = f.oldPrice ? C.promoOnCard : C.priceOnCard;
            ctx.fillText(f.price, x + width, base);
            var priceWidth = ctx.measureText(f.price).width;
            var priceField = { key: 'price:' + f.id, rect: box(x + width - priceWidth - 8, ty, priceWidth + 16, 36) };
            if (f.oldPrice) {
                ctx.font = font(20, 400);
                ctx.fillStyle = C.mutedOnCard;
                ctx.fillText(f.oldPrice, x + width, base + 24);
                var oldWidth = ctx.measureText(f.oldPrice).width;
                ctx.fillRect(x + width - oldWidth, base + 17, oldWidth, 2);
            }
            ctx.textAlign = 'left';
            ctx.font = font(23, 500);
            ctx.fillStyle = C.onCard;
            var label = ellipsize(f.label, width - priceWidth - 14);
            ctx.fillText(label, x, base);
            fields.push({ key: 'format:' + f.id, rect: box(x, ty, ctx.measureText(label).width + 8, 36) }, priceField);
            if (f.oldPrice) fields.push({ key: 'old:' + f.id, rect: box(x + width - oldWidth - 8, ty + 36, oldWidth + 16, 26) });
            var from = x + ctx.measureText(label).width + 8;
            ctx.fillStyle = C.dots;
            for (var dot = from; dot < x + width - priceWidth - 8; dot += 9) ctx.fillRect(dot, base - 4, 3, 3);
            ty += formatRowHeight(f);
        });
        return fields;
    }

    function fillPhoto(photo, x, y, w, h) {
        var img = photo && image(photo.url);
        if (img) {
            cover(img, x, y, w, h, photo.focus);
        } else {
            ctx.fillStyle = C.placeholder;
            ctx.fillRect(x, y, w, h);
            honeycomb(x, y, w, h, 26, C.placeholderLine);
        }
    }

    function drawPhoto(photo, x, y, w, h, radius) {
        if (!S.shape) {
            ctx.save();
            roundRect(x, y, w, h, radius);
            ctx.clip();
            fillPhoto(photo, x, y, w, h);
            ctx.restore();
            return;
        }
        // Photo ronde ou en alvéole, centrée dans sa place.
        var r = Math.max(0, Math.min(w, h) - 24) / 2;
        var cx = x + w / 2, cy = y + h / 2;
        function outline() {
            if (S.shape === 'hexagon') {
                hexagon(cx, cy, r);
                return;
            }
            ctx.beginPath();
            ctx.arc(cx, cy, r, 0, Math.PI * 2);
        }
        ctx.save();
        outline();
        ctx.clip();
        fillPhoto(photo, cx - r, cy - r, r * 2, r * 2);
        ctx.restore();
        ctx.strokeStyle = C.accent;
        ctx.lineWidth = 5;
        outline();
        ctx.stroke();
    }

    function card(x, y, w, h) {
        ctx.save();
        ctx.shadowColor = 'rgba(99, 69, 34, .22)';
        ctx.shadowBlur = 24;
        ctx.shadowOffsetY = 8;
        ctx.fillStyle = C.card;
        roundRect(x, y, w, h, 24);
        ctx.fill();
        ctx.restore();
    }

    function drawBadge(text, x, y, maxWidth) {
        ctx.save();
        ctx.textAlign = 'left';
        ctx.font = font(22, 800);
        var shown = ellipsize(text, maxWidth - 28);
        ctx.shadowColor = 'rgba(0, 0, 0, .25)';
        ctx.shadowBlur = 8;
        ctx.fillStyle = C.accent;
        roundRect(x, y, ctx.measureText(shown).width + 28, 36, 18);
        ctx.fill();
        ctx.shadowColor = 'transparent';
        ctx.fillStyle = C.onAccent;
        ctx.fillText(shown, x + 14, y + 26);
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
    // Si les choix demandés ne peuvent pas tenir, la disposition automatique reprend la main.
    function layoutProducts(products, width, maxHeight) {
        return ((S.columns || S.place) && arrangeProducts(products, width, maxHeight, S.columns, S.place))
            || arrangeProducts(products, width, maxHeight, 0, '');
    }

    function arrangeProducts(products, width, maxHeight, columns, place) {
        var n = products.length;
        var rowsWidth = formatRowsWidth(products);
        var best = null, smallest = null;
        function offer(candidate) {
            if (!smallest || candidate.height < smallest.height) smallest = candidate;
            if (candidate.height <= maxHeight + .5 && (!best || candidate.score > best.score)) best = candidate;
        }

        var none = S.size === 'none' || products.every(function (p) { return p.noPhoto; });
        var grow = S.size === 's' ? .65 : S.size === 'l' ? 1.3 : 1;
        var minPhoto = S.size === 's' ? 100 : 150;
        var modes = none || place === 'top' ? [true] : place === 'side' ? [false] : [true, false];
        modes.forEach(function (vertical) {
            for (var cols = 1; cols <= Math.min(n, columns || (vertical ? 4 : 2)); cols++) {
                if (columns ? cols !== Math.min(columns, n) : vertical && !none && cols === 1 && n > 1) continue;
                var cardW = (width - (cols - 1) * GAP) / cols;
                var nameSize = Math.round((cardW < 280 ? 28 : 34) * S.titleScale);
                var photoW = vertical ? cardW : Math.max(140 * Math.min(grow, 1), Math.min(280 * grow, cardW * .38 * grow));
                var textW = (vertical ? cardW : cardW - photoW) - 40;
                // Un libellé exceptionnellement long reste abrégé plutôt que de bloquer la disposition.
                if (textW < 180 || (cols > 1 && textW < Math.min(rowsWidth, 300))) continue;
                var measured = products.map(function (p) { return measureProduct(p, p.noPhoto ? cardW - 40 : textW, nameSize); });
                var rows = [], shown = [];
                for (var i = 0; i < n; i += cols) {
                    rows.push(Math.max.apply(null, measured.slice(i, i + cols).map(function (m) { return m.height; })));
                    // Une ligne entièrement sans photo ne réserve pas de place pour elle.
                    shown.push(products.slice(i, i + cols).some(function (p) { return !p.noPhoto; }));
                }
                var textTotal = rows.reduce(function (a, b) { return a + b; }, 0) + (rows.length - 1) * GAP;
                var photoH;
                if (none) {
                    photoW = photoH = 0;
                } else if (vertical) {
                    photoH = Math.min(cardW * grow, (maxHeight - textTotal) / shown.filter(Boolean).length);
                    if (photoH < minPhoto) {
                        if (place !== 'top') continue;
                        photoH = minPhoto;
                    }
                    rows = rows.map(function (h, r) { return shown[r] ? h + photoH : h; });
                } else {
                    var spare = (maxHeight - (rows.length - 1) * GAP) / rows.length;
                    rows = rows.map(function (h, r) { return shown[r] ? Math.max(h, Math.min(photoW * 1.2, spare)) : h; });
                    photoH = Math.min.apply(null, rows.filter(function (h, r) { return shown[r]; }));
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
            var rect = box(x, top, layout.cardW, h);
            var fields;
            if (layout.photoH && p.noPhoto) {
                // Sans photo, le texte occupe toute la fiche.
                fields = drawProductText(p, m, x + 20, top + (h - m.height) / 2, layout.cardW - 40, layout.nameSize, true);
            } else if (layout.vertical) {
                if (layout.photoH) drawPhoto(p.photo, x, top, layout.cardW, layout.photoH, [24, 24, 0, 0]);
                fields = drawProductText(p, m, x + 20, top + layout.photoH, layout.textW, layout.nameSize, true);
            } else {
                drawPhoto(p.photo, x, top, layout.photoW, h, [24, 0, 0, 24]);
                fields = drawProductText(p, m, x + layout.photoW + 20, top + (h - m.height) / 2, layout.textW, layout.nameSize, false);
            }
            if (p.gift) {
                ctx.strokeStyle = C.accent;
                ctx.lineWidth = 7;
                roundRect(x, top, layout.cardW, h, 24);
                ctx.stroke();
            }
            if (p.badge) drawBadge(p.badge, x + 12, top + 10, layout.cardW - 24);
            zone('product:' + p.id, p.name, rect, fields);
        });
    }

    /* ---------- Gammes ---------- */

    // Chaque gamme reçoit son titre et une part de la hauteur ; deux gammes d'un seul produit partagent une ligne.
    function layoutSections(sections, width, maxHeight) {
        var rows = [];
        sections.forEach(function (section) {
            var last = rows[rows.length - 1];
            if (section.products.length === 1 && last && last.length === 1 && last[0].products.length === 1) last.push(section);
            else rows.push([section]);
        });
        var total = sections.reduce(function (sum, s) { return sum + s.products.length; }, 0);
        var available = maxHeight - rows.length * SECTION - (rows.length - 1) * GAP;

        function fit(row, height) {
            var cellW = (width - (row.length - 1) * GAP) / row.length;
            var layouts = row.map(function (s) { return layoutProducts(s.products, cellW, height); });
            return { sections: row, width: cellW, layouts: layouts, height: Math.max.apply(null, layouts.map(function (l) { return l.height; })) };
        }
        function used(list) { return list.reduce(function (sum, r) { return sum + r.height; }, 0); }

        var fitted = rows.map(function (row) { return fit(row, 0); });
        var spare = Math.max(0, available - used(fitted));
        fitted = fitted.map(function (r) {
            var count = r.sections.reduce(function (sum, s) { return sum + s.products.length; }, 0);
            return fit(r.sections, r.height + spare * count / total);
        });
        // La place qu'une gamme n'utilise pas profite aux autres.
        var left = available - used(fitted);
        fitted = fitted.map(function (r) {
            if (left <= 0) return r;
            var bigger = fit(r.sections, r.height + left);
            left -= bigger.height - r.height;
            return bigger;
        });
        return { rows: fitted, height: rows.length * SECTION + (rows.length - 1) * GAP + used(fitted) };
    }

    function drawSections(layout, y) {
        layout.rows.forEach(function (row) {
            row.sections.forEach(function (section, i) {
                ctx.save();
                ctx.translate(i * (row.width + GAP), 0);
                sectionTitle(section.key, section.title, row.width, y);
                drawProducts(section.products, row.layouts[i], row.width, y + SECTION);
                ctx.restore();
            });
            y += SECTION + row.height + GAP;
        });
        return y;
    }

    /* ---------- Activités ---------- */

    function layoutOffers(groups, width) {
        var colW = (width - 40) / groups.length;
        var size = Math.round(29 * S.titleScale);
        var line = size + 5;
        var columns = groups.map(function (g) {
            ctx.font = titleFont(size);
            var title = wrap(g.title, colW - 30, 2);
            var height = title.length * line + 12;
            var items = g.items.map(function (o) {
                ctx.font = font(23, 600);
                var lines = wrap(o.name, colW - 30, 2);
                height += lines.length * 28 + (o.price ? 30 : 0) + 14;
                return { lines: lines, price: o.price, key: o.key, name: o.name };
            });
            return { key: g.key, name: g.title, title: title, items: items, height: height };
        });
        return { colW: colW, size: size, line: line, columns: columns, height: Math.max.apply(null, columns.map(function (c) { return c.height; })) + 34 };
    }

    function drawOffers(layout, width, y) {
        ctx.fillStyle = C.dark;
        roundRect(0, y, width, layout.height, 28);
        ctx.fill();
        layout.columns.forEach(function (column, i) {
            var x = 20 + i * layout.colW;
            var cx = x + layout.colW / 2;
            if (i) {
                ctx.fillStyle = C.divider;
                ctx.fillRect(x, y + 24, 2, layout.height - 48);
            }
            ctx.textAlign = 'center';
            ctx.fillStyle = C.accentOnDark;
            ctx.font = titleFont(layout.size);
            var ty = y + 22;
            column.title.forEach(function (line) { ctx.fillText(line, cx, ty + layout.size - 3); ty += layout.line; });
            zone('group:' + column.key, column.name, box(x + 8, y + 18, layout.colW - 16, column.title.length * layout.line + 10), [{ key: 'group:' + column.key }]);
            ty += 12;
            column.items.forEach(function (item) {
                var itemTop = ty;
                ctx.font = font(23, 600);
                ctx.fillStyle = C.onDark;
                item.lines.forEach(function (line) { ctx.fillText(line, cx, ty + 22); ty += 28; });
                var fields = [{ key: item.key + ':name', rect: box(x, itemTop, layout.colW, ty - itemTop) }];
                if (item.price) {
                    ctx.font = font(21, 500);
                    ctx.fillStyle = C.offerPriceOnDark;
                    ctx.fillText(ellipsize(item.price, layout.colW - 30), cx, ty + 22);
                    ty += 30;
                }
                var isPlan = item.key.charAt(0) === 'p';
                if (!isPlan) fields.push({ key: item.key + ':price', rect: box(x, ty - 30, layout.colW, 36) });
                zone(item.key, item.name, box(x + 8, itemTop, layout.colW - 16, ty - itemTop + 8), fields, isPlan ? data.labels.planPrice : '');
                ty += 14;
            });
        });
    }

    /* ---------- Page ---------- */

    function sectionTitle(key, text, width, y) {
        ctx.textAlign = 'center';
        ctx.fillStyle = C.onPaper;
        var size = Math.round(42 * S.titleScale);
        var title = fitText(text, width / 2, y + 44, width - 250, size, titleFont);
        var half = ctx.measureText(text).width / 2 + 22;
        half = Math.min(half, (width - 250) / 2 + 22);
        zone(key, text, box(width / 2 - half, y, half * 2, 60), [{ key: key, rect: title }]);
        ctx.fillStyle = C.accent;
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
        if (s.sections.length) {
            fixed += offers ? GAP : 0;
            products = layoutSections(s.sections, width, height - fixed);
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
        function drawProductBlock() {
            if (layout.products) y = drawSections(layout.products, y);
        }
        function drawOfferBlock() {
            if (!layout.offers) return;
            sectionTitle('title:offers', s.offersTitle, virtualW, y);
            y += SECTION;
            drawOffers(layout.offers, virtualW, y);
            y += layout.offers.height + GAP;
        }
        (S.offersFirst ? [drawOfferBlock, drawProductBlock] : [drawProductBlock, drawOfferBlock]).forEach(function (draw) { draw(); });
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
        ctx.strokeStyle = C.accent;
        ctx.lineWidth = 7;
        ctx.beginPath();
        ctx.arc(cx, cy, r + 3, 0, Math.PI * 2);
        ctx.stroke();
    }

    // Coulures de miel sous le bandeau (ou simple liseré).
    function drawDrips(height) {
        ctx.fillStyle = C.accent;
        ctx.beginPath();
        ctx.moveTo(0, height - 8);
        ctx.lineTo(W, height - 8);
        ctx.lineTo(W, height + 8);
        if (S.drips) {
            var drips = [22, 46, 18, 34, 14, 52, 24, 38, 16];
            var step = W / drips.length;
            for (var i = drips.length - 1; i >= 0; i--) {
                var mid = step * i + step / 2;
                ctx.lineTo(mid + 26, height + 8);
                ctx.bezierCurveTo(mid + 10, height + 8, mid + 18, height + drips[i], mid, height + drips[i]);
                ctx.bezierCurveTo(mid - 18, height + drips[i], mid - 10, height + 8, mid - 26, height + 8);
            }
        }
        ctx.lineTo(0, height + 8);
        ctx.closePath();
        ctx.fill();
    }

    function drawHeader(s, height) {
        ctx.fillStyle = C.dark;
        ctx.fillRect(0, 0, W, height);
        var photo = s.background && image(s.background.url);
        if (photo) {
            cover(photo, 0, 0, W, height, s.background.focus);
            var shade = ctx.createLinearGradient(0, 0, W, 0);
            shade.addColorStop(0, C.shade(.72));
            shade.addColorStop(1, C.shade(.88));
            ctx.fillStyle = shade;
            ctx.fillRect(0, 0, W, height);
        }
        if (S.comb) honeycomb(0, 0, W, height, 46, C.headerComb);
        if (S.motif) headerMotifs(height);
        drawDrips(height);

        var story = s.height === 1920;
        var radius = story ? 120 : 92;
        var x, width, y;
        ctx.save();
        // La guirlande prend sa place en haut : logo et titres descendent d'autant.
        var content = height;
        if (S.ornament === 'garland') {
            drawGarland();
            ctx.translate(0, GARLAND);
            content -= GARLAND;
        }
        if (story) {
            if (S.logo) drawLogo(W / 2, 56 + radius, radius);
            x = W / 2;
            width = W - MARGIN * 2;
            y = S.logo ? 56 + radius * 2 + 82 : content / 2 - 40;
            ctx.textAlign = 'center';
        } else {
            if (S.logo) drawLogo(MARGIN + radius, content / 2, radius);
            x = S.logo ? MARGIN + radius * 2 + 36 : MARGIN;
            width = W - x - MARGIN;
            y = content / 2 - 42;
            ctx.textAlign = 'left';
        }
        var t = S.titleScale;
        ctx.fillStyle = C.accentOnDark;
        fitText(data.brand, x, y, width, Math.round((story ? 92 : 82) * t), titleFont);
        ctx.fillStyle = C.onDark;
        var headline = fitText(s.texts.headline, x, y + (story ? 70 : 62), width, Math.round(42 * t), titleFont);
        ctx.fillStyle = C.tintOnDark;
        var tagline = fitText(s.texts.tagline, x, y + (story ? 120 : 108), width, 29, function (size) { return 'italic ' + font(size, 500); });
        zone('header', data.labels.header, [0, 0, W, height], [{ key: 'text:headline', rect: headline }, { key: 'text:tagline', rect: tagline }]);
        ctx.restore();
    }

    function drawBanner(text, y) {
        var width = W - MARGIN * 2;
        ctx.fillStyle = C.accent;
        roundRect(MARGIN, y, width, 70, 35);
        ctx.fill();
        ctx.fillStyle = C.onAccent;
        ctx.textAlign = 'center';
        var rect = fitText(text, W / 2, y + 47, width - 60, Math.round(36 * S.titleScale), titleFont);
        zone('banner', labels.banner, box(MARGIN, y, width, 70), [{ key: 'text:banner', rect: rect }]);
    }

    function drawFooter(s, height) {
        var top = s.height - height;
        ctx.fillStyle = C.dark;
        ctx.fillRect(0, top, W, height);
        ctx.fillStyle = C.accent;
        ctx.fillRect(0, top, W, 8);
        var rows = [
            { key: 'text:invitation', text: s.texts.invitation, size: Math.round(40 * S.titleScale), color: C.accentOnDark, make: titleFont, space: 54 },
            { key: 'text:contact', text: s.texts.contact, size: 27, color: C.onDark, make: function (size) { return font(size, 600); }, space: 40 },
            { key: 'text:social', text: s.texts.social, size: 24, color: C.tintOnDark, make: function (size) { return font(size, 400); }, space: 36 }
        ];
        // Les lignes vides restent modifiables depuis la zone du bas.
        var fields = rows.filter(function (r) { return !r.text; }).map(function (r) { return { key: r.key }; });
        rows = rows.filter(function (r) { return r.text; });
        var total = rows.reduce(function (sum, r) { return sum + r.space; }, 0);
        var inner = height - 8 - (S.ornament === 'frame' ? FRAME : 0);
        var y = top + 8 + (inner - total) / 2;
        var width = W - MARGIN * 2;
        var center = W / 2;
        var caption = null;
        if (s.qr && s.qr.image) {
            var qr = drawQr(s.qr.image, s.texts.qrCaption, top + 8, inner);
            caption = qr.caption;
            width -= qr.size + MARGIN;
            center = MARGIN + width / 2;
        }
        ctx.textAlign = 'center';
        var drawn = rows.map(function (r) {
            ctx.fillStyle = r.color;
            var rect = fitText(r.text, center, y + r.space * .74, width, r.size, r.make);
            y += r.space;
            return { key: r.key, rect: rect };
        });
        fields = drawn.concat(fields);
        if (s.qr) fields.push({ key: 'text:qrCaption', rect: caption });
        zone('footer', data.labels.footer, [0, top, W, height], fields);
    }

    function drawQr(img, caption, top, height) {
        var captionH = caption ? 30 : 0;
        var size = Math.min(240, height - 20 - captionH);
        var x = W - MARGIN - size;
        var y = top + (height - size - captionH) / 2;
        ctx.save();
        roundRect(x, y, size, size, 12);
        ctx.clip();
        ctx.drawImage(img, x, y, size, size);
        ctx.restore();
        var rect = null;
        if (caption) {
            ctx.textAlign = 'center';
            ctx.fillStyle = C.accentOnDark;
            rect = fitText(caption, x + size / 2, y + size + 24, size, 22, function (s) { return font(s, 700); });
        }
        return { size: size, caption: rect };
    }

    function describe(s) {
        return [data.brand, s.texts.headline, s.texts.banner]
            .concat(s.sections.map(function (section) {
                return section.title + ' : ' + section.products.map(function (p) {
                    return p.name + (p.badge ? ' (' + p.badge + ')' : '') + ' : ' + p.formats.map(function (f) { return f.label + ' ' + f.price; }).join(', ');
                }).join(' ; ');
            }))
            .concat(s.groups.map(function (g) {
                return g.title + ' : ' + g.items.map(function (o) { return o.name + (o.price ? ' ' + o.price : ''); }).join(', ');
            }))
            .concat(s.qr && s.qr.link ? ['QR code : ' + s.qr.link] : [])
            .filter(Boolean).join('. ');
    }

    function render() {
        S = design.current();
        C = S.colors;
        titleStack = S.titleStack || siteTitleStack;
        BODY = S.bodyStack || DEFAULT_BODY;
        S.fontFaces.forEach(ensureFont);
        var s = selection();
        zones = [];
        canvas.width = W;
        canvas.height = s.height;
        ctx.textBaseline = 'alphabetic';

        var paper = ctx.createLinearGradient(0, 0, 0, s.height);
        paper.addColorStop(0, C.paper);
        paper.addColorStop(1, C.paperEnd);
        ctx.fillStyle = paper;
        ctx.fillRect(0, 0, W, s.height);
        if (S.comb) honeycomb(0, 0, W, s.height, 62, C.comb);

        var headerH = s.height === 1920 ? 540 : s.height === 1350 ? 290 : 250;
        if (S.ornament === 'garland') headerH += GARLAND;
        var footerH = s.height === 1920 ? 230 : s.height === 1350 ? 170 : 152;
        // Le bas de l'image s'agrandit pour que le QR code reste facile à scanner.
        if (s.qr) footerH = s.height === 1920 ? 310 : s.height === 1350 ? 236 : 216;
        if (S.ornament === 'frame') footerH += FRAME;
        var empty = !s.products.length && !s.groups.length;
        drawHeader(s, headerH);
        var top = headerH + (S.drips ? 56 : 34);
        if (s.texts.banner) {
            var bannerTop = headerH + (S.drips ? 60 : 30);
            drawBanner(s.texts.banner, bannerTop);
            top = bannerTop + 92;
        }
        if (S.motif) marginMotifs(top, s.height - footerH - 26);
        var scale = empty ? 1 : drawBody(s, top, s.height - footerH - 26 - top);
        drawFooter(s, footerH);
        if (S.ornament === 'frame') drawFrame(s.height);

        canvas.setAttribute('aria-label', describe(s));
        // Pas de téléchargement tant que le QR code demandé ou une photo manque.
        var qrMessage = s.qr && s.qr.message;
        var waiting = pendingImages > 0 ? labels.loadingPhotos : '';
        status.textContent = empty ? labels.empty : qrMessage || waiting || (scale < .6 ? labels.small : labels.ready);
        downloadButton.disabled = shareButton.disabled = empty || !!qrMessage || !!waiting;
        updatePublishButtons();
        live.setZones(zones, s.height);
    }

    var pending = 0;
    var ready = false;
    function schedule() {
        if (!ready) return;
        cancelAnimationFrame(pending);
        pending = requestAnimationFrame(render);
    }

    var design = window.gbCarteDesign(root, data);
    var live = window.gbCarteLive(root, data, schedule);
    live.shortcuts = design.shortcuts;

    // « Toute la gamme » coche ou décoche tous ses formats, et reflète les choix faits un par un.
    function syncRanges(changed) {
        root.querySelectorAll('[data-gb-carte-range-block]').forEach(function (block) {
            var all = block.querySelector('[data-gb-carte-range]');
            var formats = Array.prototype.slice.call(block.querySelectorAll('[data-gb-carte-format-id]'));
            if (changed === all) formats.forEach(function (i) { i.checked = all.checked; });
            var checked = formats.filter(function (i) { return i.checked; }).length;
            all.checked = checked > 0 && checked === formats.length;
            all.indeterminate = checked > 0 && checked < formats.length;
        });
    }
    root.addEventListener('change', function (event) { syncRanges(event.target); });
    var holidays = window.gbCarteHolidays(root, data, { design: design, redraw: schedule });
    window.gbCarteTemplates(root, data, { live: live, design: design, syncRanges: syncRanges, holidays: holidays, redraw: schedule }).restore();
    holidays.refresh();
    holidays.open();
    syncRanges();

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

    function updatePublishButtons() {
        if (!publishForm) return;
        var story = canvas.height === 1920;
        publishForm.querySelector('[data-gb-carte-social-story]').hidden = !story;
        publishForm.querySelectorAll('button[name="network"]').forEach(function (button) {
            button.disabled = publishing || story || downloadButton.disabled;
        });
    }

    if (publishForm) {
        var publishStatus = publishForm.querySelector('[data-gb-carte-social-status]');
        publishForm.addEventListener('submit', async function (event) {
            event.preventDefault();
            var button = event.submitter;
            if (!button || button.disabled || publishing || !window.confirm(button.dataset.confirm)) return;

            publishing = true;
            updatePublishButtons();
            publishStatus.textContent = labels.publishing;

            try {
                var body = new FormData(publishForm);
                body.set('network', button.value);
                body.set('targetId', button.dataset.target);
                body.set('alt', canvas.getAttribute('aria-label').slice(0, labels.maxPublishAlt));
                var jpeg = await new Promise(function (resolve) { canvas.toBlob(resolve, 'image/jpeg', .94); });
                if (!jpeg) {
                    publishStatus.textContent = labels.failed;
                    return;
                }
                body.set('image', jpeg, 'carte-guysbee.jpg');
                var response = await fetch(publishForm.action, { method: 'POST', body: body });
                if (response.redirected || response.status === 401 || response.status === 403) {
                    publishStatus.textContent = labels.publishSession;
                    return;
                }
                var result = await response.json();
                publishStatus.textContent = result?.message || labels.publishFailed;
            } catch (error) {
                publishStatus.textContent = labels.publishFailed;
            } finally {
                publishing = false;
                updatePublishButtons();
            }
        });
    }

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
        ready = true;
        render();
    }).catch(function () {
        status.textContent = labels.failed;
    });
})();
