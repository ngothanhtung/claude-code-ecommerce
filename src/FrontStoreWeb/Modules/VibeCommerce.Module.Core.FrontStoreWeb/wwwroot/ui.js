/*
  Storefront UI behaviours shared by every theme. Plain browser APIs (no jQuery); interactive page parts are
  Alpine.js components (vendor/alpine.min.js, registered by page scripts on "alpine:init").

  - Requests:  vibeUi.request(url, { method, json, form, html }) → fetch Response (same-origin cookies,
               X-Requested-With, X-XSRF-Token from the page's antiforgery field). form: a <form>, FormData or a
               plain object (sent url-encoded). vibeUi.getJson(url), vibeUi.postJson(url, data, method?) → parsed body
               (JSON or text), throwing on HTTP errors.
  - Dialogs:   <dialog id="x" class="ui-modal"><div class="ui-modal-content">…</div></dialog>
               vibeUi.showModal('x', html?), vibeUi.hideModal('x'), vibeUi.showError(message?) (shop dialog);
               [data-ui-toggle="modal"][data-ui-target="#x"] opens, [data-ui-dismiss="modal"] closes.
               Fires "ui:modal-shown" on the dialog (bubbles) after it opens.
  - Toasts:    vibeUi.toast(message, 'success' | 'error' | 'info').
  - Collapse:  [data-ui-toggle="collapse"] with data-ui-target or href="#id" toggles .is-open on .ui-collapse.
  - Dropdown:  [data-ui-toggle="dropdown"] toggles the .ui-dropdown-menu inside the same .ui-dropdown.
  - Alerts:    [data-ui-dismiss="alert"] removes the closest .ui-alert.
  - Ratings:   input.ui-rating (value 0-5) becomes stars; read-only when it has the readonly attribute.
  - Gallery:   [data-ui-gallery] holding <a href="full.jpg"><img src="thumb.jpg"></a> items becomes a main image
               with thumbnails; the main image opens full size in a dialog.
  - Cookies:   [data-cookie-consent="<cookie string>"] (cookie banner) stores the consent and hides #cookieConsent.
  - Icons:     vibeUi.icons(root) renders the Lucide icons (data-lucide) of content added after load.
  - Forms:     ASP.NET data-val-* rules are checked in the browser (aspnet-client-validation, when loaded);
               vibeUi.isValid(form) validates a form before an AJAX submit.
  Call vibeUi.enhance(root) after inserting server-rendered HTML (ratings, galleries, icons). Scripts inside
  inserted HTML do not run: wire behaviour with delegated listeners instead.
*/
(() => {
    'use strict';

    const ui = (window.vibeUi ??= {});

    // ---------- Requests ----------
    const antiforgeryToken = () => document.querySelector('input[name="__RequestVerificationToken"]')?.value;

    function requestBody(options, headers) {
        if (options.json !== undefined) {
            headers['Content-Type'] = 'application/json';
            return JSON.stringify(options.json);
        }

        const form = options.form;
        if (!form) { return undefined; }
        if (form instanceof FormData) { return form; }
        if (form instanceof HTMLFormElement) { return new FormData(form); }
        return new URLSearchParams(form); // plain object: url-encoded fields
    }

    ui.request = (url, options = {}) => {
        const headers = {
            'X-Requested-With': 'XMLHttpRequest',
            Accept: options.html ? 'text/html' : 'application/json, text/html;q=0.9'
        };
        const body = requestBody(options, headers);
        const token = antiforgeryToken();
        if (token) { headers['X-XSRF-Token'] = token; }

        return fetch(url, { method: options.method ?? (body ? 'POST' : 'GET'), headers, body, credentials: 'same-origin' });
    };

    async function parse(response) {
        if (!response.ok) {
            throw Object.assign(new Error(`HTTP ${response.status}`), { status: response.status, response });
        }
        return (response.headers.get('Content-Type') ?? '').includes('json') ? response.json() : response.text();
    }

    ui.getJson = async (url) => parse(await ui.request(url));
    ui.postJson = async (url, data, method = 'POST') => parse(await ui.request(url, { method, json: data }));

    /** Posts fields (url-encoded) and returns the JSON answer; on an HTTP error throws an Error carrying the server's text. */
    ui.postForm = async (url, fields) => {
        const response = await ui.request(url, { method: 'POST', form: fields });
        if (!response.ok) {
            throw new Error((await response.text()) || response.statusText);
        }
        return response.json();
    };

    // ---------- Dialogs ----------
    const dialog = (idOrElement) =>
        typeof idOrElement === 'string' ? document.getElementById(idOrElement.replace(/^#/, '')) : idOrElement;

    ui.showModal = (id, html) => {
        const d = dialog(id);
        if (!d) { return; }
        if (html !== undefined) {
            const content = d.querySelector('.ui-modal-content') ?? d;
            content.innerHTML = html;
            ui.enhance(content);
        }
        if (!d.open) { d.showModal(); }
        d.dispatchEvent(new CustomEvent('ui:modal-shown', { bubbles: true }));
    };

    ui.hideModal = (id) => {
        const d = dialog(id);
        if (d?.open) { d.close(); }
    };

    const escapeHtml = (text) => Object.assign(document.createElement('div'), { textContent: text }).innerHTML;

    /** Shows a short error in the shared shop dialog (#shopModal). */
    ui.showError = (message) => ui.showModal('shopModal',
        '<div class="ui-modal-header"><h4 class="ui-modal-title">Oops</h4>' +
        '<button type="button" class="ui-close" data-ui-dismiss="modal" aria-label="Close"><span aria-hidden="true">&times;</span></button></div>' +
        `<div class="ui-modal-body">${escapeHtml(message || 'Something went wrong. Please try again.')}</div>`);

    // ---------- Toasts ----------
    function toastRegion() {
        let region = document.getElementById('ui-toasts');
        if (!region) {
            region = Object.assign(document.createElement('div'), { id: 'ui-toasts', className: 'ui-toasts' });
            region.setAttribute('role', 'status');
            region.setAttribute('aria-live', 'polite');
            document.body.append(region);
        }
        return region;
    }

    ui.toast = (message, type = 'info') => {
        const toast = Object.assign(document.createElement('div'), { className: `ui-toast ui-toast-${type}`, textContent: message });
        toastRegion().append(toast);
        setTimeout(() => {
            toast.classList.add('is-leaving');
            setTimeout(() => toast.remove(), 300);
        }, 4000);
    };

    // ---------- Toggles (collapse, dropdown, dialogs, alerts, cookie banner) ----------
    function targetOf(trigger) {
        const selector = trigger.getAttribute('data-ui-target') ?? trigger.getAttribute('href');
        return selector?.startsWith('#') ? document.querySelector(selector) : null;
    }

    function closeDropdowns(except) {
        for (const menu of document.querySelectorAll('.ui-dropdown-menu.is-open')) {
            if (menu === except) { continue; }
            menu.classList.remove('is-open');
            menu.closest('.ui-dropdown')?.querySelector('[data-ui-toggle="dropdown"]')?.setAttribute('aria-expanded', 'false');
        }
    }

    document.addEventListener('click', (e) => {
        const el = e.target;

        // Click on the dialog backdrop closes it.
        if (el instanceof HTMLDialogElement && el.classList.contains('ui-modal')) {
            const box = el.getBoundingClientRect();
            if (e.clientX < box.left || e.clientX > box.right || e.clientY < box.top || e.clientY > box.bottom) {
                el.close();
            }
            return;
        }

        const consent = el.closest('[data-cookie-consent]');
        if (consent) {
            document.cookie = consent.dataset.cookieConsent;
            const banner = document.getElementById('cookieConsent');
            if (banner) { banner.hidden = true; }
            return;
        }

        const trigger = el.closest('[data-ui-toggle], [data-ui-dismiss]');
        if (!trigger) {
            closeDropdowns(null);
            return;
        }

        const toggle = trigger.getAttribute('data-ui-toggle');
        const dismiss = trigger.getAttribute('data-ui-dismiss');

        if (dismiss === 'modal') {
            e.preventDefault();
            trigger.closest('dialog')?.close();
        } else if (dismiss === 'alert') {
            e.preventDefault();
            trigger.closest('.ui-alert')?.remove();
        } else if (toggle === 'modal') {
            e.preventDefault();
            ui.showModal(targetOf(trigger));
        } else if (toggle === 'collapse') {
            e.preventDefault();
            const panel = targetOf(trigger);
            if (panel) {
                trigger.setAttribute('aria-expanded', String(panel.classList.toggle('is-open')));
            }
        } else if (toggle === 'dropdown') {
            e.preventDefault();
            const menu = trigger.closest('.ui-dropdown')?.querySelector('.ui-dropdown-menu');
            if (menu) {
                closeDropdowns(menu);
                trigger.setAttribute('aria-expanded', String(menu.classList.toggle('is-open')));
            }
        }
    });

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') { closeDropdowns(null); }
    });

    // ---------- Star ratings ----------
    function renderRating(input) {
        if (input.dataset.uiRating === 'ready') { return; }
        input.dataset.uiRating = 'ready';

        const current = () => Math.round(parseFloat(input.value) || 0);
        const readOnly = input.hasAttribute('readonly') || input.hasAttribute('disabled');
        const stars = Object.assign(document.createElement('span'), { className: 'ui-stars' });

        if (readOnly) {
            stars.setAttribute('role', 'img');
            stars.setAttribute('aria-label', `${current()}/5`);
            for (let i = 1; i <= 5; i++) {
                const star = Object.assign(document.createElement('span'), { textContent: '★', className: i <= current() ? 'is-on' : '' });
                star.setAttribute('aria-hidden', 'true');
                stars.append(star);
            }
        } else {
            stars.setAttribute('role', 'radiogroup');
            stars.setAttribute('aria-label', input.getAttribute('aria-label') ?? 'Rating');
            const paint = (n) => stars.querySelectorAll('button').forEach((b, index) => {
                b.classList.toggle('is-on', index < n);
                b.setAttribute('aria-checked', String(index + 1 === n));
            });
            for (let n = 1; n <= 5; n++) {
                const button = Object.assign(document.createElement('button'), { type: 'button', textContent: '★' });
                button.setAttribute('role', 'radio');
                button.setAttribute('aria-label', `${n}/5`);
                button.addEventListener('click', () => {
                    input.value = n;
                    input.dispatchEvent(new Event('change', { bubbles: true }));
                    paint(n);
                });
                button.addEventListener('mouseenter', () => paint(n));
                stars.append(button);
            }
            stars.addEventListener('mouseleave', () => paint(current()));
            paint(current());
        }

        input.after(stars);
    }

    ui.initRatings = (root = document) => root.querySelectorAll('input.ui-rating').forEach(renderRating);

    // ---------- Gallery ----------
    function lightbox() {
        let box = document.getElementById('ui-lightbox');
        if (!box) {
            box = Object.assign(document.createElement('dialog'), { id: 'ui-lightbox', className: 'ui-modal ui-lightbox' });
            box.innerHTML = '<button type="button" class="ui-close" data-ui-dismiss="modal" aria-label="Close"><span aria-hidden="true">&times;</span></button><img alt="" />';
            document.body.append(box);
        }
        return box;
    }

    function renderGallery(root) {
        if (root.dataset.uiGalleryReady) { return; }
        const slides = [...root.querySelectorAll(':scope > a')].map((a) => {
            const img = a.querySelector('img');
            return { full: a.getAttribute('href'), thumb: img?.getAttribute('src') ?? a.getAttribute('href'), alt: img?.alt ?? '' };
        });
        if (!slides.length) { return; }
        root.dataset.uiGalleryReady = 'true';

        const mainImg = document.createElement('img');
        const main = Object.assign(document.createElement('button'), { type: 'button', className: 'ui-gallery-main' });
        main.setAttribute('aria-label', 'Zoom');
        main.append(mainImg);

        const thumbs = Object.assign(document.createElement('div'), { className: 'ui-gallery-thumbs' });
        const select = (index) => {
            mainImg.src = slides[index].full;
            mainImg.alt = slides[index].alt;
            thumbs.querySelectorAll('button').forEach((b, i) => b.setAttribute('aria-current', String(i === index)));
        };

        slides.forEach((slide, index) => {
            const button = Object.assign(document.createElement('button'), { type: 'button', className: 'ui-gallery-thumb' });
            button.setAttribute('aria-label', `${slide.alt} ${index + 1}`);
            button.append(Object.assign(document.createElement('img'), { src: slide.thumb, alt: '' }));
            button.addEventListener('click', () => select(index));
            thumbs.append(button);
        });

        main.addEventListener('click', () => {
            const box = lightbox();
            Object.assign(box.querySelector('img'), { src: mainImg.src, alt: mainImg.alt });
            ui.showModal(box);
        });

        root.replaceChildren(main);
        if (slides.length > 1) { root.append(thumbs); }
        root.classList.add('ui-gallery');
        select(0);
    }

    ui.initGalleries = (root = document) => root.querySelectorAll('[data-ui-gallery]').forEach(renderGallery);

    // ---------- Icons and validation ----------
    ui.icons = (root) => window.lucide?.createIcons?.(root ? { root } : undefined);

    let validator = null;

    ui.isValid = (form) => (validator ? validator.isValid(form, true) : form.reportValidity?.() ?? true);

    function initValidation() {
        if (validator || !window.aspnetValidation) { return; }
        validator = new window.aspnetValidation.ValidationService();
        validator.ValidationInputCssClassName = 'input-validation-error';
        validator.ValidationMessageCssClassName = 'field-validation-error';
        validator.bootstrap({ watch: true });
        ui.validator = validator;
    }

    ui.enhance = (root) => {
        ui.initRatings(root);
        ui.initGalleries(root);
        ui.icons(root);
    };

    function ready() {
        initValidation();
        ui.enhance(document);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', ready);
    } else {
        ready();
    }
})();
