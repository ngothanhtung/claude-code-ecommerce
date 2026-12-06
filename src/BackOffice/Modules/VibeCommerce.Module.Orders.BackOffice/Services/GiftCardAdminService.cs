using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>Sales &gt; Gift cards (admins only): list, add/edit, usage history, recipient email, settings.</summary>
public interface IGiftCardAdminService
{
    Task<SmartTableResult<GiftCardGridItem>> GetGrid(SmartTableParam param);

    Task<Result<GiftCardDetail>> Get(long id);

    Task<Result<long>> Create(GiftCardForm form);

    Task<Result> Update(long id, GiftCardForm form);

    /// <summary>Only cards no order has used.</summary>
    Task<Result> Delete(long id);

    Task<string> GenerateCode();

    /// <summary>Emails the recipient the code (activated cards with a recipient email).</summary>
    Task<Result> Notify(long id);

    GiftCardSettings GetSettings();

    Task<Result> SaveSettings(GiftCardSettings settings);
}

public class GiftCardAdminService(
    IRepository<GiftCard> giftCardRepository,
    IRepository<GiftCardUsage> usageRepository,
    IRepository<Order> orderRepository,
    IRepository<OrderItem> orderItemRepository,
    IGiftCardService giftCardService,
    IGiftCardEmailService giftCardEmails,
    IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
    IConfiguration configuration) : IGiftCardAdminService
{
    /// <summary>Order statuses that may activate bought cards (0 = by hand): PaymentReceived, Shipped, Complete.</summary>
    private static readonly int[] ActivationStatuses = [0, 30, 60, 70];

    private readonly IRepository<GiftCard> _giftCardRepository = giftCardRepository;
    private readonly IRepository<GiftCardUsage> _usageRepository = usageRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly IGiftCardService _giftCardService = giftCardService;
    private readonly IGiftCardEmailService _giftCardEmails = giftCardEmails;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IConfiguration _configuration = configuration;

    public Task<SmartTableResult<GiftCardGridItem>> GetGrid(SmartTableParam param)
    {
        var filter = param.ReadFilter<GiftCardGridFilter>();
        var query = _giftCardRepository.Query();
        if (filter.OrderId.HasValue)
        {
            query = query.Where(x => x.PurchasedWithOrderId == filter.OrderId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().TrimStart('#');
            var number = long.TryParse(term, out var n) ? n : -1;
            var code = term.ToUpperInvariant();
            var byText = query.WhereContainsTextInAny(term, x => x.RecipientName, x => x.RecipientEmail, x => x.SenderName, x => x.SenderEmail).Select(x => x.Id);
            query = query.Where(x => x.PurchasedWithOrderId == number || x.Code.Contains(code) || byText.Contains(x.Id));
        }

        if (filter.Statuses.Count > 0)
        {
            var active = filter.Statuses.Contains("active");
            var inactive = filter.Statuses.Contains("inactive");
            var used = filter.Statuses.Contains("used");
            query = query.Where(x => (active && x.IsActivated && x.RemainingAmount > 0) || (inactive && !x.IsActivated) || (used && x.RemainingAmount <= 0));
        }

        if (filter.Types.Count > 0)
        {
            var types = filter.Types.Select(x => (GiftCardType)x).ToList();
            query = query.Where(x => types.Contains(x.Type));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        return Task.FromResult(query.ToSmartTableResult(param, x => new GiftCardGridItem
        {
            Id = x.Id,
            Type = x.Type,
            Code = x.Code,
            Amount = x.Amount,
            RemainingAmount = x.RemainingAmount,
            IsActivated = x.IsActivated,
            RecipientName = x.RecipientName,
            RecipientEmail = x.RecipientEmail,
            IsRecipientNotified = x.IsRecipientNotified,
            PurchasedWithOrderId = x.PurchasedWithOrderId,
            UsageCount = x.Usages.Count(u => u.ReturnedOn == null),
            CreatedOn = x.CreatedOn
        }));
    }

    public async Task<Result<GiftCardDetail>> Get(long id)
    {
        var card = await _giftCardRepository.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (card == null)
        {
            return Result.Fail<GiftCardDetail>(ResultErrors.NotFound);
        }

        var purchase = card.PurchasedWithOrderId == null ? null : await _orderRepository.Query()
            .Where(x => x.Id == card.PurchasedWithOrderId)
            .Select(x => new { Status = x.OrderStatus.ToString(), x.Customer.FullName })
            .FirstOrDefaultAsync();
        var productName = card.PurchasedWithOrderItemId == null ? null : await _orderItemRepository.Query()
            .Where(x => x.Id == card.PurchasedWithOrderItemId).Select(x => x.Product.Name).FirstOrDefaultAsync();
        var usageRows = await _usageRepository.Query()
            .Where(x => x.GiftCardId == id)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.OrderId, x.UsedAmount, x.CreatedOn, x.ReturnedOn })
            .ToListAsync();
        var orderIds = usageRows.Select(x => x.OrderId).Distinct().ToList();
        var orders = await _orderRepository.Query()
            .Where(x => orderIds.Contains(x.Id))
            .Select(x => new { x.Id, Status = x.OrderStatus.ToString(), x.Customer.FullName })
            .ToDictionaryAsync(x => x.Id);
        var usages = usageRows
            .Select(x => new GiftCardUsageItem(x.Id, x.OrderId, orders.GetValueOrDefault(x.OrderId)?.Status, orders.GetValueOrDefault(x.OrderId)?.FullName, x.UsedAmount, x.CreatedOn, x.ReturnedOn))
            .ToList();

        return Result.Ok(new GiftCardDetail(card.Id, card.Type, card.Code, card.Amount, card.RemainingAmount, card.IsActivated,
            card.RecipientName, card.RecipientEmail, card.SenderName, card.SenderEmail, card.Message, card.IsRecipientNotified,
            card.PurchasedWithOrderId, purchase?.Status, purchase?.FullName, productName, card.CreatedOn, card.LatestUpdatedOn, usages));
    }

    public async Task<Result<long>> Create(GiftCardForm form)
    {
        var card = new GiftCard();
        var result = await Apply(card, form, 0);
        if (!result.Success)
        {
            return Result.Fail<long>(result.Error);
        }

        _giftCardRepository.Add(card);
        await _giftCardRepository.SaveChangesAsync();
        return Result.Ok(card.Id);
    }

    public async Task<Result> Update(long id, GiftCardForm form)
    {
        var card = await _giftCardRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (card == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var used = await _usageRepository.Query().Where(x => x.GiftCardId == id && x.ReturnedOn == null).SumAsync(x => x.UsedAmount);
        var result = await Apply(card, form, used);
        if (!result.Success)
        {
            return result;
        }

        try
        {
            await _giftCardRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail("Thẻ vừa được dùng cho một đơn hàng. Hãy tải lại rồi lưu lại.");
        }

        return Result.Ok();
    }

    private async Task<Result> Apply(GiftCard card, GiftCardForm form, decimal used)
    {
        if (form == null)
        {
            return Result.Fail("Thiếu dữ liệu thẻ quà tặng.");
        }

        if (!Enum.IsDefined(form.Type))
        {
            return Result.Fail("Loại thẻ không hợp lệ.");
        }

        if (form.Amount <= 0)
        {
            return Result.Fail("Nhập giá trị ban đầu của thẻ (lớn hơn 0).");
        }

        if (form.Amount < used)
        {
            return Result.Fail("Giá trị ban đầu không được nhỏ hơn số tiền các đơn hàng đã dùng.");
        }

        var info = new GiftCardInfo
        {
            RecipientName = form.RecipientName,
            RecipientEmail = form.RecipientEmail,
            SenderName = form.SenderName,
            SenderEmail = form.SenderEmail,
            Message = form.Message
        }.Normalize() ?? new GiftCardInfo();
        switch (info.Validate())
        {
            case "gift-card-recipient-email-invalid":
                return Result.Fail("Email người nhận không hợp lệ.");
            case "gift-card-sender-email-invalid":
                return Result.Fail("Email người gửi không hợp lệ.");
        }

        var code = GiftCardCodes.Normalize(form.Code);
        if (code != null)
        {
            if (code.Length > 64 || code.Contains(','))
            {
                return Result.Fail("Mã thẻ tối đa 64 ký tự và không chứa dấu phẩy.");
            }

            if (await _giftCardRepository.Query().AnyAsync(x => x.Code == code && x.Id != card.Id))
            {
                return Result.Fail("Mã thẻ này đã được dùng cho thẻ khác.");
            }
        }
        else if (form.IsActivated)
        {
            // An active card needs a code.
            code = await _giftCardService.GenerateCode();
        }

        card.Type = form.Type;
        card.Amount = form.Amount;
        card.RemainingAmount = form.Amount - used;
        card.IsActivated = form.IsActivated;
        card.Code = code;
        card.RecipientName = info.RecipientName;
        card.RecipientEmail = info.RecipientEmail;
        card.SenderName = info.SenderName;
        card.SenderEmail = info.SenderEmail;
        card.Message = info.Message;
        card.LatestUpdatedOn = DateTimeOffset.UtcNow;
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var card = await _giftCardRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (card == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await _usageRepository.Query().AnyAsync(x => x.GiftCardId == id))
        {
            return Result.Fail("Thẻ đã được dùng cho đơn hàng nên không xoá được; hãy tắt kích hoạt thay vì xoá.");
        }

        _giftCardRepository.Remove(card);
        await _giftCardRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public Task<string> GenerateCode() => _giftCardService.GenerateCode();

    public async Task<Result> Notify(long id)
    {
        var card = await _giftCardRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (card == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!card.IsActivated || string.IsNullOrEmpty(card.Code))
        {
            return Result.Fail("Hãy kích hoạt thẻ (có mã) trước khi gửi cho người nhận.");
        }

        if (string.IsNullOrEmpty(card.RecipientEmail))
        {
            return Result.Fail("Thẻ chưa có email người nhận.");
        }

        return await _giftCardEmails.NotifyRecipient(card)
            ? Result.Ok()
            : Result.Fail("Không gửi được email. Kiểm tra cấu hình gửi email rồi thử lại.");
    }

    public GiftCardSettings GetSettings() => _giftCardService.Settings;

    public async Task<Result> SaveSettings(GiftCardSettings settings)
    {
        if (settings == null)
        {
            return Result.Fail("Thiếu dữ liệu cài đặt.");
        }

        if (Array.IndexOf(ActivationStatuses, settings.ActivationOrderStatus) < 0)
        {
            return Result.Fail("Trạng thái kích hoạt thẻ không hợp lệ.");
        }

        var existing = await _appSettingRepository.Query().Where(x => x.Id.StartsWith(GiftCardSettings.Prefix)).ToDictionaryAsync(x => x.Id);
        foreach (var (key, value) in settings.ToAppSettings())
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
}
