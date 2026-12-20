using System;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.Module.Pos.Tests;

/// <summary>Scenarios of "Quản lý máy bán hàng" and the pairing codes of "Ghép thiết bị bằng mã một lần".</summary>
public class PosRegisterServiceTests
{
    private const long StoreWarehouse = 1, ClosedWarehouse = 2, VendorWarehouse = 3, OtherStoreWarehouse = 4, Admin = 10;

    private readonly TestRepository<PosRegister> _registers = new();
    private readonly TestRepository<PosDevice> _devices = new();
    private readonly TestRepository<PosPairingCode> _codes = new();
    private readonly TestRepository<PosShift> _shifts = new();
    private readonly TestRepository<PosSale> _sales = new();
    private readonly TestRepository<Warehouse> _warehouses = new();
    private readonly TestRepository<PosTab> _tabs = new();

    public PosRegisterServiceTests()
    {
        _warehouses.Add(new Warehouse(StoreWarehouse) { Name = "Cửa hàng Quận 1" });
        _warehouses.Add(new Warehouse(ClosedWarehouse) { Name = "Kho cũ", IsActive = false });
        _warehouses.Add(new Warehouse(VendorWarehouse) { Name = "Kho người bán", VendorId = 5 });
        _warehouses.Add(new Warehouse(OtherStoreWarehouse) { Name = "Cửa hàng Quận 3" });
    }

    private PosRegisterService Service() =>
        new(_registers.Object, _devices.Object, _codes.Object, _shifts.Object, _sales.Object, _warehouses.Object, _tabs.Object);

    private async Task<PosRegister> Q1()
    {
        var result = await Service().Create(new PosRegisterInput("Quầy 1", "Q1", StoreWarehouse));
        Assert.True(result.Success, result.Error);
        return result.Value;
    }

    [Fact]
    public async Task Creating_a_register_lists_it_active_without_devices()
    {
        var register = await Q1();

        Assert.Equal("Q1", register.Code);
        Assert.True(register.IsActive);
        Assert.Equal(StoreWarehouse, register.WarehouseId);
        Assert.Single(_registers.Rows);
        Assert.Empty(_devices.Rows);
    }

    [Fact]
    public async Task A_code_is_unique_whatever_its_case()
    {
        await Q1();

        var result = await Service().Create(new PosRegisterInput("Quầy 2", " q1 ", StoreWarehouse));

        Assert.False(result.Success);
        Assert.Equal(PosErrors.RegisterCodeTaken, result.Error);
        Assert.Equal("Mã máy này đã được dùng cho một máy khác.", PosErrors.Describe(result.Error));
    }

    [Theory]
    [InlineData("", "Q1", PosErrors.RegisterNameRequired)]
    [InlineData("Quầy", "", PosErrors.RegisterCodeInvalid)]
    [InlineData("Quầy", "Quầy 1", PosErrors.RegisterCodeInvalid)]
    [InlineData("Quầy", "Q123456789012345678901", PosErrors.RegisterCodeInvalid)]
    public async Task Name_and_code_are_checked(string name, string code, string error)
    {
        var result = await Service().Create(new PosRegisterInput(name, code, StoreWarehouse));

        Assert.Equal(error, result.Error);
    }

    [Theory]
    [InlineData(ClosedWarehouse)]
    [InlineData(VendorWarehouse)]
    [InlineData(999)]
    public async Task The_warehouse_must_be_an_active_store_warehouse(long warehouseId)
    {
        var result = await Service().Create(new PosRegisterInput("Quầy 1", "Q1", warehouseId));

        Assert.Equal(PosErrors.WarehouseInvalid, result.Error);
        Assert.Empty(_registers.Rows);
    }

    [Fact]
    public async Task A_register_with_an_open_shift_cannot_be_deactivated_or_moved()
    {
        var register = await Q1();
        _shifts.Add(new PosShift { RegisterId = register.Id, Status = PosShiftStatus.Open });

        var stop = await Service().Update(register.Id, new PosRegisterInput("Quầy 1", "Q1", StoreWarehouse, IsActive: false));
        var move = await Service().Update(register.Id, new PosRegisterInput("Quầy 1", "Q1", OtherStoreWarehouse));
        var rename = await Service().Update(register.Id, new PosRegisterInput("Quầy chính", "Q1", StoreWarehouse));

        Assert.Equal(PosErrors.RegisterShiftOpen, stop.Error);
        Assert.Equal(PosErrors.RegisterShiftOpen, move.Error);
        Assert.True(rename.Success, rename.Error);
        Assert.True(register.IsActive);
        Assert.Equal("Quầy chính", register.Name);
    }

    [Fact]
    public async Task A_register_without_an_open_shift_can_be_deactivated()
    {
        var register = await Q1();
        _shifts.Add(new PosShift { RegisterId = register.Id, Status = PosShiftStatus.Closed });

        var result = await Service().Update(register.Id, new PosRegisterInput("Quầy 1", "Q1", StoreWarehouse, IsActive: false));

        Assert.True(result.Success, result.Error);
        Assert.False(register.IsActive);
    }

    [Fact]
    public async Task The_template_changes_only_without_an_open_shift_or_open_tabs()
    {
        var register = await Q1();
        var restaurant = new PosRegisterInput("Quầy 1", "Q1", StoreWarehouse, Template: PosRegisterTemplate.Restaurant);
        _shifts.Add(new PosShift { RegisterId = register.Id, Status = PosShiftStatus.Open });

        Assert.Equal(PosErrors.RegisterShiftOpen, (await Service().Update(register.Id, restaurant)).Error);
        Assert.Equal(PosRegisterTemplate.Retail, register.Template);

        _shifts.Rows.Single().Status = PosShiftStatus.Closed;
        Assert.True((await Service().Update(register.Id, restaurant)).Success);
        Assert.Equal(PosRegisterTemplate.Restaurant, register.Template);

        _tabs.Add(new PosTab { RegisterId = register.Id, Status = PosTabStatus.Open });
        var back = await Service().Update(register.Id, new PosRegisterInput("Quầy 1", "Q1", StoreWarehouse));
        var stop = await Service().Update(register.Id, restaurant with { IsActive = false });
        var rename = await Service().Update(register.Id, restaurant with { Name = "Nhà hàng" });

        Assert.Equal(PosErrors.RegisterHasOpenTabs, back.Error);
        Assert.Equal(PosErrors.RegisterHasOpenTabs, stop.Error);
        Assert.True(rename.Success, rename.Error);
        Assert.Equal(PosRegisterTemplate.Restaurant, register.Template);
    }

    [Fact]
    public async Task A_register_with_tabs_cannot_be_deleted()
    {
        var register = await Q1();
        _tabs.Add(new PosTab { RegisterId = register.Id, Status = PosTabStatus.Canceled });

        Assert.Equal(PosErrors.RegisterInUse, (await Service().Delete(register.Id)).Error);
    }

    [Fact]
    public async Task A_register_with_sales_or_shifts_cannot_be_deleted()
    {
        var sold = await Q1();
        _sales.Add(new PosSale { RegisterId = sold.Id, OrderId = 1 });
        var withShift = (await Service().Create(new PosRegisterInput("Quầy 2", "Q2", StoreWarehouse))).Value;
        _shifts.Add(new PosShift { RegisterId = withShift.Id, Status = PosShiftStatus.Closed });

        Assert.Equal(PosErrors.RegisterInUse, (await Service().Delete(sold.Id)).Error);
        Assert.Equal(PosErrors.RegisterInUse, (await Service().Delete(withShift.Id)).Error);
        Assert.Contains("ngừng dùng", PosErrors.Describe(PosErrors.RegisterInUse));
        Assert.Equal(2, _registers.Rows.Count);
    }

    [Fact]
    public async Task An_unused_register_is_deleted_with_its_devices()
    {
        var register = await Q1();
        _devices.Add(new PosDevice { RegisterId = register.Id, Name = "PC-QUAY-1", SecretHash = "x" });

        var result = await Service().Delete(register.Id);

        Assert.True(result.Success, result.Error);
        Assert.Empty(_registers.Rows);
        Assert.Empty(_devices.Rows);
        Assert.Equal(ResultErrors.NotFound, (await Service().Delete(register.Id)).Error);
    }

    [Fact]
    public async Task A_pairing_code_has_8_unambiguous_characters_lasts_10_minutes_and_is_stored_hashed()
    {
        var register = await Q1();

        var issued = (await Service().CreatePairingCode(register.Id, Admin)).Value;

        Assert.Equal(8, issued.Code.Length);
        Assert.All(issued.Code, c => Assert.Contains(c, PosRegisterService.PairingAlphabet));
        Assert.DoesNotContain(issued.Code, c => "0O1IL".Contains(c));
        var row = Assert.Single(_codes.Rows);
        Assert.Equal(PosRegisterService.Hash(issued.Code), row.CodeHash);
        Assert.DoesNotContain(issued.Code, row.CodeHash, StringComparison.OrdinalIgnoreCase);
        Assert.InRange(row.ExpiresOn - row.CreatedOn, TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(10));
        Assert.Equal(Admin, row.CreatedById);
    }

    [Fact]
    public async Task A_new_pairing_code_ends_the_earlier_one()
    {
        var register = await Q1();
        await Service().CreatePairingCode(register.Id, Admin);

        await Service().CreatePairingCode(register.Id, Admin);

        Assert.Equal(2, _codes.Rows.Count);
        Assert.Single(_codes.Rows, x => x.UsedOn == null);
    }

    [Fact]
    public async Task An_inactive_register_gets_no_pairing_code()
    {
        var register = await Q1();
        await Service().Update(register.Id, new PosRegisterInput("Quầy 1", "Q1", StoreWarehouse, IsActive: false));

        var result = await Service().CreatePairingCode(register.Id, Admin);

        Assert.Equal(PosErrors.RegisterInactive, result.Error);
        Assert.Empty(_codes.Rows);
    }

    [Theory]
    [InlineData("abcd-efgh", "ABCDEFGH")]
    [InlineData(" AbCd EfGh ", "ABCDEFGH")]
    public void A_typed_code_ignores_case_spaces_and_dashes(string typed, string expected)
    {
        Assert.Equal(expected, PosRegisterService.NormalizePairingCode(typed));
    }

    [Fact]
    public async Task Revoking_a_device_records_who_and_when_once()
    {
        var register = await Q1();
        var device = _devices.Add(new PosDevice { RegisterId = register.Id, Name = "PC-QUAY-1", SecretHash = "x" });

        Assert.True((await Service().RevokeDevice(device.Id, Admin)).Success);
        var revokedOn = device.RevokedOn;
        Assert.True((await Service().RevokeDevice(device.Id, 11)).Success);

        Assert.True(device.IsRevoked);
        Assert.Equal(revokedOn, device.RevokedOn);
        Assert.Equal(Admin, device.RevokedById);
        Assert.Equal(ResultErrors.NotFound, (await Service().RevokeDevice(12345, Admin)).Error);
    }
}
