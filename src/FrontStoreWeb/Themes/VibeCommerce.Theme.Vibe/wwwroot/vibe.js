/* Vibe theme behaviour: mobile menu drawer, language picker, cart badge, product options and quantity, address forms. Icons, dialogs and the rest come
   from Core.FrontStoreWeb ui.js. */
(() => {
    'use strict';

    // Mobile menu drawer (Next.js mobile-menu.tsx): opened by the menu button, closed by the backdrop, X or Escape.
    function initDrawer() {
        const drawer = document.getElementById('vb-drawer');
        const opener = document.querySelector('[data-vb-drawer-open]');
        if (!drawer || !opener) { return; }

        const setOpen = (open) => {
            drawer.dataset.open = String(open);
            opener.setAttribute('aria-expanded', String(open));
            document.body.style.overflow = open ? 'hidden' : '';
        };

        opener.addEventListener('click', () => setOpen(true));
        drawer.addEventListener('click', (e) => {
            if (e.target.closest('[data-vb-drawer-close]')) { setOpen(false); }
        });
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && drawer.dataset.open === 'true') { setOpen(false); }
        });
    }

    // Language picker: each option's value is that language's URL of the current page.
    function initLanguage() {
        for (const select of document.querySelectorAll('[data-vb-language]')) {
            select.addEventListener('change', () => { window.location.href = select.value; });
        }
    }

    // Cart badge: hidden at 0, "99+" above 99 (add-to-cart.js and the cart page write the plain count).
    function initCartBadge() {
        for (const badge of document.querySelectorAll('.cart-badge .badge')) {
            const sync = () => {
                const count = parseInt(badge.textContent, 10) || 0;
                badge.hidden = count <= 0;
                if (count > 99 && badge.textContent !== '99+') { badge.textContent = '99+'; }
            };
            new MutationObserver(sync).observe(badge, { childList: true, characterData: true, subtree: true });
            sync();
        }
    }

    // Product options: the legend shows the picked value ("Size: M"), like the Next.js product page.
    function initOptionLegends() {
        document.addEventListener('change', (e) => {
            if (!e.target.matches('.product-attrs input[type=radio]')) { return; }
            const label = e.target.closest('fieldset')?.querySelector('[data-vb-option-value]');
            if (label) { label.textContent = e.target.value; }
        });
    }

    // Quantity pill: "−" is disabled at 1 (product-detail.js changes the field on click, before this runs).
    function initQuantity() {
        const sync = (form) => {
            const field = form.querySelector('.quantity-field');
            const minus = form.querySelector('.quantity-button[value="-"]');
            if (field && minus) { minus.disabled = (parseInt(field.value, 10) || 1) <= 1; }
        };
        for (const form of document.querySelectorAll('.add-to-cart form')) { sync(form); }
        document.addEventListener('click', (e) => {
            const form = e.target.closest('.add-to-cart form');
            if (form && e.target.closest('.quantity-button')) { sync(form); }
        });
    }

    // Address forms open with a country already picked (Vietnam): load its provinces and show the fields it uses, as when
    // the shopper picks it (address-form.js listens to the change). Forms coming back with a province keep it.
    function initAddressForms() {
        for (const form of document.querySelectorAll('[data-address-form]')) {
            const country = form.querySelector('[data-address-country]');
            const state = form.querySelector('[data-address-state]');
            if (country?.value && state && state.options.length <= 1) {
                country.dispatchEvent(new Event('change', { bubbles: true }));
            }
        }
    }

    document.addEventListener('DOMContentLoaded', () => {
        initAddressForms();
        initOptionLegends();
        initQuantity();
        initDrawer();
        initLanguage();
        initCartBadge();
    });
})();
