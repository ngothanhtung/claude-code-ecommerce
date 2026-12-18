using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Services;

public class CustomerAdminServiceTests
{
    private static User Account(long id, string userName, string fullName, AccountType type = AccountType.Customer)
    {
        var user = new User
        {
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = userName.EndsWith(".invalid") ? null : userName,
            FullName = fullName,
            AccountType = type
        };
        typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, id);
        return user;
    }

    private static CustomerAdminService CreateService(List<User> users)
    {
        var repository = new Mock<IRepository<User>>();
        repository.Setup(x => x.Query()).Returns(() => users.BuildMock());
        return new CustomerAdminService(repository.Object, null, Mock.Of<IRepository<Affiliate>>());
    }

    private static List<User> Users() =>
    [
        Account(1, WalkInCustomer.UserName, WalkInCustomer.FullName),
        Account(2, "an@example.com", "Nguyễn Văn An"),
        Account(3, "pos-5f1c@pos.invalid", "Khách quầy"),
        Account(4, "staff@example.com", "Nhân viên", AccountType.Staff)
    ];

    [Fact]
    public void The_walk_in_account_is_not_in_the_customer_list()
    {
        var result = CreateService(Users()).GetGrid(new SmartTableParam { Pagination = new Pagination { Number = 20 }, Sort = new Sort() });

        Assert.Equal([2L, 3L], result.Items.Select(x => x.Id).OrderBy(x => x));
    }

    [Fact]
    public async Task The_walk_in_account_is_not_offered_by_the_customer_picker_or_found_by_id()
    {
        var service = CreateService(Users());

        // No search text (text search needs PostgreSQL's unaccent): every customer the picker may offer.
        var found = await service.QuickSearch(new UserSearchOption());

        Assert.Equal([2L, 3L], found.Select(x => x.Id).OrderBy(x => x));
        Assert.Null(await service.Get(1));
    }
}
