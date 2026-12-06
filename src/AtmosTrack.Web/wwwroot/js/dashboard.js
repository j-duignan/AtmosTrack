/* Dashboard page: current conditions, 48h chart, daily rainfall, 7-day strip. */
(function () {
    'use strict';
    const A = window.Atmos;
    const $ = id => document.getElementById(id);
    const set = (id, value) => { const el = $(id); if (el) el.textContent = value; };

    let requestSeq = 0;
    let clockTimer = null;

    A.onLocation(load);

    async function load(loc) {
        const mine = ++requestSeq;
        document.body.classList.add('loading');
        document.querySelector('.hero')?.classList.add('skeleton');
        A.showStatus('');
        const params = { lat: loc.lat, lon: loc.lon };

        const [current, forecast] = await Promise.allSettled([
            A.api('/api/weather/current', params),
            A.api('/api/weather/forecast', params)
        ]);
        if (mine !== requestSeq) return; // user switched location while loading

        document.querySelector('.hero')?.classList.remove('skeleton');
        const errors = [];
        if (current.status === 'fulfilled') renderCurrent(current.value); else errors.push('Current conditions: ' + current.reason.message);
        if (forecast.status === 'fulfilled') renderForecast(forecast.value); else errors.push('Forecast: ' + forecast.reason.message);
        renderToday(current.value, forecast.value);
        if (errors.length) A.showStatus(errors.join(' '));
        loadAlerts(mine);
    }

    /** Alerts exist only for saved locations (they are produced by the collector), so they show for signed-in users. */
    async function loadAlerts(mine) {
        const panel = $('alerts-panel');
        panel.classList.add('d-none');
        panel.replaceChildren();
        if (!A.isAuthed) return;
        await A.savedReady;
        const saved = A.findSaved();
        if (!saved || mine !== requestSeq) return;
        let alerts;
        try { alerts = await A.api('/api/alerts', { locationId: saved.id }); } catch { return; }
        if (mine !== requestSeq || !alerts.length) return;
        for (const a of alerts) {
            const row = document.createElement('div');
            row.className = 'alert-row sev-' + a.severity.toLowerCase();
            const badge = document.createElement('span');
            badge.className = 'sev-badge';
            badge.textContent = a.severity;
            const body = document.createElement('div');
            const title = document.createElement('div');
            title.className = 'alert-title';
            title.textContent = a.title;
            const msg = document.createElement('div');
            msg.className = 'alert-msg';
            msg.textContent = a.message;
            body.append(title, msg);
            row.append(badge, body);
            panel.append(row);
        }
        panel.classList.remove('d-none');
    }

    function renderCurrent(c) {
        set('hero-icon', A.icon(c.icon));
        set('hero-temp', A.num(c.temperatureC, 0));
        set('hero-desc', c.description);
        set('hero-feels', A.num(c.apparentTemperatureC, 0));
        set('hero-observed', A.time(c.observedAtUtc, c.utcOffsetSeconds) + ' local');

        set('stat-temp', A.num(c.temperatureC, 1));
        set('stat-temp-foot', 'Feels like ' + A.num(c.apparentTemperatureC, 1) + '°C');
        set('stat-humidity', A.num(c.humidityPercent));
        $('meter-humidity').style.width = (c.humidityPercent ?? 0) + '%';
        set('stat-humidity-foot', humidityLabel(c.humidityPercent));
        set('stat-pressure', A.num(c.pressureHpa, 0));
        set('stat-pressure-foot', pressureLabel(c.pressureHpa));
        set('stat-wind', A.num(c.windSpeedKmh, 0));
        set('stat-wind-foot', (A.compass(c.windDirectionDegrees) || '–') + (c.windGustKmh != null ? ' · gusts ' + A.num(c.windGustKmh, 0) + ' km/h' : ''));
        // Wind direction is where the wind comes FROM; the arrow points where it blows TO.
        $('wind-arrow').style.transform = 'rotate(' + (((c.windDirectionDegrees ?? 0) + 180) % 360) + 'deg)';
        set('stat-cloud', A.num(c.cloudCoverPercent));
        $('meter-cloud').style.width = (c.cloudCoverPercent ?? 0) + '%';
        set('stat-precip', A.num(c.precipitationMm, 1));
        set('stat-precip-foot', c.precipitationMm > 0 ? 'Precipitating now' : 'None right now');

        clearInterval(clockTimer);
        const tick = () => A.setTopbarTime('Local time ' + A.time(new Date().toISOString(), c.utcOffsetSeconds));
        tick();
        clockTimer = setInterval(tick, 30000);
    }

    /** Hero range/sun/UV come from today's daily forecast. */
    function renderToday(current, forecast) {
        const today = forecast?.daily?.[0];
        if (!today) { set('hero-range', ''); return; }
        const off = forecast.utcOffsetSeconds;
        set('hero-range', 'H ' + A.num(today.temperatureMaxC, 0) + '° · L ' + A.num(today.temperatureMinC, 0) + '°');
        set('hero-sunrise', A.time(today.sunriseUtc, off));
        set('hero-sunset', A.time(today.sunsetUtc, off));
        set('hero-uv', A.num(today.uvIndexMax, 1));
    }

    function renderForecast(f) {
        renderHourlyChart(f);
        renderRainChart(f);
        renderDays(f);
    }

    function renderHourlyChart(f) {
        const off = f.utcOffsetSeconds;
        const labels = f.hourly.map(h => A.local(h.timeUtc, off, { weekday: 'short', hour: '2-digit', minute: '2-digit' }));
        A.chart('chart-hourly', {
            data: {
                labels,
                datasets: [
                    { type: 'line', label: 'Temperature (°C)', data: f.hourly.map(h => h.temperatureC), borderColor: '#4cc2ff', backgroundColor: 'rgba(76,194,255,.15)', fill: true, tension: .35, pointRadius: 0, yAxisID: 'y', order: 1 },
                    { type: 'bar', label: 'Rain chance (%)', data: f.hourly.map(h => h.precipitationProbabilityPercent), backgroundColor: 'rgba(91,141,239,.45)', yAxisID: 'y1', order: 2 }
                ]
            },
            options: {
                scales: {
                    x: { ticks: { maxTicksLimit: 8, maxRotation: 0 }, grid: { display: false } },
                    y: { position: 'left', title: { display: true, text: '°C' } },
                    y1: { position: 'right', min: 0, max: 100, grid: { drawOnChartArea: false }, title: { display: true, text: '%' } }
                }
            }
        });
    }

    function renderRainChart(f) {
        A.chart('chart-rain', {
            type: 'bar',
            data: {
                labels: f.daily.map(d => A.dayName(d.date, { weekday: 'short' })),
                datasets: [{ label: 'Rainfall (mm)', data: f.daily.map(d => d.precipitationSumMm), backgroundColor: '#5b8def', borderRadius: 6 }]
            },
            options: { plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, title: { display: true, text: 'mm' } }, x: { grid: { display: false } } } }
        });
    }

    function renderDays(f) {
        $('day-strip').innerHTML = f.daily.map((d, i) => `
            <div class="day ${i === 0 ? 'today' : ''}">
                <div class="day-name">${i === 0 ? 'Today' : A.esc(A.dayName(d.date, { weekday: 'short' }))}</div>
                <div class="day-date">${A.esc(A.dayName(d.date, { day: 'numeric', month: 'short' }))}</div>
                <div class="day-icon" title="${A.esc(d.description)}">${A.icon(d.icon)}</div>
                <div><span class="day-hi">${A.num(d.temperatureMaxC, 0)}°</span> <span class="day-lo">${A.num(d.temperatureMinC, 0)}°</span></div>
                <div class="day-rain">${A.num(d.precipitationProbabilityMaxPercent)}% · ${A.num(d.precipitationSumMm, 1)} mm</div>
            </div>`).join('');
    }

    function humidityLabel(h) {
        if (h == null) return '';
        return h < 30 ? 'Dry' : h < 60 ? 'Comfortable' : h < 80 ? 'Humid' : 'Very humid';
    }
    function pressureLabel(p) {
        if (p == null) return '';
        return p < 1000 ? 'Low' : p <= 1025 ? 'Normal' : 'High';
    }
})();
