/*global jQuery, window*/
$(document).ready(function () {
    $('#addreview').on('click', '#btn-addreview', function (e) {
        e.preventDefault();
        var $form = $('#form-addreview');
        if (!$form.valid || $form.valid()) {
            $.post($form.attr('action'), $form.serializeArray())
                .done(function (result) {
                    $('#addreview').html(result);
                    vibeUi.initRatings();
                });
        }
    });

    $('#reviews').on('click', '.btn-submit-review-reply', function (e) {
        e.preventDefault();
        var $form = $(this).closest('.form-add-review-reply');
        var that = this;
        if (!$form.valid || $form.valid()) {
            $.post($form.attr('action'), $form.serializeArray())
                .done(function (result) {
                    $(that).closest('.add-review-reply').html(result);
                });
        }
    });

    $('#reviews').on('click', '.btn-view-review-replies', function (e) {
        var $parent = $(this).parent();
        $(this).addClass('tw:hidden');
        $parent.find('.review-replies').removeClass('tw:hidden');
        $parent.find('.btn-hide-review-replies').removeClass('tw:hidden');
    });

    $('#reviews').on('click', '.btn-hide-review-replies', function (e) {
        var $parent = $(this).parent();
        $(this).addClass('tw:hidden');
        $parent.find('.review-replies').addClass('tw:hidden');
        $parent.find('.btn-view-review-replies').removeClass('tw:hidden');
    });

    $('#reviews').on('click', '.btn-add-review-reply', function (e) {
        $('.add-review-reply').addClass('tw:hidden');
        $(this).parent().find('.add-review-reply').removeClass('tw:hidden');
    });
});
