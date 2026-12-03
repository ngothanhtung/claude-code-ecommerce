/*
  Wish list actions: .add-to-wishlist (form with productId, optional qty), .update-wishlist (form with itemId,
  description, qty) and .remove-from-wishlist (form with itemId). Results are shown in the shop dialog.
*/
(() => {
    'use strict';

    const field = (form, name) => form.querySelector(`[name="${name}"]`)?.value ?? null;

    async function show(request) {
        try {
            vibeUi.showModal('shopModal', await request);
        } catch {
            vibeUi.showError();
        }
    }

    document.addEventListener('click', async (e) => {
        const add = e.target.closest('.add-to-wishlist');
        const update = e.target.closest('.update-wishlist');
        const remove = e.target.closest('.remove-from-wishlist');
        if (!add && !update && !remove) { return; }
        e.preventDefault();
        const form = (add ?? update ?? remove).closest('form');

        if (add) {
            await show(vibeUi.postJson('/wishlist/add-item', {
                productId: Number(field(form, 'productId')),
                quantity: Number(field(form, 'qty')) || 1
            }));
        } else if (update) {
            await show(vibeUi.postJson('/wishlist/update-item', {
                itemId: Number(field(form, 'itemId')),
                description: field(form, 'description'),
                quantity: Number(field(form, 'qty')) || 1
            }, 'PATCH'));
        } else {
            const response = await vibeUi.request(`/wishlist/remove-item?id=${encodeURIComponent(field(form, 'itemId'))}`, { method: 'DELETE' });
            if (response.ok) {
                window.location.href = `${window.vibeBasePath ?? ''}/user/wishlist`;
            } else {
                vibeUi.showError();
            }
        }
    });
})();
