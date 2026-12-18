using System.Collections.Generic;
using VibeCommerce.Infrastructure.Security;

namespace VibeCommerce.Module.Pos.Security;

/// <summary>
/// Point-of-sale permissions. Declared by this Core module so the back office (role editor, POS admin pages) and the
/// cash register host see the same list.
/// </summary>
public static class PosPermissions
{
    /// <summary>Registers, devices, shifts and their reports (read).</summary>
    public const string View = "pos.view";

    /// <summary>Registers, device pairing and revoking, POS settings, closing someone else's shift.</summary>
    public const string Manage = "pos.manage";

    /// <summary>Sign in at a register, open and close one's own shift, sell.</summary>
    public const string Sell = "pos.sell";
}

public class PosPermissionProvider : IPermissionProvider
{
    public IEnumerable<PermissionDefinition> Permissions { get; } =
    [
        new(PosPermissions.View, "Bán tại quầy", "Xem máy bán hàng, ca bán hàng và báo cáo ca"),
        new(PosPermissions.Manage, "Bán tại quầy", "Thêm, sửa máy bán hàng, ghép / thu hồi thiết bị, cài đặt POS, đóng hộ ca"),
        new(PosPermissions.Sell, "Bán tại quầy", "Đăng nhập máy bán hàng, mở / đóng ca của mình và bán hàng")
    ];
}
