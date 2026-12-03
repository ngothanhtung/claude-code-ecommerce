/*global $, vibeUi */
$(function () {
    $('body').on('click', '.add-to-comparison', function (e) {
        var productId = $(this).closest("form").find('input[name=productId]').val();
        e.preventDefault();

        $.ajax({
            type: 'POST',
            url: '/comparing-product/addto-comparison',
            data: JSON.stringify({ productId: productId }),
            contentType: "application/json"  
        }).done(function (data) {
            $('#shopModal').find('.ui-modal-content').html(data);
            vibeUi.showModal('shopModal');
        }).fail(function () {
            /*jshint multistr: true */
            $('#shopModal').find('.ui-modal-content').html(' \
                <div class="ui-modal-header"> \
                    <button type="button" class="ui-close" data-ui-dismiss="modal" aria-label="Close"><span aria-hidden="true">&times;</span></button> \
                    <h4 class="ui-modal-title" id="myModalLabel">Opps</h4> \
                </div> \
                <div class="ui-modal-body"> \
                    Something went wrong. \
                </div>');
            vibeUi.showModal('shopModal');
        });
    });

    $('body').on('click', '.remove-item-comparison', function (e) {
        var $row = $(this).closest(".comparison-item"),
            productId = $(this).attr("data-product-id"),
            reload = $(this).attr("data-reload");
        e.preventDefault();

        $.ajax({
            type: 'DELETE',
            url: '/comparing-product/remove?id=' + productId,
            contentType: 'application/json; charset=utf-8'
        }).done(function () {
            if (reload) {
                window.location.reload();
            } else {
                $row.remove();
            }
        });
    });
});
