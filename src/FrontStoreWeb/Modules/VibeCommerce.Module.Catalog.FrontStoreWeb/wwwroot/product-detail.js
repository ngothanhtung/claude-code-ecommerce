/*
  Product page: picking option values (.product-attrs radios) shows the matching variation
  (.product-variation[data-variation-name="Red-M"]) and its images ([data-images-variation-name], else
  #main-product-images); quantity buttons (.quantity-button, value "+" or "-") change the form's .quantity-field.
*/
(() => {
    'use strict';

    function show(element, visible) {
        element.hidden = !visible;
        element.classList.remove('tw:hidden');
    }

    function selectVariation(form) {
        const name = [...form.querySelectorAll('.product-attr-options')]
            .map((options) => options.querySelector('input[type=radio]:checked')?.value ?? '')
            .join('-');

        let found = false;
        for (const variation of document.querySelectorAll('.product-variation[data-variation-name]')) {
            const match = variation.dataset.variationName === name;
            found ||= match;
            show(variation, match);
        }
        document.querySelector('.product-variation-notavailable')?.classList.toggle('is-open', !found);

        const variantImages = document.querySelector(`[data-images-variation-name="${CSS.escape(name)}"]`);
        for (const images of document.querySelectorAll('.product-images')) {
            show(images, variantImages ? images === variantImages : images.id === 'main-product-images');
        }
    }

    document.addEventListener('change', (e) => {
        if (e.target.matches('.product-attrs input[type=radio]')) {
            selectVariation(e.target.closest('form'));
        }
    });

    document.addEventListener('click', (e) => {
        const button = e.target.closest('.quantity-button');
        if (!button || button.closest('[x-data]')) { return; } // the cart page (Alpine) handles its own buttons
        const field = button.closest('form').querySelector('.quantity-field');
        const quantity = parseInt(field.value, 10) || 1;
        field.value = button.value === '+' ? quantity + 1 : Math.max(1, quantity - 1);
    });
})();
