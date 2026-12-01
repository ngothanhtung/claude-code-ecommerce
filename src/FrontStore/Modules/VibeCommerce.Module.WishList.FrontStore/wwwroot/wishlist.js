/*global $, vibeUi */
$(function () {
    $('body').on('click', '.add-to-wishlist', function (e) {
        var $form = $(this).closest("form");
        var productId = $form.find('input[name=productId]').val();
        var quantity = $form.find('input[name=qty]').val();
        e.preventDefault();

        $.ajax({
            type: 'POST',
            url: '/wishlist/add-item',
            data: JSON.stringify({ productId: productId, quantity: quantity }),
            contentType: "application/json"  
        }).done(function (data) {
            $('#shopModal').find('.ui-modal-content').html(data);
            vibeUi.showModal('shopModal');
        }).fail(function () {
            /*jshint multistr: true */
            $('#shopModal').find('.ui-modal-content').html(' \
                <div class="ui-modal-header"> \
                    <button type="button" class="ui-close" data-ui-dismiss="modal" aria-label="Close"><span aria-hidden="true">&times;</span></button> \
                    <h4 class="ui-modal-title" id="myModalLabel">Oops</h4> \
                </div> \
                <div class="ui-modal-body"> \
                    Something went wrong. \
                </div>');
            vibeUi.showModal('shopModal');
        });
    });

    $('body').on('click', '.update-wishlist', function (e) {
        var $form = $(this).closest("form");
        var itemId = $form.find('input[name=itemId]').val();
        var description = $form.find('textarea[name=description]').val();
        var quantity = $form.find('input[name=qty]').val();
        e.preventDefault();

        $.ajax({
            type: 'PATCH',
            url: '/wishlist/update-item',
            data: JSON.stringify({ itemId: itemId, description: description, quantity: quantity }),
            contentType: "application/json"
        }).done(function (data) {
            $('#shopModal').find('.ui-modal-content').html(data);
            vibeUi.showModal('shopModal');
        }).fail(function () {
            /*jshint multistr: true */
            $('#shopModal').find('.ui-modal-content').html(' \
                <div class="ui-modal-header"> \
                    <button type="button" class="ui-close" data-ui-dismiss="modal" aria-label="Close"><span aria-hidden="true">&times;</span></button> \
                    <h4 class="ui-modal-title" id="myModalLabel">Oops</h4> \
                </div> \
                <div class="ui-modal-body"> \
                    Something went wrong. \
                </div>');
            vibeUi.showModal('shopModal');
        });
    });

    $('body').on('click', '.remove-from-wishlist', function (e) {
        var $item = $(this).closest(".item"),
            itemId = $(this).closest("form").find('input[name=itemId]').val(),
            reload = $(this).attr("data-reload");
        e.preventDefault();

        $.ajax({
            type: 'DELETE',
            url: '/wishlist/remove-item?id=' + itemId,
            contentType: 'application/json; charset=utf-8'
        }).done(function () {
            $item.remove();
            window.location.href = (window.vibeBasePath || '') + '/user/wishlist';
        });
    });
});
