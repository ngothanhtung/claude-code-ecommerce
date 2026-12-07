/*
  Shipper portal: shares the phone's position (Alpine component "shipperLocation", the choice is kept on the phone)
  by posting it to /shipper/location at most every 20 s while the page is open, draws the delivery map from
  #shipper-map-data (warehouse, drop-off point, the shipper) and adds the last known position to the step forms.
*/
(() => {
    'use strict';

    const storageKey = 'vibe-shipper-share-location';
    const minInterval = 20000;
    let last = null;

    const remember = (position) => {
        last = { latitude: position.coords.latitude, longitude: position.coords.longitude };
        document.dispatchEvent(new CustomEvent('shipper:position', { detail: last }));
    };

    document.addEventListener('alpine:init', () => {
        window.Alpine.data('shipperLocation', () => ({
            sharing: false,
            error: '',
            text: {},
            watchId: null,
            sentAt: 0,

            init() {
                const source = this.$el.querySelector('[data-location-text]');
                this.text = source ? JSON.parse(source.textContent) : {};
                if (localStorage.getItem(storageKey) === '1') {
                    this.start();
                }
            },

            toggle() {
                if (this.sharing) {
                    this.stop();
                    localStorage.removeItem(storageKey);
                } else {
                    localStorage.setItem(storageKey, '1');
                    this.start();
                }
            },

            start() {
                if (!('geolocation' in navigator)) {
                    this.error = this.text.unsupported;
                    return;
                }

                this.error = '';
                this.sharing = true;
                this.watchId = navigator.geolocation.watchPosition(
                    (position) => this.send(position),
                    (failure) => {
                        this.error = failure.code === failure.PERMISSION_DENIED ? this.text.denied : failure.message;
                        if (failure.code === failure.PERMISSION_DENIED) {
                            this.stop();
                        }
                    },
                    { enableHighAccuracy: true, maximumAge: 10000, timeout: 30000 });
            },

            stop() {
                if (this.watchId != null) {
                    navigator.geolocation.clearWatch(this.watchId);
                }
                this.watchId = null;
                this.sharing = false;
            },

            async send(position) {
                remember(position);
                const now = Date.now();
                if (now - this.sentAt < minInterval) { return; }
                this.sentAt = now;
                try {
                    await window.vibeUi.postJson(this.$el.dataset.locationUrl, last);
                    this.error = '';
                } catch {
                    // Offline for a moment: the next position tries again.
                    this.sentAt = 0;
                }
            }
        }));
    });

    // Step forms carry the last known position (recorded with the step on the map).
    document.addEventListener('submit', (event) => {
        const form = event.target.closest?.('form[data-shipper-step]');
        if (!form || !last) { return; }
        form.elements.latitude.value = last.latitude;
        form.elements.longitude.value = last.longitude;
    });

    // Delivery map.
    const source = document.getElementById('shipper-map-data');
    const element = document.querySelector('[data-shipper-map]');
    if (!source || !element || typeof L === 'undefined') { return; }

    const data = JSON.parse(source.textContent);
    const latLng = (p) => (p ? [p.latitude, p.longitude] : null);
    const dot = (className, label) =>
        L.divIcon({ className: `ship-pin ${className}`, html: `<span title="${label}"></span>`, iconSize: [18, 18], iconAnchor: [9, 9] });

    const map = L.map(element, { scrollWheelZoom: false });
    L.tileLayer(data.tileUrl, { maxZoom: 19, attribution: data.attribution || '' }).addTo(map);

    const points = [];
    const add = (point, icon, label) => {
        const position = latLng(point);
        if (!position) { return null; }
        points.push(position);
        return L.marker(position, { icon, keyboard: false, title: label }).bindTooltip(label).addTo(map);
    };

    add(data.origin, dot('ship-pin-origin', data.labels.origin), data.labels.origin);
    add(data.destination, dot('ship-pin-destination', data.labels.destination), data.labels.destination);
    let me = add(data.courier, dot('ship-pin-courier', data.labels.courier), data.labels.courier);

    if (points.length === 1) {
        map.setView(points[0], 15);
    } else if (points.length > 1) {
        map.fitBounds(L.latLngBounds(points), { padding: [24, 24], maxZoom: 16 });
    }

    document.addEventListener('shipper:position', (event) => {
        const position = latLng(event.detail);
        if (me) {
            me.setLatLng(position);
        } else {
            me = L.marker(position, { icon: dot('ship-pin-courier', data.labels.courier), keyboard: false }).bindTooltip(data.labels.courier).addTo(map);
        }
    });
})();
