/*
  Order page: a Leaflet map per shipment (shop, delivery address, the driver and the way they went) from
  #shipment-tracking-data. While a driver is on the way the page asks GET user/orders/{id}/shipments every 30 s,
  moves the driver and reloads when a status changes. Markup: [data-shipment-map="{id}"] inside [data-shipment="{id}"].
*/
(() => {
    'use strict';

    const source = document.getElementById('shipment-tracking-data');
    if (!source || typeof L === 'undefined') { return; }

    const data = JSON.parse(source.textContent);
    const maps = new Map();
    const latLng = (p) => (p ? [p.latitude, p.longitude] : null);

    function dot(className, label) {
        return L.divIcon({ className: `ship-pin ${className}`, html: `<span title="${label}"></span>`, iconSize: [18, 18], iconAnchor: [9, 9] });
    }

    function draw(shipment) {
        const element = document.querySelector(`[data-shipment-map="${shipment.id}"]`);
        if (!element) { return; }

        let entry = maps.get(shipment.id);
        if (!entry) {
            const map = L.map(element, { scrollWheelZoom: false, attributionControl: true });
            L.tileLayer(data.tileUrl, { maxZoom: 19, attribution: data.attribution || '' }).addTo(map);
            entry = { map, layers: L.layerGroup().addTo(map), fitted: false };
            maps.set(shipment.id, entry);
        }

        entry.layers.clearLayers();
        const points = [];
        const add = (point, icon, label) => {
            const position = latLng(point);
            if (!position) { return; }
            points.push(position);
            L.marker(position, { icon, keyboard: false, title: label }).bindTooltip(label).addTo(entry.layers);
        };

        const route = (shipment.route || []).map(latLng);
        if (route.length > 1) {
            L.polyline(route, { className: 'ship-route', weight: 4, opacity: 0.8 }).addTo(entry.layers);
            points.push(...route);
        }

        add(shipment.origin, dot('ship-pin-origin', data.labels.origin), data.labels.origin);
        add(shipment.destination, dot('ship-pin-destination', data.labels.destination), data.labels.destination);
        add(shipment.courier, dot('ship-pin-courier', data.labels.courier), data.labels.courier);

        if (!entry.fitted && points.length) {
            if (points.length === 1) {
                entry.map.setView(points[0], 15);
            } else {
                entry.map.fitBounds(L.latLngBounds(points), { padding: [24, 24], maxZoom: 16 });
            }
            entry.fitted = true;
        } else if (shipment.isLive && shipment.courier) {
            entry.map.panTo(latLng(shipment.courier));
        }
    }

    data.shipments.forEach(draw);

    if (!data.shipments.some((x) => x.isLive)) { return; }

    const statuses = new Map(data.shipments.map((x) => [x.id, x.status]));
    async function refresh() {
        if (document.hidden) { return; }
        try {
            const response = await fetch(data.url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            if (!response.ok) { return; }
            const shipments = await response.json();
            if (shipments.some((x) => statuses.has(x.id) && statuses.get(x.id) !== x.status) || shipments.length !== statuses.size) {
                location.reload();
                return;
            }

            shipments.forEach((x) => draw({ ...x, courier: x.courier?.location ?? null }));
        } catch {
            // Offline for a moment: the next round tries again.
        }
    }

    setInterval(refresh, 30000);
})();
