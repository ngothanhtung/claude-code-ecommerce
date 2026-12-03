/*
  Questions/comments of an entity (Alpine component "comments"): a page of 10 comments with their replies,
  search by commenter, new comments and replies (signed-in shoppers; 10–300 characters).
  Usage: x-data="comments({ entityId: 1, entityTypeId: 'Product' })".
*/
document.addEventListener('alpine:init', () => {
    'use strict';

    const pageSize = 10;
    const url = (path) => (window.vibeBasePath ?? '') + path;

    Alpine.data('comments', (entity) => ({
        entity,
        items: [],
        total: 0,
        page: 1,
        search: '',
        text: '',
        replyTo: null,
        replyText: '',
        saving: false,

        init() {
            this.load(1);
            this.$watch('search', Alpine.debounce(() => this.load(1), 300));
        },

        get pages() {
            return Math.max(1, Math.ceil(this.total / pageSize));
        },

        valid(text) {
            const length = (text ?? '').trim().length;
            return length >= 10 && length <= 300;
        },

        async load(page) {
            const query = new URLSearchParams({ entityId: this.entity.entityId, entityTypeId: this.entity.entityTypeId, search: this.search, page: page });
            const data = await vibeUi.getJson(url(`/comments?${query}`));
            this.items = data.items;
            this.total = data.totalItems;
            this.page = page;
        },

        async post(text, parentId) {
            this.saving = true;
            try {
                return await vibeUi.postJson(url('/comments'), {
                    entityId: this.entity.entityId,
                    entityTypeId: this.entity.entityTypeId,
                    commentText: text.trim(),
                    parentId: parentId
                });
            } finally {
                this.saving = false;
            }
        },

        async addComment() {
            if (!this.valid(this.text)) { return; }
            await this.post(this.text, null);
            this.text = '';
            this.load(1);
        },

        openReply(item) {
            this.replyTo = this.replyTo === item.id ? null : item.id;
            this.replyText = '';
        },

        async addReply(item) {
            if (!this.valid(this.replyText)) { return; }
            const reply = await this.post(this.replyText, item.id);
            (item.replies ??= []).push(reply);
            this.replyText = '';
            this.replyTo = null;
        }
    }));
});
