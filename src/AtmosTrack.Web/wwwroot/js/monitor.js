/* Monitor page: live conditions and active alerts for every saved location. */
(function () {
    'use strict';
    const A = window.Atmos;
    const $ = id => document.getElementById(id);
    const REFRESH_MS = 5 * 60 * 1000;

    let busy = false;

    refresh();
    setInterval(refresh, REFRESH_MS);

    async function refresh() {
        if (busy) return;
        busy = true;
        try {
            const [locations, alerts] = await Promise.all([
                A.api('/api/locations'),
                A.api('/api/alerts').catch(err => { A.showStatus('Alerts: ' + err.message); return []; })
            ]);
            renderAlerts(alerts);

            // Current conditions for all locations in parallel; one failure must not blank the others.
            const weather = await Promise.allSettled(locations.map(l => A.api('/api/weather/current', { lat: l.latitude, lon: l.longitude })));
            renderCards(locations, weather, alerts);
            $('monitor-updated').textContent = 'Updated ' + new Date().toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
        } catch (err) {
            A.showStatus('Monitor: ' + err.message);
        } finally {
            busy = false;
        }
    }

    function renderAlerts(alerts) {
        const box = $('alerts-list');
        box.replaceChildren();
        if (!alerts.length) {
            const p = document.createElement('div');
            p.className = 'text-muted';
            p.textContent = 'No active alerts for your saved locations.';
            box.append(p);
            return;
        }
        for (const a of alerts) {
            const row = document.createElement('div');
            row.className = 'alert-row sev-' + a.severity.toLowerCase();

            const badge = document.createElement('span');
            badge.className = 'sev-badge';
            badge.textContent = a.severity;

            const body = document.createElement('div');
            const title = document.createElement('div');
            title.className = 'alert-title';
            title.textContent = a.title + ' · ' + a.locationName;
            const msg = document.createElement('div');
            msg.className = 'alert-msg';
            msg.textContent = a.message;
            body.append(title, msg);

            row.append(badge, body);
            box.append(row);
        }
    }

    function renderCards(locations, weather, alerts) {
        const grid = $('monitor-grid');
        grid.replaceChildren();
        if (!locations.length) {
            const p = document.createElement('div');
            p.className = 'text-muted';
            p.textContent = 'No saved locations yet. Search for a place and press ☆ Save.';
            grid.append(p);
            return;
        }

        locations.forEach((loc, i) => {
            const w = weather[i];
            const count = alerts.filter(a => a.locationId === loc.id).length;
            const card = document.createElement('div');
            card.className = 'panel monitor-card';

            const head = document.createElement('div');
            head.className = 'monitor-head';
            const name = document.createElement('div');
            name.className = 'monitor-name';
            name.textContent = loc.name;
            const sub = document.createElement('small');
            sub.textContent = [loc.region, loc.country].filter(Boolean).join(', ');
            name.append(sub);
            head.append(name);
            if (count) {
                const b = document.createElement('span');
                b.className = 'sev-badge sev-warning';
                b.textContent = count + (count === 1 ? ' alert' : ' alerts');
                head.append(b);
            }
            card.append(head);

            if (w.status === 'fulfilled') {
                const c = w.value;
                const main = document.createElement('div');
                main.className = 'monitor-main';
                const ic = document.createElement('span');
                ic.className = 'monitor-icon';
                ic.textContent = A.icon(c.icon);
                const t = document.createElement('span');
                t.className = 'monitor-temp';
                t.textContent = A.num(c.temperatureC, 0) + '°C';
                const d = document.createElement('span');
                d.className = 'monitor-desc';
                d.textContent = c.description;
                main.append(ic, t, d);
                card.append(main);

                const facts = document.createElement('div');
                facts.className = 'monitor-facts';
                facts.textContent = 'Humidity ' + A.num(c.humidityPercent) + '% · Wind ' + A.num(c.windSpeedKmh, 0) + ' km/h ' + A.compass(c.windDirectionDegrees) + ' · ' + A.num(c.pressureHpa, 0) + ' hPa';
                card.append(facts);
            } else {
                const err = document.createElement('div');
                err.className = 'text-muted';
                err.textContent = 'Conditions unavailable: ' + w.reason.message;
                card.append(err);
            }

            const open = document.createElement('button');
            open.type = 'button';
            open.className = 'btn btn-outline-secondary btn-sm mt-2';
            open.textContent = 'Open dashboard';
            open.addEventListener('click', () => {
                A.setLocation({ name: loc.name, country: loc.country, region: loc.region, timezone: loc.timezone, lat: loc.latitude, lon: loc.longitude });
                window.location.href = '/';
            });
            card.append(open);
            grid.append(card);
        });
    }
})();
