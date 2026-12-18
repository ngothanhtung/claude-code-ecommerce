using System.Collections.Generic;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// Error codes of the cash register services (<c>Result.Error</c>). The POS API answers them as 422 ProblemDetails with
/// <c>code</c> (the desktop app translates by code); the back office shows <see cref="Describe"/>.
/// </summary>
public static class PosErrors
{
    public const string RegisterNameRequired = "pos-register-name-required";
    public const string RegisterCodeInvalid = "pos-register-code-invalid";
    public const string RegisterCodeTaken = "pos-register-code-taken";
    public const string WarehouseInvalid = "pos-warehouse-invalid";
    public const string RegisterShiftOpen = "pos-register-shift-open";
    public const string RegisterInUse = "pos-register-in-use";
    public const string RegisterInactive = "pos-register-inactive";
    public const string PairingCodeInvalid = "pos-pairing-code-invalid";
    public const string DeviceNameRequired = "pos-device-name-required";
    public const string DeviceNotPaired = "device-not-paired";
    public const string PermissionRequired = "pos-permission-required";
    public const string ShiftNotOpen = "pos-shift-not-open";
    public const string ShiftOpenByOther = "pos-shift-open-by-other";
    public const string ShiftClosed = "pos-shift-closed";
    public const string ShiftHasPendingPayments = "pos-shift-has-pending-payments";
    public const string ShiftNoteRequired = "pos-shift-note-required";
    public const string AmountInvalid = "pos-amount-invalid";
    public const string ReasonRequired = "pos-reason-required";
    public const string ProductNotFound = "pos-product-not-found";
    public const string CustomerNameRequired = "pos-customer-name-required";
    public const string CustomerPhoneInvalid = "pos-customer-phone-invalid";
    public const string CustomerEmailInvalid = "pos-customer-email-invalid";
    public const string CustomerEmailTaken = "pos-customer-email-taken";
    public const string CustomerNotFound = "pos-customer-not-found";
    public const string CartEmpty = "pos-cart-empty";
    public const string QuantityInvalid = "pos-quantity-invalid";
    public const string ProductNotSellable = "pos-product-not-sellable";
    public const string SaleIdRequired = "pos-sale-id-required";
    public const string SaleIdConflict = "pos-sale-id-conflict";
    public const string PaymentMethodInvalid = "pos-payment-method-invalid";
    public const string CashInsufficient = "pos-cash-insufficient";
    public const string OutOfStock = "pos-out-of-stock";
    public const string CouponInvalid = "pos-coupon-invalid";
    public const string SaleFailed = "pos-sale-failed";
    public const string OrderNotFound = "pos-order-not-found";
    public const string OrderAlreadyPaid = "pos-order-already-paid";
    public const string OrderNotPendingTransfer = "pos-order-not-pending-transfer";
    public const string TransferReferenceInvalid = "pos-transfer-reference-invalid";
    public const string OrderNotPaid = "pos-order-not-paid";

    private static readonly Dictionary<string, string> Messages = new()
    {
        [RegisterNameRequired] = "Nhập tên máy bán hàng.",
        [RegisterCodeInvalid] = "Mã máy gồm 1–20 chữ cái không dấu, chữ số hoặc dấu gạch ngang.",
        [RegisterCodeTaken] = "Mã máy này đã được dùng cho một máy khác.",
        [WarehouseInvalid] = "Chọn một kho đang hoạt động của cửa hàng (không phải kho của người bán).",
        [RegisterShiftOpen] = "Máy đang có ca mở. Đóng ca trước khi ngừng dùng máy hoặc đổi kho.",
        [RegisterInUse] = "Máy đã có ca hoặc đơn bán nên không xoá được. Hãy ngừng dùng máy.",
        [RegisterInactive] = "Máy bán hàng đã ngừng dùng.",
        [PairingCodeInvalid] = "Mã ghép không hợp lệ, đã dùng hoặc đã hết hạn.",
        [DeviceNameRequired] = "Nhập tên thiết bị.",
        [DeviceNotPaired] = "Thiết bị chưa được ghép hoặc đã bị thu hồi.",
        [PermissionRequired] = "Tài khoản không có quyền bán tại quầy.",
        [ShiftNotOpen] = "Máy chưa có ca mở của thu ngân đang đăng nhập. Mở ca trước khi bán.",
        [ShiftOpenByOther] = "Máy đang có ca mở của một thu ngân khác. Ca đó phải được đóng trước.",
        [ShiftClosed] = "Ca đã đóng.",
        [ShiftHasPendingPayments] = "Ca còn đơn chuyển khoản VietQR đang chờ thanh toán. Xác nhận hoặc huỷ các đơn đó trước khi đóng ca.",
        [ShiftNoteRequired] = "Tiền đếm được lệch với tiền dự kiến. Ghi chú lý do chênh lệch.",
        [AmountInvalid] = "Số tiền không hợp lệ.",
        [ReasonRequired] = "Nhập lý do thu hoặc chi.",
        [ProductNotFound] = "Không tìm thấy sản phẩm bán được với mã này.",
        [CustomerNameRequired] = "Nhập họ tên khách hàng.",
        [CustomerPhoneInvalid] = "Số điện thoại không hợp lệ.",
        [CustomerEmailInvalid] = "Email không hợp lệ.",
        [CustomerEmailTaken] = "Email này đã có tài khoản. Tìm khách theo email đó.",
        [CustomerNotFound] = "Không tìm thấy khách hàng.",
        [CartEmpty] = "Giỏ hàng chưa có sản phẩm.",
        [QuantityInvalid] = "Số lượng không hợp lệ.",
        [ProductNotSellable] = "Giỏ có sản phẩm không còn bán được tại quầy. Bỏ dòng đó rồi tính lại.",
        [SaleIdRequired] = "Thiếu mã lệnh bán của máy.",
        [SaleIdConflict] = "Mã lệnh bán này đã dùng cho một giỏ khác.",
        [PaymentMethodInvalid] = "Phương thức thanh toán không dùng được.",
        [CashInsufficient] = "Tiền khách đưa ít hơn tổng cần trả.",
        [OutOfStock] = "Kho của máy không đủ hàng cho đơn này.",
        [CouponInvalid] = "Mã giảm giá không dùng được. Bỏ mã rồi tính lại.",
        [SaleFailed] = "Không tạo được đơn hàng.",
        [OrderNotFound] = "Không tìm thấy đơn của máy bán hàng này.",
        [OrderAlreadyPaid] = "Đơn đã thanh toán nên không huỷ được ở máy bán hàng.",
        [OrderNotPendingTransfer] = "Đơn không còn chờ thanh toán chuyển khoản.",
        [TransferReferenceInvalid] = "Mã giao dịch dài tối đa 100 ký tự.",
        [OrderNotPaid] = "Đơn chưa thanh toán nên chưa có hoá đơn."
    };

    /// <summary>Message for a code (the code itself when unknown, e.g. an already readable message).</summary>
    public static string Describe(string code) => code != null && Messages.TryGetValue(code, out var message) ? message : code;

    public static bool IsKnown(string code) => code != null && Messages.ContainsKey(code);
}
