/*
  Product reviews (product page and review list): the review form (#form-addreview inside #addreview) and the
  reply forms (.form-add-review-reply inside .add-review-reply) post with fetch and are replaced by the server's
  answer; .btn-view-review-replies / .btn-hide-review-replies show or hide a review's replies.
*/
(() => {
    'use strict';

    async function submit(form, target) {
        if (!vibeUi.isValid(form)) { return; }
        const response = await vibeUi.request(form.action, { method: 'POST', form, html: true });
        if (!response.ok) {
            vibeUi.showError();
            return;
        }
        target.innerHTML = await response.text();
        vibeUi.enhance(target);
    }

    document.addEventListener('submit', (e) => {
        const form = e.target;
        if (form.id === 'form-addreview') {
            e.preventDefault();
            submit(form, document.getElementById('addreview'));
        } else if (form.classList.contains('form-add-review-reply')) {
            e.preventDefault();
            submit(form, form.closest('.add-review-reply') ?? form.parentElement);
        }
    });

    document.addEventListener('click', (e) => {
        const button = e.target.closest('.btn-view-review-replies, .btn-hide-review-replies');
        if (!button) { return; }
        const show = button.classList.contains('btn-view-review-replies');
        const parent = button.parentElement;
        parent.querySelectorAll('.review-replies').forEach((list) => list.classList.toggle('tw:hidden', !show));
        parent.querySelectorAll('.btn-view-review-replies').forEach((b) => b.classList.toggle('tw:hidden', show));
        parent.querySelectorAll('.btn-hide-review-replies').forEach((b) => b.classList.toggle('tw:hidden', !show));
    });
})();
