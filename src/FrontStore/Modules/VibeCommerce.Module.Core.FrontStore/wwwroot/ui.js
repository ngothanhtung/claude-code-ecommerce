/*
  Storefront UI behaviours shared by every theme (no Bootstrap, no jQuery needed).
  - Dialogs:   <dialog id="x" class="ui-modal"><div class="ui-modal-content">…</div></dialog>
               vibeUi.showModal('x', html?), vibeUi.hideModal('x');
               [data-ui-toggle="modal"][data-ui-target="#x"] opens, [data-ui-dismiss="modal"] closes.
               Fires "ui:modal-shown" on the dialog (bubbles) after it opens.
  - Collapse:  [data-ui-toggle="collapse"] with data-ui-target or href="#id" toggles .is-open on .ui-collapse.
  - Dropdown:  [data-ui-toggle="dropdown"] toggles the .ui-dropdown-menu inside the same .ui-dropdown.
  - Alerts:    [data-ui-dismiss="alert"] removes the closest .ui-alert.
  - Ratings:   input.ui-rating (value 0-5) becomes stars; read-only when it has the readonly attribute.
               Call vibeUi.initRatings(root) after inserting such inputs.
*/
(function () {
    'use strict';

    var ui = window.vibeUi = window.vibeUi || {};

    function dialog(idOrElement) {
        return typeof idOrElement === 'string'
            ? document.getElementById(idOrElement.replace(/^#/, ''))
            : idOrElement;
    }

    ui.showModal = function (id, html) {
        var d = dialog(id);
        if (!d) { return; }
        if (html !== undefined) {
            var content = d.querySelector('.ui-modal-content') || d;
            if (window.jQuery) { window.jQuery(content).html(html); } else { content.innerHTML = html; }
        }
        if (!d.open) { d.showModal(); }
        d.dispatchEvent(new CustomEvent('ui:modal-shown', { bubbles: true }));
    };

    ui.hideModal = function (id) {
        var d = dialog(id);
        if (d && d.open) { d.close(); }
    };

    function targetOf(trigger) {
        var selector = trigger.getAttribute('data-ui-target') || trigger.getAttribute('href');
        return selector && selector.charAt(0) === '#' ? document.querySelector(selector) : null;
    }

    function closeDropdowns(except) {
        document.querySelectorAll('.ui-dropdown-menu.is-open').forEach(function (menu) {
            if (menu !== except) {
                menu.classList.remove('is-open');
                var toggle = menu.closest('.ui-dropdown') && menu.closest('.ui-dropdown').querySelector('[data-ui-toggle="dropdown"]');
                if (toggle) { toggle.setAttribute('aria-expanded', 'false'); }
            }
        });
    }

    document.addEventListener('click', function (e) {
        var el = e.target;

        // Click on the dialog backdrop closes it.
        if (el instanceof HTMLDialogElement && el.classList.contains('ui-modal')) {
            var box = el.getBoundingClientRect();
            if (e.clientX < box.left || e.clientX > box.right || e.clientY < box.top || e.clientY > box.bottom) {
                el.close();
            }
            return;
        }

        var trigger = el.closest('[data-ui-toggle], [data-ui-dismiss]');
        if (!trigger) {
            closeDropdowns(null);
            return;
        }

        var toggle = trigger.getAttribute('data-ui-toggle');
        var dismiss = trigger.getAttribute('data-ui-dismiss');

        if (dismiss === 'modal') {
            e.preventDefault();
            var open = trigger.closest('dialog');
            if (open) { open.close(); }
        } else if (dismiss === 'alert') {
            e.preventDefault();
            var alert = trigger.closest('.ui-alert');
            if (alert) { alert.remove(); }
        } else if (toggle === 'modal') {
            e.preventDefault();
            ui.showModal(targetOf(trigger));
        } else if (toggle === 'collapse') {
            e.preventDefault();
            var panel = targetOf(trigger);
            if (panel) {
                var expanded = panel.classList.toggle('is-open');
                trigger.setAttribute('aria-expanded', String(expanded));
            }
        } else if (toggle === 'dropdown') {
            e.preventDefault();
            var menu = trigger.closest('.ui-dropdown') && trigger.closest('.ui-dropdown').querySelector('.ui-dropdown-menu');
            if (menu) {
                closeDropdowns(menu);
                var isOpen = menu.classList.toggle('is-open');
                trigger.setAttribute('aria-expanded', String(isOpen));
            }
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { closeDropdowns(null); }
    });

    // ---------- Star ratings ----------
    function renderRating(input) {
        if (input.dataset.uiRating === 'ready') { return; }
        input.dataset.uiRating = 'ready';

        var value = Math.round(parseFloat(input.value) || 0);
        var readOnly = input.hasAttribute('readonly') || input.hasAttribute('disabled');
        var stars = document.createElement('span');
        stars.className = 'ui-stars';

        if (readOnly) {
            stars.setAttribute('role', 'img');
            stars.setAttribute('aria-label', value + '/5');
            for (var i = 1; i <= 5; i++) {
                var star = document.createElement('span');
                star.textContent = '★';
                star.setAttribute('aria-hidden', 'true');
                if (i <= value) { star.className = 'is-on'; }
                stars.appendChild(star);
            }
        } else {
            stars.setAttribute('role', 'radiogroup');
            stars.setAttribute('aria-label', input.getAttribute('aria-label') || 'Rating');
            var paint = function (n) {
                stars.querySelectorAll('button').forEach(function (b, index) {
                    b.classList.toggle('is-on', index < n);
                    b.setAttribute('aria-checked', String(index + 1 === n));
                });
            };
            for (var j = 1; j <= 5; j++) {
                (function (n) {
                    var button = document.createElement('button');
                    button.type = 'button';
                    button.textContent = '★';
                    button.setAttribute('role', 'radio');
                    button.setAttribute('aria-label', n + '/5');
                    button.addEventListener('click', function () {
                        input.value = n;
                        input.dispatchEvent(new Event('change', { bubbles: true }));
                        paint(n);
                    });
                    button.addEventListener('mouseenter', function () { paint(n); });
                    stars.appendChild(button);
                })(j);
            }
            stars.addEventListener('mouseleave', function () { paint(Math.round(parseFloat(input.value) || 0)); });
            paint(value);
        }

        input.insertAdjacentElement('afterend', stars);
    }

    ui.initRatings = function (root) {
        (root || document).querySelectorAll('input.ui-rating').forEach(renderRating);
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () { ui.initRatings(); });
    } else {
        ui.initRatings();
    }
})();
