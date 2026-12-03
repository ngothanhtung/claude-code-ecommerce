/* Fashion Store theme behaviour: the mobile category menu and the cart badge nudge. Icons, dialogs and the rest come
   from Core.FrontStoreWeb ui.js. */
(() => {
    'use strict';

    // Mobile category menu toggle.
    function initMenuToggle() {
        const toggle = document.querySelector('[data-fs-menu-toggle]');
        const nav = document.getElementById('fs-nav');
        if (!toggle || !nav) { return; }

        toggle.addEventListener('click', () => {
            const open = toggle.getAttribute('aria-expanded') === 'true';
            toggle.setAttribute('aria-expanded', String(!open));
            nav.dataset.open = String(!open);
            nav.classList.toggle('tw:hidden', open);
        });
    }

    // Nudge the cart icon when the badge count changes (add to cart, cart page).
    function initCartBadgeFeedback() {
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) { return; }

        for (const badge of document.querySelectorAll('.cart-badge .badge')) {
            new MutationObserver(() => {
                const target = badge.closest('.cart-badge');
                target.classList.remove('animate__animated', 'animate__headShake');
                void target.offsetWidth; // restart the animation
                target.classList.add('animate__animated', 'animate__headShake');
            }).observe(badge, { childList: true, characterData: true, subtree: true });
        }
    }

    document.addEventListener('DOMContentLoaded', () => {
        initMenuToggle();
        initCartBadgeFeedback();
    });
})();
