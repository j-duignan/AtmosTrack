/* Analytics page: server-computed temperature and rainfall statistics over the Historical Weather API. */
(function () {
    'use strict';
    const A = window.Atmos;
    const $ = id => document.getElementById(id);
    const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };

    let days = Number(localStorage.getItem('atmos.analyticsDays')) || 90;
    let seq = 0;

    document.querySelectorAll('#period-buttons button').forEach(btn => {
        btn.addEventListener('click', () => {
            days = Number(btn.dataset.days);
            localStorage.setItem('atmos.analyticsDays', String(days));
            load(A.current());
        });
    });

    A.onLocation(load);

    async function load(loc) {
        const mine = ++seq;
        A.showStatus('');
        document.querySelectorAll('#period-buttons button').forEach(b => b.classList.toggle('active', Number(b.dataset.days) === days));
        const params = { lat: loc.lat, lon: loc.lon, days };

        const [temp, rain] = await Promise.allSettled([
            A.api('/api/analytics/temperature', params),
            A.api('/api/analytics/rainfall', params)
        ]);
        if (mine !== seq) return;

        const errors = [];
        if (temp.status === 'fulfilled') renderTemperature(temp.value); else errors.push('Temperature: ' + temp.reason.message);
        if (rain.status === 'fulfilled') renderRainfall(rain.value); else errors.push('Rainfall: ' + rain.reason.message);
        if (errors.length) A.showStatus(errors.join(' '));
    }

    const monthLabel = m => new Date(m + '-01T00:00:00Z').toLocaleDateString('en-GB', { timeZone: 'UTC', month: 'short', year: '2-digit' });

    function renderTemperature(t) {
        set('t-mean', A.num(t.meanC, 1));
        set('t-days', t.daysWithData + ' days with data');
        set('t-hilo', t.meanMaxC == null ? '–' : A.num(t.meanMaxC, 1) + ' / ' + A.num(t.meanMinC, 1));
        set('t-warm', t.warmest ? A.num(t.warmest.value, 1) : '–');
        set('t-warm-date', t.warmest ? t.warmest.date : '');
        set('t-cold', t.coldest ? A.num(t.coldest.value, 1) : '–');
        set('t-cold-date', t.coldest ? t.coldest.date : '');
        set('t-trend', t.trendCPer30Days == null ? '–' : (t.trendCPer30Days > 0 ? '+' : '') + A.num(t.trendCPer30Days, 1));
        set('t-trend-foot', t.trendCPer30Days == null ? 'Not enough data' : t.trendCPer30Days > 0.05 ? 'Warming' : t.trendCPer30Days < -0.05 ? 'Cooling' : 'Stable');

        A.chart('chart-a-daily', {
            type: 'line',
            data: {
                labels: t.daily.map(d => A.dayName(d.date, { day: 'numeric', month: 'short' })),
                datasets: [{ label: 'Mean (°C)', data: t.daily.map(d => d.temperatureMeanC), borderColor: '#4cc2ff', backgroundColor: 'rgba(76,194,255,.12)', fill: true, tension: .3, pointRadius: 0 }]
            },
            options: { plugins: { legend: { display: false } }, scales: { x: { ticks: { maxTicksLimit: 10, maxRotation: 0 }, grid: { display: false } }, y: { title: { display: true, text: '°C' } } } }
        });

        A.chart('chart-a-monthly-temp', {
            type: 'line',
            data: {
                labels: t.monthly.map(m => monthLabel(m.month)),
                datasets: [
                    { label: 'Mean high', data: t.monthly.map(m => m.meanMaxC), borderColor: '#ffb454', tension: .3 },
                    { label: 'Mean', data: t.monthly.map(m => m.meanC), borderColor: '#4cc2ff', tension: .3 },
                    { label: 'Mean low', data: t.monthly.map(m => m.meanMinC), borderColor: '#5b8def', tension: .3 }
                ]
            },
            options: { scales: { x: { grid: { display: false } }, y: { title: { display: true, text: '°C' } } } }
        });
    }

    function renderRainfall(r) {
        set('r-total', A.num(r.totalMm, 1));
        set('r-mean', A.num(r.meanDailyMm, 1) + ' mm per day on average');
        set('r-days', A.num(r.rainyDays));
        set('r-days-foot', r.daysWithData ? Math.round(100 * r.rainyDays / r.daysWithData) + '% of days' : '');
        set('r-wet', r.wettest ? A.num(r.wettest.value, 1) : '–');
        set('r-wet-date', r.wettest ? r.wettest.date : 'No rain recorded');
        set('r-dry', A.num(r.longestDrySpellDays));

        A.chart('chart-a-monthly-rain', {
            data: {
                labels: r.monthly.map(m => monthLabel(m.month)),
                datasets: [
                    { type: 'bar', label: 'Rainfall (mm)', data: r.monthly.map(m => m.totalMm), backgroundColor: '#5b8def', borderRadius: 6, yAxisID: 'y' },
                    { type: 'line', label: 'Rainy days', data: r.monthly.map(m => m.rainyDays), borderColor: '#ffb454', tension: .3, yAxisID: 'y1' }
                ]
            },
            options: { scales: { x: { grid: { display: false } }, y: { beginAtZero: true, title: { display: true, text: 'mm' } }, y1: { position: 'right', beginAtZero: true, grid: { drawOnChartArea: false }, title: { display: true, text: 'days' } } } }
        });
    }
})();
