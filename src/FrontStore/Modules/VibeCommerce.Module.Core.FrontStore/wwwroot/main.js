/*global jQuery, window*/
$(function () {
    // The language switcher (.lang-selector) uses plain links to each language's URL; nothing to do here.

        $('.product-list .card').matchHeight({
            byRow: true,
            property: 'height',
            target: null,
            remove: false
        });

        vibeUi.initRatings();
});