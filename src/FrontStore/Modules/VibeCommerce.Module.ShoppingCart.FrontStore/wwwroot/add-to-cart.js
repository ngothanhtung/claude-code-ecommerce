/*global $, vibeUi */
$(function () {
    /*jshint multistr: true */
    var generalError = ' \
        <div class="ui-modal-header"> \
            <h4 class="ui-modal-title" id="myModalLabel">Oops</h4> \
            <button type="button" class="ui-close" data-ui-dismiss="modal" aria-label="Close"><span aria-hidden="true">&times;</span></button> \
        </div> \
        <div class="ui-modal-body">There are something wrong. Please try again</div>';
   
    $('body').on('click', '.btn-add-cart', function () {
        var quantity,
            $form = $(this).closest("form"),
            productId = $(this).closest("form").find('input[name=productId]').val(),
            $quantityInput = $form.find('.quantity-field');

        quantity = $quantityInput.length === 1 ? $quantityInput.val() : 1;

        $.ajax({
            type: 'POST',
            url: '/cart/add-item',
            data: JSON.stringify({ productId: Number(productId), quantity: Number(quantity) }),
            contentType: "application/json"
        }).done(function (data) {
            if (data.success === false) {
                $('#shopModal').find('.ui-modal-content').html(generalError).find('.ui-modal-body').text(data.errorMessage);
            } else {
                $('#shopModal').find('.ui-modal-content').html(data);
                $('.cart-badge .badge').text($('#shopModal').find('.cart-item-count').text());
            }
            vibeUi.showModal('shopModal');
        }).fail(function () {
            $('#shopModal').find('.ui-modal-content').html(generalError);
            vibeUi.showModal('shopModal');
        });
    });
});
