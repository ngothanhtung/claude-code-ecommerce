/*
  Checkout delivery step: shows the "new address" forms when chosen and reprices shipping and tax whenever the
  shipping address or method changes (POST /checkout/{id}/update-tax-and-shipping-prices).
*/
(() => {
    'use strict';

    const form = document.getElementById('checkout-delivery-address');
    if (!form) { return; }

    const q = (selector) => form.querySelector(selector);
    const checkedValue = (name) => q(`input[name="${name}"]:checked`)?.value ?? null;
    const setOpen = (element, open) => element?.classList.toggle('is-open', open);
    const enableOrder = (enabled) => form.querySelectorAll('.btn-order').forEach((b) => { b.disabled = !enabled; });

    function toggleAddressForms() {
        setOpen(q('.create-shipping-address'), checkedValue('ShippingAddressId') === '0');
        setOpen(q('.change-billing-address'), !q('input[name=UseShippingAddressAsBillingAddress]')?.checked);
        setOpen(q('.create-billing-address'), checkedValue('BillingAddressId') === '0');
    }

    function setText(id, text) {
        const element = document.getElementById(id);
        if (element && text != null) { element.textContent = text; }
    }

    function renderShippingMethods(container, prices, selected) {
        if (!prices.length) {
            container.textContent = container.dataset.noShipping ?? '';
            enableOrder(false);
            return;
        }

        container.replaceChildren(...prices.map((price) => {
            const label = Object.assign(document.createElement('label'), { className: 'tw:flex tw:items-center tw:gap-2 tw:py-1' });
            const input = Object.assign(document.createElement('input'), { type: 'radio', name: 'ShippingMethod', value: price.name, checked: price.name === selected });
            input.dataset.price = price.priceText;
            label.append(input, Object.assign(document.createElement('strong'), { textContent: `${price.name} (${price.priceText})` }));
            return label;
        }));
        enableOrder(true);
    }

    let latest = 0;
    async function updateShippingInfo() {
        const addressId = checkedValue('ShippingAddressId');
        const state = q('#NewAddressForm_StateOrProvinceId');
        if (addressId === '0' && !state?.value) { return; }

        const request = ++latest;
        const data = await vibeUi.postJson(`/checkout/${q('#checkoutId').value}/update-tax-and-shipping-prices`, {
            existingShippingAddressId: Number(addressId),
            selectedShippingMethodName: checkedValue('ShippingMethod'),
            newShippingAddress: {
                countryId: q('#NewAddressForm_CountryId')?.value,
                stateOrProvinceId: Number(state?.value) || 0,
                districtId: Number(q('#NewAddressForm_DistrictId')?.value) || null,
                zipCode: q('#NewAddressForm_ZipCode')?.value
            }
        });
        if (request !== latest) { return; } // a newer request is on its way

        renderShippingMethods(document.getElementById('shippingMethods'), data.shippingPrices, data.selectedShippingMethodName);
        setText('orderSummaryTax', data.checkoutVm.taxAmountString);
        setText('orderTotal', data.checkoutVm.orderTotalString);
        setText('orderSummaryShipping', data.checkoutVm.shippingAmountString);
        setText('orderSummaryShippingDiscount', `-${data.checkoutVm.shippingDiscountString}`);
        const shippingDiscountRow = document.getElementById('orderSummaryShippingDiscountRow');
        if (shippingDiscountRow) { shippingDiscountRow.hidden = !(data.checkoutVm.shippingDiscount > 0); }
        setText('orderSummaryDiscount', data.checkoutVm.discountString);
        setText('orderSummaryDiscountNames', data.checkoutVm.discountNames ?? '');
        setText('orderSummaryRewardPoints', `-${data.checkoutVm.redeemedRewardPointsAmountString}`);
        const rewardPointsRow = document.getElementById('orderSummaryRewardPointsRow');
        if (rewardPointsRow) { rewardPointsRow.hidden = !(data.checkoutVm.redeemedRewardPoints > 0); }
        setText('orderSummaryGiftCards', `-${data.checkoutVm.giftCardAmountString}`);
        setText('orderSummaryGiftCardCodes', data.checkoutVm.appliedGiftCards.filter((x) => x.amount > 0).map((x) => x.code).join(', '));
        const giftCardsRow = document.getElementById('orderSummaryGiftCardsRow');
        if (giftCardsRow) { giftCardsRow.hidden = !(data.checkoutVm.giftCardAmount > 0); }
    }

    const repricing = new Set(['NewAddressForm_StateOrProvinceId', 'NewAddressForm_DistrictId', 'NewAddressForm_ZipCode']);

    form.addEventListener('change', (e) => {
        const { name, id } = e.target;
        if (['ShippingAddressId', 'UseShippingAddressAsBillingAddress', 'BillingAddressId'].includes(name)) {
            toggleAddressForms();
        }
        if (name === 'ShippingAddressId' || name === 'ShippingMethod' || repricing.has(id)) {
            updateShippingInfo().catch(() => vibeUi.showError());
        }
    });

    toggleAddressForms();
    updateShippingInfo().catch(() => vibeUi.showError());
})();
