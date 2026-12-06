using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Pricing.BackOffice.Services;

/// <summary>The reward points program in the back office: its settings and the customers' points.</summary>
public interface IRewardPointsAdminService
{
    RewardPointsSettings GetSettings();

    Task<Result> SaveSettings(RewardPointsSettings settings);

    /// <summary>Balance and a page of the ledger; null when the account does not exist.</summary>
    Task<CustomerRewardPoints> GetCustomer(long customerId, int page, int pageSize);

    /// <summary>Adds or takes off points for a registered customer.</summary>
    Task<Result> Adjust(long customerId, RewardPointsAdjustForm form);
}

public class RewardPointsAdminService(
    IRewardPointsService rewardPoints,
    IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
    IRepository<User> userRepository,
    IBackOfficeContext backOffice,
    IConfiguration configuration) : IRewardPointsAdminService
{
    /// <summary>Order statuses that may award the points: PaymentReceived, Shipped, Complete.</summary>
    private static readonly int[] AwardedStatuses = [30, 60, 70];

    private readonly IRewardPointsService _rewardPoints = rewardPoints;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly IConfiguration _configuration = configuration;

    public RewardPointsSettings GetSettings() => _rewardPoints.Settings;

    public async Task<Result> SaveSettings(RewardPointsSettings settings)
    {
        if (settings == null)
        {
            return Result.Fail("Thiếu dữ liệu cài đặt.");
        }

        if (settings.Enabled && settings.ExchangeRate <= 0)
        {
            return Result.Fail("Nhập giá trị quy đổi của một điểm (lớn hơn 0).");
        }

        if (settings.MaximumRedeemedPercent is < 0 or > 100)
        {
            return Result.Fail("Tỷ lệ tối đa được trả bằng điểm phải từ 0 đến 100%.");
        }

        if (Array.IndexOf(AwardedStatuses, settings.AwardedOrderStatus) < 0)
        {
            return Result.Fail("Trạng thái cộng điểm không hợp lệ.");
        }

        if (settings.ExchangeRate < 0 || settings.MinimumPointsToUse < 0 || settings.MaximumPointsPerOrder < 0
            || settings.PointsForPurchasesAmount < 0 || settings.PointsForPurchasesPoints < 0 || settings.PurchasesPointsValidityDays < 0
            || settings.MinimumOrderTotal < 0 || settings.PointsForRegistration < 0 || settings.RegistrationPointsValidityDays < 0
            || settings.ActivationDelay < 0)
        {
            return Result.Fail("Các giá trị không được âm.");
        }

        if (settings.PageSize is < 1 or > 100)
        {
            return Result.Fail("Số dòng mỗi trang phải từ 1 đến 100.");
        }

        var values = settings.ToAppSettings();
        var existing = await _appSettingRepository.Query().Where(x => x.Id.StartsWith(RewardPointsSettings.Prefix)).ToDictionaryAsync(x => x.Id);
        foreach (var (key, value) in values)
        {
            if (existing.TryGetValue(key, out var row))
            {
                row.Value = value;
            }
            else
            {
                _appSettingRepository.Add(new AppSetting(key) { Module = "Pricing", IsVisibleInCommonSettingPage = false, Value = value });
            }
        }

        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
        return Result.Ok();
    }

    public async Task<CustomerRewardPoints> GetCustomer(long customerId, int page, int pageSize)
    {
        if (!await _userRepository.Query().AnyAsync(x => x.Id == customerId && x.AccountType == AccountType.Customer))
        {
            return null;
        }

        var settings = _rewardPoints.Settings;
        var history = await _rewardPoints.GetHistory(customerId, page, pageSize);
        var balance = await _rewardPoints.GetBalance(customerId);
        return new CustomerRewardPoints(customerId, settings.Enabled, await _rewardPoints.IsRegistered(customerId),
            balance.Balance, settings.ToAmount(balance.Balance), balance.Pending, balance.ExpiringPoints, balance.NextExpiry, history);
    }

    public async Task<Result> Adjust(long customerId, RewardPointsAdjustForm form)
    {
        if (!await _userRepository.Query().AnyAsync(x => x.Id == customerId && x.AccountType == AccountType.Customer))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (form == null || form.Points == 0)
        {
            return Result.Fail("Nhập số điểm cộng (dương) hoặc trừ (âm).");
        }

        if (!await _rewardPoints.IsRegistered(customerId))
        {
            return Result.Fail("Tài khoản khách vãng lai không tích điểm thưởng.");
        }

        var user = await _backOffice.GetUser();
        if (form.Points < 0)
        {
            return await _rewardPoints.Subtract(customerId, -form.Points, form.Message, user?.Id);
        }

        await _rewardPoints.Add(customerId, form.Points, RewardPointsType.Admin, Math.Max(0, form.ValidityDays ?? 0), activateNow: true,
            message: form.Message, createdById: user?.Id);
        return Result.Ok();
    }
}
