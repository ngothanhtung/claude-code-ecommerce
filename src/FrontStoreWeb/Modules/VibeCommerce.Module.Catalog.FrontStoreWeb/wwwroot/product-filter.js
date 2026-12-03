/*
  Product listing filters (category, brand and search pages). The page renders
  <script type="application/json" id="product-filter-data">{ currentSearchOption, priceSetting: { min, max, currentMin, currentMax } }</script>;
  every change reloads the page with the new query: category/brand checkboxes (#collapse-category,
  #collapse-brand; values joined with "--"), the sort select (.sort-by select) and the price range slider
  (#priceSlider, noUiSlider; labels #minPrice and #maxPrice).
*/
(() => {
    'use strict';

    const data = document.getElementById('product-filter-data');
    if (!data) { return; }
    const { currentSearchOption: search, priceSetting: price } = JSON.parse(data.textContent);

    function reload() {
        const query = new URLSearchParams(Object.entries(search).filter(([, value]) => value !== null && value !== undefined && value !== ''));
        const qs = query.toString();
        window.location.href = window.location.pathname + (qs ? `?${qs}` : '');
    }

    function toggleListValue(key, value, checked) {
        const values = (search[key] ? String(search[key]).split('--') : []).filter((v) => v !== value);
        if (checked) { values.push(value); }
        search[key] = values.join('--');
        reload();
    }

    document.addEventListener('change', (e) => {
        const input = e.target;
        if (input.matches('#collapse-brand input[type=checkbox]')) {
            toggleListValue('brand', input.value, input.checked);
        } else if (input.matches('#collapse-category input[type=checkbox]')) {
            toggleListValue('category', input.value, input.checked);
        } else if (input.matches('.sort-by select')) {
            search.sort = input.value;
            reload();
        }
    });

    const slider = document.getElementById('priceSlider');
    if (!slider || !window.noUiSlider || price.min >= price.max) { return; }

    const number = new Intl.NumberFormat(document.documentElement.lang || undefined, { maximumFractionDigits: 0 });
    const labels = [document.getElementById('minPrice'), document.getElementById('maxPrice')];

    window.noUiSlider.create(slider, {
        connect: true,
        start: [price.currentMin, price.currentMax],
        range: { min: price.min, max: price.max },
        step: 1,
        format: { to: (value) => Math.round(value), from: Number }
    });

    slider.noUiSlider.on('update', (values, handle) => {
        if (labels[handle]) { labels[handle].textContent = number.format(values[handle]); }
    });

    slider.noUiSlider.on('change', ([min, max]) => {
        search.minPrice = Number(min) !== price.min ? Number(min) : null;
        search.maxPrice = Number(max) !== price.max ? Number(max) : null;
        reload();
    });
})();
