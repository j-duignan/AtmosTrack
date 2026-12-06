/* AtmosTrack shared client: API access, location state, search UI, formatting, chart theme. */
(function () {
    'use strict';

    const STORAGE_CURRENT = 'atmos.current';
    const STORAGE_RECENT = 'atmos.recent';
    const MAX_RECENT = 8;
    const DEFAULT_LOCATION = { name: 'London', country: 'United Kingdom', lat: 51.5085, lon: -0.1257 };

    const ICONS = {
        'clear-day': '☀️', 'clear-night': '🌙', 'partly-cloudy-day': '⛅', 'partly-cloudy-night': '☁️',
        'cloudy': '☁️', 'fog': '🌫️', 'drizzle': '🌦️', 'rain': '🌧️', 'rain-heavy': '🌧️', 'showers': '🌦️',
        'sleet': '🌨️', 'snow': '🌨️', 'snow-heavy': '❄️', 'thunderstorm': '⛈️', 'unknown': '❔'
    };

    // ---------- helpers ----------
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const num = (v, digits = 0) => v == null ? '–' : Number(v).toFixed(digits);
    const icon = key => ICONS[key] || ICONS.unknown;

    function readJson(key, fallback) {
        try { return JSON.parse(localStorage.getItem(key)) ?? fallback; } catch { return fallback; }
    }
    function writeJson(key, value) {
        try { localStorage.setItem(key, JSON.stringify(value)); } catch { /* storage unavailable (private mode) */ }
    }

    /** Formats a UTC instant as wall-clock time at a location with the given UTC offset. */
    function local(utcIso, offsetSeconds, options) {
        if (!utcIso) return '–';
        const shifted = new Date(new Date(utcIso).getTime() + (offsetSeconds || 0) * 1000);
        return shifted.toLocaleString('en-GB', Object.assign({ timeZone: 'UTC' }, options));
    }
    const time = (iso, off) => local(iso, off, { hour: '2-digit', minute: '2-digit' });
    const dayName = (dateStr, opts) => new Date(dateStr + 'T00:00:00Z').toLocaleDateString('en-GB', Object.assign({ timeZone: 'UTC' }, opts));

    const COMPASS = ['N', 'NNE', 'NE', 'ENE', 'E', 'ESE', 'SE', 'SSE', 'S', 'SSW', 'SW', 'WSW', 'W', 'WNW', 'NW', 'NNW'];
    const compass = deg => deg == null ? '' : COMPASS[Math.round(deg / 22.5) % 16];

    // ---------- API ----------
    async function api(path, params, init) {
        const url = params ? path + '?' + new URLSearchParams(params).toString() : path;
        let response;
        try {
            response = await fetch(url, Object.assign({ headers: { Accept: 'application/json' } }, init));
        } catch {
            throw new Error('Network error – check your connection.');
        }
        if (!response.ok) {
            let message = 'Request failed (' + response.status + ').';
            if (response.status === 429) message = 'Too many requests – please wait a moment.';
            else {
                try { const p = await response.json(); message = p.detail || p.title || message; } catch { /* non-JSON error body */ }
            }
            throw new Error(message);
        }
        return response.status === 204 ? null : response.json();
    }

    // ---------- saved locations (signed-in users) ----------
    const isAuthed = document.body.dataset.auth === 'true';
    const csrf = () => document.querySelector('meta[name=csrf-token]')?.content || '';
    let saved = [];
    let markSavedReady;
    const savedReady = new Promise(resolve => { markSavedReady = resolve; });
    const sameSpot = (a, b) => Math.abs(a.lat - b.lat) < 0.0005 && Math.abs(a.lon - b.lon) < 0.0005;

    async function loadSaved() {
        if (!isAuthed) { markSavedReady(); return; }
        try {
            saved = (await api('/api/locations')).map(l => ({ id: l.id, name: l.name, country: l.country || '', region: l.region || '', timezone: l.timezone || '', lat: l.latitude, lon: l.longitude }));
        } catch (err) { showStatus('Saved locations: ' + err.message); }
        renderSaved();
        markSavedReady();
    }

    function renderSaved() {
        const ul = document.getElementById('saved-list');
        if (ul) {
            ul.replaceChildren();
            if (!saved.length) {
                const li = document.createElement('li');
                li.className = 'side-note';
                li.textContent = 'None yet – use ☆ Save.';
                ul.append(li);
            }
            for (const loc of saved) {
                const li = document.createElement('li');
                li.className = 'saved-item' + (sameSpot(loc, current) ? ' current' : '');
                const open = document.createElement('button');
                open.type = 'button';
                open.textContent = loc.name;
                if (loc.country) { const small = document.createElement('small'); small.textContent = ' · ' + loc.country; open.append(small); }
                open.addEventListener('click', () => setLocation(loc));
                const del = document.createElement('button');
                del.type = 'button';
                del.className = 'saved-remove';
                del.setAttribute('aria-label', 'Remove ' + loc.name);
                del.textContent = '×';
                del.addEventListener('click', () => removeSaved(loc));
                li.append(open, del);
                ul.append(li);
            }
        }
        const btn = document.getElementById('save-location');
        if (btn) {
            const already = saved.some(l => sameSpot(l, current));
            btn.textContent = already ? '★ Saved' : '☆ Save';
            btn.disabled = already;
        }
    }

    async function saveCurrent() {
        showStatus('');
        try {
            await api('/api/locations', null, {
                method: 'POST',
                headers: { Accept: 'application/json', 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf() },
                body: JSON.stringify({ name: current.name, country: current.country || null, region: current.region || null, timezone: current.timezone || null, latitude: current.lat, longitude: current.lon })
            });
            await loadSaved();
        } catch (err) { showStatus('Could not save location: ' + err.message); }
    }

    async function removeSaved(loc) {
        showStatus('');
        try {
            await api('/api/locations/' + loc.id, null, { method: 'DELETE', headers: { Accept: 'application/json', 'X-CSRF-TOKEN': csrf() } });
            await loadSaved();
        } catch (err) { showStatus('Could not remove location: ' + err.message); }
    }

    // ---------- location state ----------
    const listeners = [];
    let current = readJson(STORAGE_CURRENT, null) || DEFAULT_LOCATION;

    function recents() { return readJson(STORAGE_RECENT, []); }
    if (!recents().length) writeJson(STORAGE_RECENT, [current]);

    function setLocation(loc) {
        current = { name: loc.name, country: loc.country || '', region: loc.region || '', timezone: loc.timezone || '', lat: Number(loc.lat), lon: Number(loc.lon) };
        writeJson(STORAGE_CURRENT, current);
        const key = l => l.lat.toFixed(2) + ',' + l.lon.toFixed(2);
        const list = [current, ...recents().filter(r => key(r) !== key(current))].slice(0, MAX_RECENT);
        writeJson(STORAGE_RECENT, list);
        renderRecents();
        updateTopbar();
        renderSaved();
        listeners.forEach(cb => cb(current));
    }

    /** Runs cb now and whenever the selected location changes. */
    function onLocation(cb) { listeners.push(cb); cb(current); }

    function label(loc) { return loc.country ? loc.name + ', ' + loc.country : loc.name; }

    function updateTopbar() {
        const el = document.getElementById('topbar-location');
        if (el) el.textContent = label(current);
    }

    function setTopbarTime(text) {
        const el = document.getElementById('topbar-time');
        if (el) el.textContent = text || '';
    }

    function showStatus(message) {
        const el = document.getElementById('status');
        if (!el) return;
        el.textContent = message || '';
        el.classList.toggle('d-none', !message);
    }

    // ---------- recents ----------
    function renderRecents() {
        const ul = document.getElementById('recent-list');
        if (!ul) return;
        ul.replaceChildren();
        const list = recents();
        if (!list.length) {
            const li = document.createElement('li');
            li.className = 'side-note';
            li.textContent = 'None yet – search for a place.';
            ul.append(li);
            return;
        }
        for (const loc of list) {
            const li = document.createElement('li');
            if (loc.lat === current.lat && loc.lon === current.lon) li.className = 'current';
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.textContent = loc.name;
            if (loc.country) {
                const small = document.createElement('small');
                small.textContent = ' · ' + loc.country;
                btn.append(small);
            }
            btn.addEventListener('click', () => setLocation(loc));
            li.append(btn);
            ul.append(li);
        }
    }

    // ---------- search ----------
    function initSearch() {
        const input = document.getElementById('location-search');
        const results = document.getElementById('search-results');
        if (!input || !results) return;

        let timer = null;
        let seq = 0;
        let items = [];
        let active = -1;

        const close = () => { results.classList.add('d-none'); input.setAttribute('aria-expanded', 'false'); active = -1; };

        function render(message) {
            results.replaceChildren();
            if (message) {
                const li = document.createElement('li');
                li.className = 'empty';
                li.textContent = message;
                results.append(li);
            }
            items.forEach((item, i) => {
                const li = document.createElement('li');
                li.setAttribute('role', 'option');
                li.textContent = item.name;
                const small = document.createElement('small');
                small.textContent = [item.region, item.country].filter(Boolean).join(', ');
                li.append(small);
                li.addEventListener('mousedown', e => { e.preventDefault(); choose(i); });
                results.append(li);
            });
            results.classList.remove('d-none');
            input.setAttribute('aria-expanded', 'true');
        }

        function choose(i) {
            const item = items[i];
            if (!item) return;
            setLocation({ name: item.name, country: item.country, region: item.region, timezone: item.timezone, lat: item.latitude, lon: item.longitude });
            input.value = '';
            close();
            bootstrap.Offcanvas.getInstance(document.getElementById('sidebar'))?.hide();
        }

        async function run(q) {
            const mine = ++seq;
            try {
                const data = await api('/api/locations/search', { q, count: 8 });
                if (mine !== seq) return; // a newer query superseded this one
                items = data;
                render(data.length ? null : 'No matches found.');
            } catch (err) {
                if (mine !== seq) return;
                items = [];
                render(err.message);
            }
        }

        input.addEventListener('input', () => {
            clearTimeout(timer);
            const q = input.value.trim();
            if (q.length < 2) { seq++; items = []; close(); return; }
            timer = setTimeout(() => run(q), 300);
        });
        input.addEventListener('keydown', e => {
            const options = results.querySelectorAll('li[role=option]');
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                if (!options.length) return;
                e.preventDefault();
                active = (active + (e.key === 'ArrowDown' ? 1 : -1) + options.length) % options.length;
                options.forEach((o, i) => o.classList.toggle('active', i === active));
            } else if (e.key === 'Enter') {
                e.preventDefault();
                if (items.length) choose(active >= 0 ? active : 0);
            } else if (e.key === 'Escape') {
                close();
            }
        });
        input.addEventListener('blur', close);

        document.getElementById('use-my-location')?.addEventListener('click', () => {
            if (!navigator.geolocation) { showStatus('Geolocation is not supported by this browser.'); return; }
            navigator.geolocation.getCurrentPosition(
                pos => setLocation({ name: 'My location', country: '', lat: pos.coords.latitude, lon: pos.coords.longitude }),
                () => showStatus('Could not get your location – permission denied or unavailable.'),
                { timeout: 10000 });
        });
    }

    // ---------- charts ----------
    function themeCharts() {
        if (!window.Chart) return;
        Chart.defaults.color = '#8b98b4';
        Chart.defaults.borderColor = 'rgba(139, 152, 180, 0.12)';
        Chart.defaults.font.family = '"Segoe UI", system-ui, sans-serif';
        Chart.defaults.maintainAspectRatio = false;
        Chart.defaults.plugins.legend.labels.usePointStyle = true;
        Chart.defaults.plugins.legend.labels.boxWidth = 8;
        Chart.defaults.plugins.tooltip.backgroundColor = '#1e2b47';
        Chart.defaults.plugins.tooltip.padding = 10;
        Chart.defaults.interaction = { mode: 'index', intersect: false };
    }

    /** Creates or replaces the chart on a canvas. */
    const charts = {};
    function chart(id, config) {
        charts[id]?.destroy();
        const canvas = document.getElementById(id);
        if (!canvas) return null;
        charts[id] = new Chart(canvas, config);
        return charts[id];
    }

    window.Atmos = {
        api, esc, num, icon, time, local, dayName, compass, onLocation, label, showStatus, setTopbarTime, chart,
        setLocation, isAuthed, savedReady, findSaved: () => saved.find(l => sameSpot(l, current)) || null,
        savedLocations: () => saved.slice(), recentLocations: recents, current: () => current
    };

    themeCharts();
    renderRecents();
    updateTopbar();
    initSearch();
    document.getElementById('save-location')?.addEventListener('click', saveCurrent);
    loadSaved();
})();
