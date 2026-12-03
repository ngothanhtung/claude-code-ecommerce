/*
  "Add to cart": .btn-add-cart inside a form with productId and an optional .quantity-field (clicking it or
  submitting the form). Posts to /cart/add-item, shows the returned summary in the shop dialog and updates the cart
  badges (.cart-badge .badge).
*/
(() => {
    'use strict';

    async function addToCart(form, button) {
        const quantityField = form.querySelector('.quantity-field');
        button.disabled = true;
        try {
            const result = await vibeUi.postJson('/cart/add-item', {
                productId: Number(form.querySelector('input[name=productId]').value),
                quantity: quantityField ? Number(quantityField.value) : 1
            });

            if (typeof result === 'object' && result.success === false) {
                vibeUi.showError(result.error ?? result.errorMessage);
                return;
            }

            vibeUi.showModal('shopModal', result);
            const count = document.querySelector('#shopModal .cart-item-count')?.textContent;
            if (count !== undefined) {
                document.querySelectorAll('.cart-badge .badge').forEach((badge) => { badge.textContent = count; });
            }
        } catch {
            vibeUi.showError();
        } finally {
            button.disabled = false;
        }
    }

    document.addEventListener('click', (e) => {
        const button = e.target.closest('.btn-add-cart');
        if (!button) { return; }
        e.preventDefault();
        addToCart(button.closest('form'), button);
    });

    // Enter in a product form adds to cart instead of reloading the page.
    document.addEventListener('submit', (e) => {
        const button = e.target.querySelector('.btn-add-cart');
        if (!button) { return; }
        e.preventDefault();
        if (!button.disabled) { addToCart(e.target, button); }
    });
})();
