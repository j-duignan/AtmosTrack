/* Weather map: Leaflet with live-conditions markers for saved/recent locations, and click-to-query anywhere. */
(function () {
    'use strict';
    const A = window.Atmos;
    const MAX_MARKERS = 20;

    // Each layer maps a current-weather field to a label, a unit and a colour ramp (value -> colour stops).
    const LAYERS = {
        temperature: { unit: '°C', value: c => c.temperatureC, digits: 0, stops: [[-15, '#3b82f6'], [0, '#38bdf8'], [10, '#4ade80'], [20, '#facc15'], [30, '#fb923c'], [40, '#ef4444']] },
        wind: { unit: ' km/h', value: c => c.windSpeedKmh, digits: 0, stops: [[0, '#4ade80'], [20, '#facc15'], [40, '#fb923c'], [70, '#ef4444']] },
        humidity: { unit: '%', value: c => c.humidityPercent, digits: 0, stops: [[0, '#fde68a'], [50, '#7dd3fc'], [100, '#2563eb']] },
        rain: { unit: ' mm', value: c => c.precipitationMm, digits: 1, stops: [[0, '#94a3b8'], [1, '#7dd3fc'], [5, '#3b82f6'], [15, '#6d28d9']] }
    };

    let layer = localStorage.getItem('atmos.mapLayer');
    if (!LAYERS[layer]) layer = 'temperature';

    const map = L.map('map', { worldCopyJump: true, minZoom: 2 }).setView([A.current().lat, A.current().lon], 5);
    // Standard OSM tiles need no API key (fine for light use; see the OSM tile usage policy and swap provider for heavy traffic).
    // They are darkened with a CSS filter in site.css to match the theme.
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 18,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    const markerLayer = L.layerGroup().addTo(map);
    let points = [];   // { loc, weather|null }
    let popup = null;
    let loadSeq = 0;

    // ---------- colour helpers ----------
    function hexToRgb(h) { const n = parseInt(h.slice(1), 16); return [n >> 16 & 255, n >> 8 & 255, n & 255]; }
    function colourFor(def, v) {
        if (v == null) return '#64748b';
        const s = def.stops;
        if (v <= s[0][0]) return s[0][1];
        if (v >= s[s.length - 1][0]) return s[s.length - 1][1];
        for (let i = 1; i < s.length; i++) {
            if (v <= s[i][0]) {
                const [v0, c0] = s[i - 1], [v1, c1] = s[i];
                const t = (v - v0) / (v1 - v0);
                const a = hexToRgb(c0), b = hexToRgb(c1);
                return 'rgb(' + a.map((x, k) => Math.round(x + (b[k] - x) * t)).join(',') + ')';
            }
        }
        return s[s.length - 1][1];
    }

    // ---------- legend ----------
    function renderLegend() {
        const def = LAYERS[layer];
        const el = document.getElementById('map-legend');
        el.replaceChildren();
        const bar = document.createElement('div');
        bar.className = 'legend-bar';
        bar.style.background = 'linear-gradient(to right, ' + def.stops.map(s => s[1]).join(',') + ')';
        const lo = document.createElement('span'); lo.textContent = def.stops[0][0] + def.unit;
        const hi = document.createElement('span'); hi.textContent = def.stops[def.stops.length - 1][0] + def.unit + '+';
        el.append(lo, bar, hi);
    }

    // ---------- markers ----------
    function labelOf(def, weather) {
        const v = weather ? def.value(weather) : null;
        return v == null ? '–' : A.num(v, def.digits) + def.unit.trim();
    }

    function renderMarkers() {
        const def = LAYERS[layer];
        markerLayer.clearLayers();
        for (const p of points) {
            const v = p.weather ? def.value(p.weather) : null;
            const icon = L.divIcon({
                className: 'wx-marker-wrap',
                // Label is a formatted number plus a constant unit, so it is safe to interpolate.
                html: '<div class="wx-marker" style="background:' + colourFor(def, v) + '">' + labelOf(def, p.weather) + '</div>',
                iconSize: [54, 28], iconAnchor: [27, 14]
            });
            const marker = L.marker([p.loc.lat, p.loc.lon], { icon, title: p.loc.name });
            marker.on('click', () => openPopup(p.loc, p.weather, [p.loc.lat, p.loc.lon]));
            marker.addTo(markerLayer);
        }
    }

    // ---------- popup (DOM nodes only; place names come from an external API) ----------
    function openPopup(loc, weather, latlng, message) {
        const root = document.createElement('div');
        root.className = 'wx-popup';
        const h = document.createElement('div');
        h.className = 'wx-popup-title';
        h.textContent = loc.name;
        root.append(h);

        if (weather) {
            const line = document.createElement('div');
            line.textContent = A.icon(weather.icon) + ' ' + A.num(weather.temperatureC, 1) + '°C · ' + weather.description;
            const facts = document.createElement('div');
            facts.className = 'wx-popup-facts';
            facts.textContent = 'Wind ' + A.num(weather.windSpeedKmh, 0) + ' km/h ' + A.compass(weather.windDirectionDegrees) +
                ' · Humidity ' + A.num(weather.humidityPercent) + '% · ' + A.num(weather.pressureHpa, 0) + ' hPa';
            root.append(line, facts);
        } else {
            const m = document.createElement('div');
            m.textContent = message || 'Conditions unavailable.';
            root.append(m);
        }

        if (weather) {
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'btn btn-sm btn-primary mt-2';
            btn.textContent = 'Open dashboard';
            btn.addEventListener('click', () => {
                A.setLocation(loc);
                window.location.href = '/';
            });
            root.append(btn);
        }
        popup = L.popup({ maxWidth: 260 }).setLatLng(latlng).setContent(root).openOn(map);
    }

    // ---------- data ----------
    function gatherLocations() {
        const seen = new Set();
        const out = [];
        const add = l => {
            const key = Number(l.lat).toFixed(2) + ',' + Number(l.lon).toFixed(2);
            if (seen.has(key) || out.length >= MAX_MARKERS) return;
            seen.add(key);
            out.push(l);
        };
        add(A.current());
        A.savedLocations().forEach(add);
        A.recentLocations().forEach(add);
        return out;
    }

    async function loadPoints() {
        const mine = ++loadSeq;
        await A.savedReady;
        const locations = gatherLocations();
        const results = await Promise.allSettled(locations.map(l => A.api('/api/weather/current', { lat: l.lat, lon: l.lon })));
        if (mine !== loadSeq) return;
        points = locations.map((loc, i) => ({ loc, weather: results[i].status === 'fulfilled' ? results[i].value : null }));
        if (points.length && results.every(r => r.status === 'rejected')) A.showStatus('Map: ' + results[0].reason.message);
        renderMarkers();
    }

    // ---------- click anywhere ----------
    let clickSeq = 0;
    map.on('click', async e => {
        const mine = ++clickSeq;
        const wrapped = e.latlng.wrap();
        const loc = { name: 'Map point (' + wrapped.lat.toFixed(2) + ', ' + wrapped.lng.toFixed(2) + ')', country: '', lat: wrapped.lat, lon: wrapped.lng };
        openPopup(loc, null, e.latlng, 'Loading…');
        try {
            const weather = await A.api('/api/weather/current', { lat: loc.lat, lon: loc.lon });
            if (mine === clickSeq) openPopup(loc, weather, e.latlng);
        } catch (err) {
            if (mine === clickSeq) openPopup(loc, null, e.latlng, err.message);
        }
    });

    // ---------- layer switching ----------
    document.querySelectorAll('#layer-buttons button').forEach(btn => {
        btn.addEventListener('click', () => {
            layer = btn.dataset.layer;
            localStorage.setItem('atmos.mapLayer', layer);
            syncLayerButtons();
            renderLegend();
            renderMarkers();
        });
    });
    function syncLayerButtons() {
        document.querySelectorAll('#layer-buttons button').forEach(b => b.classList.toggle('active', b.dataset.layer === layer));
    }

    // Location changes (e.g. via the sidebar search) re-centre the map and refresh markers.
    let first = true;
    A.onLocation(loc => {
        if (!first) map.flyTo([loc.lat, loc.lon], Math.max(map.getZoom(), 6));
        first = false;
        loadPoints();
    });

    syncLayerButtons();
    renderLegend();
    setInterval(loadPoints, 5 * 60 * 1000);
})();
