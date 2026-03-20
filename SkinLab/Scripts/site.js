$(function () {
    // Flash sale countdown
    function updateCountdown() {
        var el = $('#flashCountdown');
        if (!el.length) return;
        var end = new Date(el.data('end'));
        var now = new Date();
        var diff = end - now;
        if (diff <= 0) {
            el.text('00:00:00');
            return;
        }
        var h = Math.floor(diff / (1000 * 60 * 60));
        var m = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));
        var s = Math.floor((diff % (1000 * 60)) / 1000);
        el.text([h, m, s].map(x => (x < 10 ? '0' + x : x)).join(':'));
    }
    setInterval(updateCountdown, 1000);
    updateCountdown();

    // Add-to-cart demo
    $('.add-cart').click(function () {
        alert('🛒 Đã thêm sản phẩm #' + $(this).data('id'));
    });
});
$(function () {
    // Flash sale countdown (nếu có element)
    function updateCountdownByEl(el) {
        var endIso = el.data('end');
        if (!endIso) return;
        var end = new Date(endIso);
        var now = new Date();
        var diff = end - now;
        if (diff <= 0) {
            el.text('00:00:00');
            return;
        }
        var h = Math.floor(diff / (1000 * 60 * 60));
        var m = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));
        var s = Math.floor((diff % (1000 * 60)) / 1000);
        function pad(n) { return n < 10 ? '0' + n : n; }
        el.text(pad(h) + ':' + pad(m) + ':' + pad(s));
    }
    setInterval(function () {
        $('#flashCountdown').each(function () { updateCountdownByEl($(this)); });
    }, 1000);

    // Add to cart (AJAX)
    $(document).on('click', '.add-cart', function (e) {
        e.preventDefault();
        var id = $(this).data('id');
        var qty = 1;
        // nếu ở product detail có input#qty
        if ($('#qty').length) qty = parseInt($('#qty').val() || 1);

        $.post('/Product/AddToCart', { productId: id, qty: qty }, function (res) {
            if (res && res.success) {
                alert(res.message);
                // cập nhật badge (nếu có)
                $('.cart-badge').text(res.cartCount);
            } else {
                alert(res.message || 'Lỗi khi thêm giỏ');
            }
        });
    });

    // Send review
    $('#btnSendReview').click(function () {
        var id = $(this).data('id');
        var rating = $('#rvRating').val();
        var comment = $('#rvComment').val();
        $.post('/Product/PostReview', { productId: id, rating: rating, comment: comment }, function (res) {
            if (res && res.success) {
                alert(res.message);
                location.reload();
            } else {
                alert(res.message || 'Gửi review thất bại');
            }
        });
    });
});
