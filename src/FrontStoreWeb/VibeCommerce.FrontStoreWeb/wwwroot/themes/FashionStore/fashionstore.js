/* Fashion Store theme behaviour. Depends on jQuery (loaded by the layout) and Lucide. */
(function () {
    'use strict';

    function renderIcons() {
        if (window.lucide && typeof window.lucide.createIcons === 'function') {
            window.lucide.createIcons();
        }
    }

    // Mobile category menu toggle.
    function initMenuToggle() {
        var toggle = document.querySelector('[data-fs-menu-toggle]');
        var nav = document.getElementById('fs-nav');
        if (!toggle || !nav) {
            return;
        }

        toggle.addEventListener('click', function () {
            var open = toggle.getAttribute('aria-expanded') === 'true';
            toggle.setAttribute('aria-expanded', String(!open));
            nav.setAttribute('data-open', String(!open));
            nav.classList.toggle('tw:hidden', open);
        });
    }

    // Nudge the cart icon when add-to-cart.js updates the badge count.
    function initCartBadgeFeedback() {
        var badges = document.querySelectorAll('.cart-badge .badge');
        if (!badges.length || !('MutationObserver' in window)) {
            return;
        }

        var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

        badges.forEach(function (badge) {
            var observer = new MutationObserver(function () {
                if (reduceMotion) {
                    return;
                }
                var target = badge.closest('.cart-badge');
                target.classList.remove('animate__animated', 'animate__headShake');
                void target.offsetWidth; // restart the animation
                target.classList.add('animate__animated', 'animate__headShake');
            });
            observer.observe(badge, { childList: true, characterData: true, subtree: true });
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        renderIcons();
        initMenuToggle();
        initCartBadgeFeedback();

        if (window.jQuery) {
            var $ = window.jQuery;

            // Content injected into the shared dialog (add to cart, compare) may contain icons.
            document.addEventListener('ui:modal-shown', renderIcons);

            // product-detail.js only reacts to clicks on `.product-attrs li`; forward keyboard
            // (arrow-key) radio changes so variant switching works without a mouse.
            // The handler is idempotent, so running it again after a mouse click is harmless.
            $(document).on('change', '.product-attrs input[type=radio]', function () {
                $(this).closest('li').trigger('click');
            });
        }
    });
})();
