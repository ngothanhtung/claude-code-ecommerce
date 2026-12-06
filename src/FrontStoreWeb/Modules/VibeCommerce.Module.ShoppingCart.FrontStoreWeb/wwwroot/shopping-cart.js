/*
  Cart page (Alpine component "shoppingCart"): loads /cart/list and changes quantities, removes items, saves the
  recipient of gift card lines and applies a coupon; every change answers with the whole cart.
*/
document.addEventListener('alpine:init', () => {
    'use strict';

    Alpine.data('shoppingCart', () => ({
        cart: { items: [] },
        loaded: false,
        busy: false,
        couponCode: '',
        couponError: '',
        appliedCoupon: '',

        init() {
            this.load(vibeUi.getJson('/cart/list'));
        },

        get hasItems() {
            return this.cart.items?.length > 0;
        },

        async load(request) {
            this.busy = true;
            try {
                const data = await request;
                if (data.error) {
                    vibeUi.toast(data.message, 'error');
                    return;
                }
                this.cart = data;
                document.querySelectorAll('.cart-badge .badge').forEach((badge) => { badge.textContent = data.items.length; });
                this.$nextTick(() => vibeUi.icons(this.$root));
            } catch {
                vibeUi.toast(this.$root.dataset.error, 'error');
            } finally {
                this.loaded = true;
                this.busy = false;
            }
        },

        async changeQuantity(item, delta) {
            const quantity = item.quantity + delta;
            if (quantity < 1) { return; }
            await this.load(vibeUi.postJson('/cart/update-item-quantity', { cartItemId: item.id, quantity }));
            this.reapplyCoupon();
        },

        // Who the gift cards of a gift card line are for.
        async saveGiftCard(item, form) {
            const data = Object.fromEntries(new FormData(form));
            await this.load(vibeUi.postJson(`/cart/items/${item.id}/gift-card`, data));
            this.reapplyCoupon();
        },

        async remove(item) {
            await this.load(vibeUi.postJson('/cart/remove-item', item.id));
            this.reapplyCoupon();
        },

        // The cart does not store the coupon: recompute its discount after the items change.
        async reapplyCoupon() {
            if (!this.appliedCoupon || !this.hasItems) { return; }
            const result = await vibeUi.postJson('/cart/apply-coupon', { couponCode: this.appliedCoupon });
            if (result.succeeded === false) {
                this.couponError = result.errorMessage;
                this.appliedCoupon = '';
                return;
            }
            this.load(Promise.resolve(result));
        },

        async applyCoupon() {
            this.couponError = '';
            const code = this.couponCode.trim();
            if (!code) { return; }
            const result = await vibeUi.postJson('/cart/apply-coupon', { couponCode: code });
            if (result.succeeded === false) {
                this.couponError = result.errorMessage;
                return;
            }
            this.appliedCoupon = code;
            this.load(Promise.resolve(result));
        }
    }));
});
