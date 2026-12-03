/*
  Country → state/province → district pickers of the address forms (my addresses, checkout).
  Markup: a container [data-address-form] holding
    select[data-address-country], select[data-address-state], select[data-address-district]
    and the optional field groups [data-address-group="district" | "city" | "zip"] (hidden when the country does
    not use them). The first <option> of each select ("Choose one") is kept when the list is reloaded.
  Dispatches "address:changed" on the container after the pickers are reloaded.
*/
(() => {
    'use strict';

    const url = (path) => (window.vibeBasePath ?? '') + path;

    function reset(select) {
        if (!select) { return; }
        const placeholder = select.options[0]?.value === '' ? select.options[0] : null;
        select.replaceChildren(...(placeholder ? [placeholder] : []));
    }

    const fill = (select, items) => items.forEach(({ id, name }) => select.add(new Option(name, id)));

    function bind(form) {
        const country = form.querySelector('[data-address-country]');
        const state = form.querySelector('[data-address-state]');
        const district = form.querySelector('[data-address-district]');
        const changed = () => form.dispatchEvent(new CustomEvent('address:changed', { bubbles: true }));

        country?.addEventListener('change', async () => {
            reset(state);
            reset(district);
            const zip = form.querySelector('[data-address-group="zip"] input');
            if (zip) { zip.value = ''; }
            if (!country.value) { return; }

            const settings = await vibeUi.getJson(url(`/api/countries/${encodeURIComponent(country.value)}/address-settings`));
            if (state) { fill(state, settings.statesOrProvinces); }
            const visible = { district: settings.isDistrictEnabled, city: settings.isCityEnabled, zip: settings.isZipCodeEnabled };
            for (const [key, show] of Object.entries(visible)) {
                form.querySelectorAll(`[data-address-group="${key}"]`).forEach((group) => { group.hidden = !show; });
            }
            changed();
        });

        if (state && district) {
            state.addEventListener('change', async () => {
                reset(district);
                if (state.value) {
                    fill(district, await vibeUi.getJson(url(`/api/states-provinces/${encodeURIComponent(state.value)}/districts`)));
                }
                changed();
            });
        }
    }

    document.querySelectorAll('[data-address-form]').forEach(bind);
})();
