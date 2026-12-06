/* Forecast page: hourly charts and tables. */
(function () {
    'use strict';
    const A = window.Atmos;
    const $ = id => document.getElementById(id);
    let requestSeq = 0;

    A.onLocation(async loc => {
        const mine = ++requestSeq;
        A.showStatus('');
        try {
            const f = await A.api('/api/weather/forecast', { lat: loc.lat, lon: loc.lon });
            if (mine !== requestSeq) return;
            render(f);
        } catch (err) {
            if (mine !== requestSeq) return;
            A.showStatus('Forecast: ' + err.message);
        }
    });

    function render(f) {
        const off = f.utcOffsetSeconds;
        const labels = f.hourly.map(h => A.local(h.timeUtc, off, { weekday: 'short', hour: '2-digit', minute: '2-digit' }));

        A.chart('chart-temp', {
            data: {
                labels,
                datasets: [
                    { type: 'line', label: 'Temperature (°C)', data: f.hourly.map(h => h.temperatureC), borderColor: '#ffb454', backgroundColor: 'rgba(255,180,84,.12)', fill: true, tension: .35, pointRadius: 0, yAxisID: 'y' },
                    { type: 'bar', label: 'Precipitation (mm)', data: f.hourly.map(h => h.precipitationMm), backgroundColor: 'rgba(91,141,239,.6)', yAxisID: 'y1' }
                ]
            },
            options: {
                scales: {
                    x: { ticks: { maxTicksLimit: 8, maxRotation: 0 }, grid: { display: false } },
                    y: { title: { display: true, text: '°C' } },
                    y1: { position: 'right', beginAtZero: true, grid: { drawOnChartArea: false }, title: { display: true, text: 'mm' } }
                }
            }
        });

        A.chart('chart-wind', {
            type: 'line',
            data: {
                labels,
                datasets: [
                    { label: 'Wind (km/h)', data: f.hourly.map(h => h.windSpeedKmh), borderColor: '#4cc2ff', tension: .35, pointRadius: 0, yAxisID: 'y' },
                    { label: 'Humidity (%)', data: f.hourly.map(h => h.humidityPercent), borderColor: '#4ade80', borderDash: [5, 4], tension: .35, pointRadius: 0, yAxisID: 'y1' }
                ]
            },
            options: {
                scales: {
                    x: { ticks: { maxTicksLimit: 8, maxRotation: 0 }, grid: { display: false } },
                    y: { beginAtZero: true, title: { display: true, text: 'km/h' } },
                    y1: { position: 'right', min: 0, max: 100, grid: { drawOnChartArea: false }, title: { display: true, text: '%' } }
                }
            }
        });

        $('daily-body').innerHTML = f.daily.map((d, i) => `
            <tr>
                <td>${i === 0 ? 'Today' : A.esc(A.dayName(d.date, { weekday: 'long' }))} <span class="text-muted small">${A.esc(A.dayName(d.date, { day: 'numeric', month: 'short' }))}</span></td>
                <td>${A.icon(d.icon)} ${A.esc(d.description)}</td>
                <td class="text-end">${A.num(d.temperatureMaxC, 1)}°</td>
                <td class="text-end text-muted">${A.num(d.temperatureMinC, 1)}°</td>
                <td class="text-end">${A.num(d.precipitationSumMm, 1)} mm</td>
                <td class="text-end">${A.num(d.precipitationProbabilityMaxPercent)}%</td>
                <td class="text-end">${A.num(d.windSpeedMaxKmh, 0)} km/h</td>
                <td class="text-end">${A.num(d.uvIndexMax, 1)}</td>
            </tr>`).join('');

        $('hourly-body').innerHTML = f.hourly.map(h => `
            <tr>
                <td>${A.esc(A.local(h.timeUtc, off, { weekday: 'short', hour: '2-digit', minute: '2-digit' }))}</td>
                <td>${A.icon(h.icon)} ${A.esc(h.description)}</td>
                <td class="text-end">${A.num(h.temperatureC, 1)}°</td>
                <td class="text-end">${A.num(h.precipitationMm, 1)} mm</td>
                <td class="text-end">${A.num(h.precipitationProbabilityPercent)}%</td>
                <td class="text-end">${A.num(h.windSpeedKmh, 0)} km/h</td>
                <td class="text-end">${A.num(h.humidityPercent)}%</td>
                <td class="text-end">${A.num(h.pressureHpa, 0)} hPa</td>
            </tr>`).join('');

        $('issued-note').textContent = 'Forecast retrieved ' + A.local(f.issuedAtUtc, off, { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }) + ' local time. Daytime/night icons in hourly rows use the daytime set.';
    }
})();
