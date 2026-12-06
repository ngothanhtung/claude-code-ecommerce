using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>Promotions &gt; Affiliates &gt; Commissions and Payouts (admins only); the rules live in <see cref="IAffiliateCommissionService"/>.</summary>
public interface IAffiliateCommissionAdminService
{
    Task<SmartTableResult<AffiliateCommissionGridItem>> GetCommissions(SmartTableParam param);

    /// <summary>A commission with its order lines and the other rows of its order.</summary>
    Task<Result<AffiliateCommissionDetail>> GetCommission(long id);

    Task<SmartTableResult<AffiliatePayoutGridItem>> GetPayouts(SmartTableParam param);

    Task<Result<AffiliatePayoutGridItem>> GetPayout(long id);

    /// <summary>Message of an <see cref="AffiliateErrors"/> code for the back office (or the text itself).</summary>
    string Describe(string error);
}

public class AffiliateCommissionAdminService(
    IRepository<AffiliateCommission> commissionRepository,
    IRepository<AffiliatePayout> payoutRepository,
    IAffiliateCommissionService commissions) : IAffiliateCommissionAdminService
{
    private readonly IRepository<AffiliateCommission> _commissionRepository = commissionRepository;
    private readonly IRepository<AffiliatePayout> _payoutRepository = payoutRepository;
    private readonly IAffiliateCommissionService _commissions = commissions;

    public async Task<SmartTableResult<AffiliateCommissionGridItem>> GetCommissions(SmartTableParam param)
    {
        await _commissions.ApproveDue();
        var filter = param.ReadFilter<AffiliateCommissionGridFilter>();
        var query = _commissionRepository.Query();
        if (!string.IsNullOrWhiteSpace(filter.Search) && long.TryParse(filter.Search.Trim().TrimStart('#'), out var orderId))
        {
            query = query.Where(x => x.OrderId == orderId);
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (AffiliateCommissionStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (filter.AffiliateId is > 0)
        {
            query = query.Where(x => x.AffiliateId == filter.AffiliateId);
        }

        if (filter.PayoutId is > 0)
        {
            query = query.Where(x => x.PayoutId == filter.PayoutId);
        }

        query = query.WhereInDateRange(x => x.Order.CreatedOn, filter.Created);
        return query.ToSmartTableResult(param, ToGridItem);
    }

    private static readonly Expression<Func<AffiliateCommission, AffiliateCommissionGridItem>> ToGridItem = x => new AffiliateCommissionGridItem
    {
        Id = x.Id,
        Kind = (int)x.Kind,
        OrderId = x.OrderId,
        OrderedOn = x.Order.CreatedOn,
        OrderStatus = x.Order.OrderStatus.ToString(),
        AffiliateId = x.AffiliateId,
        AffiliateName = x.Affiliate.Address.ContactName,
        CustomerId = x.CustomerId,
        CustomerName = x.Order.Customer.FullName,
        BaseAmount = x.BaseAmount,
        Rate = x.Rate,
        Amount = x.Amount,
        Status = (int)x.Status,
        EligibleOn = x.EligibleOn,
        ApprovedOn = x.ApprovedOn,
        PayoutId = x.PayoutId,
        IsRejectedByStore = x.IsRejectedByStore,
        IsAmountAdjusted = x.IsAmountAdjusted,
        Note = x.Note
    };

    public async Task<Result<AffiliateCommissionDetail>> GetCommission(long id)
    {
        var commission = await _commissionRepository.Query().Where(x => x.Id == id).Select(ToGridItem).FirstOrDefaultAsync();
        if (commission == null)
        {
            return Result.Fail<AffiliateCommissionDetail>(ResultErrors.NotFound);
        }

        var items = await _commissionRepository.Query().Where(x => x.Id == id).SelectMany(x => x.Items)
            .OrderBy(x => x.Id)
            .Select(x => new AffiliateCommissionLineItem(x.OrderItemId, x.ProductId, x.ProductName, x.Quantity, x.BaseAmount, x.Rate, x.Amount,
                (int)x.RateSource, x.RateSourceName))
            .ToListAsync();
        var related = await _commissionRepository.Query().Where(x => x.OrderId == commission.OrderId && x.Id != id)
            .OrderBy(x => x.Kind).ThenBy(x => x.Id).Select(ToGridItem).ToListAsync();
        return Result.Ok(new AffiliateCommissionDetail { Commission = commission, Items = items, Related = related });
    }

    private static IQueryable<AffiliatePayoutGridItem> Project(IQueryable<AffiliatePayout> query) => query.Select(x => new AffiliatePayoutGridItem
    {
        Id = x.Id,
        AffiliateId = x.AffiliateId,
        AffiliateName = x.Affiliate.Address.ContactName,
        Amount = x.Amount,
        Status = (int)x.Status,
        BankName = x.BankName,
        AccountNumber = x.AccountNumber,
        AccountHolder = x.AccountHolder,
        TransactionReference = x.TransactionReference,
        Note = x.Note,
        CreatedByStore = x.CreatedByStore,
        CommissionCount = x.Commissions.Count,
        CreatedOn = x.CreatedOn,
        PaidOn = x.PaidOn
    });

    public Task<SmartTableResult<AffiliatePayoutGridItem>> GetPayouts(SmartTableParam param)
    {
        var filter = param.ReadFilter<AffiliatePayoutGridFilter>();
        var query = _payoutRepository.Query();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().TrimStart('#');
            var number = long.TryParse(term, out var n) ? n : -1;
            var byName = query.WhereContainsText(x => x.Affiliate.Address.ContactName, term).Select(x => x.Id);
            query = query.Where(x => x.Id == number || byName.Contains(x.Id));
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (AffiliatePayoutStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (filter.AffiliateId is > 0)
        {
            query = query.Where(x => x.AffiliateId == filter.AffiliateId);
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        return Task.FromResult(query.ToSmartTableResult(param, x => new AffiliatePayoutGridItem
        {
            Id = x.Id,
            AffiliateId = x.AffiliateId,
            AffiliateName = x.Affiliate.Address.ContactName,
            Amount = x.Amount,
            Status = (int)x.Status,
            BankName = x.BankName,
            AccountNumber = x.AccountNumber,
            AccountHolder = x.AccountHolder,
            TransactionReference = x.TransactionReference,
            Note = x.Note,
            CreatedByStore = x.CreatedByStore,
            CommissionCount = x.Commissions.Count,
            CreatedOn = x.CreatedOn,
            PaidOn = x.PaidOn
        }));
    }

    public async Task<Result<AffiliatePayoutGridItem>> GetPayout(long id)
    {
        var payout = await Project(_payoutRepository.Query().Where(x => x.Id == id)).FirstOrDefaultAsync();
        return payout == null ? Result.Fail<AffiliatePayoutGridItem>(ResultErrors.NotFound) : Result.Ok(payout);
    }

    public string Describe(string error) => error switch
    {
        AffiliateErrors.NotActive => "Cộng tác viên chưa được duyệt hoặc đã bị từ chối.",
        AffiliateErrors.PayoutInfoRequired => "Cộng tác viên chưa có thông tin nhận tiền (ngân hàng, số tài khoản, chủ tài khoản).",
        AffiliateErrors.PayoutOpen => "Cộng tác viên đang có một yêu cầu chi trả chưa xử lý.",
        AffiliateErrors.NothingToPay => "Cộng tác viên không có hoa hồng đã duyệt nào để chi trả.",
        AffiliateErrors.PayoutBelowMinimum => "Hoa hồng có thể rút chưa đạt mức tối thiểu.",
        _ => error
    };
}
