using VibeCommerce.Infrastructure.Modules;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests;

public class ModuleKindTests
{
    [Theory]
    [InlineData(ModuleKind.Core, ModuleKind.FrontStorePosApi, true)]
    [InlineData(ModuleKind.FrontStorePosApi, ModuleKind.FrontStorePosApi, true)]
    [InlineData(ModuleKind.FrontStore, ModuleKind.FrontStorePosApi, false)]
    [InlineData(ModuleKind.BackOffice, ModuleKind.FrontStorePosApi, false)]
    [InlineData(ModuleKind.BackOfficeApi, ModuleKind.FrontStorePosApi, false)]
    [InlineData(ModuleKind.FrontStoreApi, ModuleKind.FrontStorePosApi, false)]
    [InlineData(ModuleKind.Theme, ModuleKind.FrontStorePosApi, false)]
    [InlineData(ModuleKind.FrontStorePosApi, ModuleKind.BackOfficeApi, false)]
    [InlineData(ModuleKind.FrontStorePosApi, ModuleKind.FrontStoreApi, false)]
    [InlineData(ModuleKind.FrontStorePosApi, ModuleKind.FrontStoreWeb, false)]
    [InlineData(ModuleKind.FrontStore, ModuleKind.FrontStoreApi, true)]
    [InlineData(ModuleKind.BackOffice, ModuleKind.BackOfficeApi, true)]
    public void Pos_modules_only_load_in_the_pos_host_and_it_loads_no_shopper_or_admin_logic(ModuleKind module, ModuleKind host, bool expected)
    {
        Assert.Equal(expected, module.CanBeLoadedBy(host));
    }
}
