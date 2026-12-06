/* History page: archive data (any location) plus AtmosTrack's own tracked observations (saved locations). */
(function () {
    'use strict';
    const A = window.Atmos;
    const $ = id => document.getElementById(id);
    const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };

    let days = Number(localStorage.getItem('atmos.historyDays')) || 30;
    let seq = 0;

    document.querySelectorAll('#range-buttons button').forEach(btn => {
        btn.addEventListener('click', () => {
            days = Number(btn.dataset.days);
            localStorage.setItem('atmos.historyDays', String(days));
            load(A.current());
        });
    });

    A.onLocation(load);

    function isoDate(d) { return d.toISOString().slice(0, 10); }

    async function load(loc) {
        const mine = ++seq;
        A.showStatus('');
        document.querySelectorAll('#range-buttons button').forEach(b => b.classList.toggle('active', Number(b.dataset.days) === days));

        const to = new Date(); to.setUTCDate(to.getUTCDate() - 1);
        const from = new Date(to); from.setUTCDate(from.getUTCDate() - (days - 1));

        try {
            const rows = await A.api('/api/weather/history', { lat: loc.lat, lon: loc.lon, from: isoDate(from), to: isoDate(to) });
            if (mine !== seq) return;
            render(rows);
        } catch (err) {
            if (mine !== seq) return;
            A.showStatus('History: ' + err.message);
        }
        loadTracked(loc, mine);
    }

    function render(rows) {
        const labels = rows.map(r => A.dayName(r.date, { day: 'numeric', month: 'short' }));
        const present = f => rows.filter(r => r[f] != null);

        const means = present('temperatureMeanC');
        set('h-mean', means.length ? A.num(means.reduce((s, r) => s + r.temperatureMeanC, 0) / means.length, 1) : '–');
        set('h-range', rows.length ? rows[0].date + ' → ' + rows[rows.length - 1].date : '');

        const maxRow = present('temperatureMaxC').reduce((b, r) => (!b || r.temperatureMaxC > b.temperatureMaxC) ? r : b, null);
        const minRow = present('temperatureMinC').reduce((b, r) => (!b || r.temperatureMinC < b.temperatureMinC) ? r : b, null);
        set('h-max', maxRow ? A.num(maxRow.temperatureMaxC, 1) : '–');
        set('h-max-date', maxRow ? maxRow.date : '');
        set('h-min', minRow ? A.num(minRow.temperatureMinC, 1) : '–');
        set('h-min-date', minRow ? minRow.date : '');

        const rain = present('precipitationSumMm');
        set('h-rain', rain.length ? A.num(rain.reduce((s, r) => s + r.precipitationSumMm, 0), 1) : '–');
        set('h-rain-foot', rain.length ? rain.filter(r => r.precipitationSumMm >= 1).length + ' rainy days' : '');

        const windRow = present('windSpeedMaxKmh').reduce((b, r) => (!b || r.windSpeedMaxKmh > b.windSpeedMaxKmh) ? r : b, null);
        set('h-wind', windRow ? A.num(windRow.windSpeedMaxKmh, 0) : '–');
        set('h-wind-date', windRow ? windRow.date : '');

        const xAxis = { ticks: { maxTicksLimit: 10, maxRotation: 0 }, grid: { display: false } };

        A.chart('chart-hist-temp', {
            type: 'line',
            data: {
                labels,
                datasets: [
                    { label: 'High (°C)', data: rows.map(r => r.temperatureMaxC), borderColor: '#ffb454', tension: .3, pointRadius: 0 },
                    { label: 'Mean (°C)', data: rows.map(r => r.temperatureMeanC), borderColor: '#4cc2ff', borderDash: [4, 3], tension: .3, pointRadius: 0 },
                    { label: 'Low (°C)', data: rows.map(r => r.temperatureMinC), borderColor: '#5b8def', tension: .3, pointRadius: 0 }
                ]
            },
            options: { scales: { x: xAxis, y: { title: { display: true, text: '°C' } } } }
        });

        A.chart('chart-hist-rain', {
            type: 'bar',
            data: { labels, datasets: [{ label: 'Rainfall (mm)', data: rows.map(r => r.precipitationSumMm), backgroundColor: '#5b8def' }] },
            options: { plugins: { legend: { display: false } }, scales: { x: xAxis, y: { beginAtZero: true, title: { display: true, text: 'mm' } } } }
        });

        A.chart('chart-hist-wind', {
            type: 'line',
            data: { labels, datasets: [{ label: 'Peak wind (km/h)', data: rows.map(r => r.windSpeedMaxKmh), borderColor: '#4ade80', backgroundColor: 'rgba(74,222,128,.12)', fill: true, tension: .3, pointRadius: 0 }] },
            options: { plugins: { legend: { display: false } }, scales: { x: xAxis, y: { beginAtZero: true, title: { display: true, text: 'km/h' } } } }
        });
    }

    async function loadTracked(loc, mine) {
        const note = $('tracked-note');
        const box = $('tracked-box');
        box.classList.add('d-none');
        if (!A.isAuthed) { note.textContent = 'Sign in and save this location to track observations over time.'; return; }

        await A.savedReady;
        if (mine !== seq) return;
        const saved = A.findSaved();
        if (!saved) { note.textContent = 'Save this location (☆ Save) and AtmosTrack will record its conditions every 30 minutes.'; return; }

        try {
            const rows = await A.api('/api/locations/' + saved.id + '/observations');
            if (mine !== seq) return;
            if (!rows.length) { note.textContent = 'No observations recorded yet – the first scheduled collection will add some.'; return; }
            note.textContent = rows.length + ' observations recorded for ' + saved.name + '.';
            box.classList.remove('d-none');
            A.chart('chart-tracked', {
                type: 'line',
                data: {
                    labels: rows.map(r => new Date(r.observedAtUtc).toLocaleString('en-GB', { weekday: 'short', hour: '2-digit', minute: '2-digit' })),
                    datasets: [
                        { label: 'Temperature (°C)', data: rows.map(r => r.temperatureC), borderColor: '#ffb454', tension: .3, pointRadius: 2, yAxisID: 'y' },
                        { label: 'Humidity (%)', data: rows.map(r => r.humidityPercent), borderColor: '#4ade80', borderDash: [5, 4], tension: .3, pointRadius: 0, yAxisID: 'y1' }
                    ]
                },
                options: { scales: { x: { ticks: { maxTicksLimit: 8, maxRotation: 0 }, grid: { display: false } }, y: { title: { display: true, text: '°C' } }, y1: { position: 'right', min: 0, max: 100, grid: { drawOnChartArea: false }, title: { display: true, text: '%' } } } }
            });
        } catch (err) {
            if (mine === seq) note.textContent = 'Could not load tracked observations: ' + err.message;
        }
    }
})();
