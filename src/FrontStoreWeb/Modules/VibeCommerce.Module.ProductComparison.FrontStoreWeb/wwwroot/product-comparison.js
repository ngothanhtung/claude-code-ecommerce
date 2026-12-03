/*
  Product comparison: .add-to-comparison (form with productId) shows the comparison summary in the shop dialog;
  .remove-item-comparison[data-product-id] removes a product (reloads the page when it has data-reload,
  otherwise removes its .comparison-item).
*/
(() => {
    'use strict';

    document.addEventListener('click', async (e) => {
        const add = e.target.closest('.add-to-comparison');
        const remove = e.target.closest('.remove-item-comparison');
        if (!add && !remove) { return; }
        e.preventDefault();

        if (add) {
            try {
                const productId = Number(add.closest('form').querySelector('input[name=productId]').value);
                vibeUi.showModal('shopModal', await vibeUi.postJson('/comparing-product/addto-comparison', { productId }));
            } catch {
                vibeUi.showError();
            }
            return;
        }

        const response = await vibeUi.request(`/comparing-product/remove?id=${encodeURIComponent(remove.dataset.productId)}`, { method: 'DELETE' });
        if (!response.ok) {
            vibeUi.showError();
        } else if (remove.hasAttribute('data-reload')) {
            window.location.reload();
        } else {
            remove.closest('.comparison-item')?.remove();
        }
    });
})();
