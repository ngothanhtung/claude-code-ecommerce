/*
  Affiliate page: builds affiliate links from any page of the store and copies them.
  Markup: [data-affiliate-links data-param data-value data-copied] holding input[data-affiliate-home],
  form[data-affiliate-builder] (input[name=url], output input[data-affiliate-result], [data-affiliate-error]) and
  buttons [data-copy-target="#input-id"] (anywhere on the page).
*/
(() => {
    'use strict';

    const root = document.querySelector('[data-affiliate-links]');
    if (!root) { return; }

    const { param, value, copied } = root.dataset;
    const other = param === 'affiliate' ? 'affiliateid' : 'affiliate';
    const base = location.origin + (window.vibeBasePath ?? '') + '/';

    function build(input) {
        let url;
        try {
            url = new URL(input?.trim() || base, base);
        } catch {
            return null;
        }

        if (url.origin !== location.origin) { return null; }
        url.searchParams.delete(other);
        url.searchParams.set(param, value);
        return url.toString();
    }

    const home = root.querySelector('[data-affiliate-home]');
    if (home) { home.value = build(''); }

    const builder = root.querySelector('[data-affiliate-builder]');
    builder?.addEventListener('submit', (event) => {
        event.preventDefault();
        const result = builder.querySelector('[data-affiliate-result]');
        const error = builder.querySelector('[data-affiliate-error]');
        const link = build(builder.elements.url.value);
        error.hidden = link !== null;
        result.closest('[data-affiliate-output]').hidden = link === null;
        if (link) {
            result.value = link;
            result.select();
        }
    });

    // Copy buttons anywhere on the page (links card, short links table).
    document.addEventListener('click', async (event) => {
        const button = event.target.closest('[data-copy-target]');
        if (!button) { return; }
        const input = document.querySelector(button.dataset.copyTarget);
        if (!input?.value) { return; }
        try {
            await navigator.clipboard.writeText(input.value);
        } catch {
            input.select();
            document.execCommand('copy');
        }
        vibeUi.toast(copied, 'success');
    });
})();
