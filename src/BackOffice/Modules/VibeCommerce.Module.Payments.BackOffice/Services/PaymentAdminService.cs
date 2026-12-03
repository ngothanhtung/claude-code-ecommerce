using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Payments.BackOffice.ViewModels;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.Payments.BackOffice.Services;

public interface IPaymentAdminService
{
    Task<IList<OrderPaymentItem>> GetOrderPayments(long orderId);
}

public class PaymentAdminService(IRepository<Payment> paymentRepository, ICurrencyService currencyService) : IPaymentAdminService
{
    private readonly IRepository<Payment> _paymentRepository = paymentRepository;
    private readonly ICurrencyService _currencyService = currencyService;

    public async Task<IList<OrderPaymentItem>> GetOrderPayments(long orderId)
    {
        var payments = await _paymentRepository.Query().Where(x => x.OrderId == orderId).ToListAsync();
        return [.. payments.Select(x => new OrderPaymentItem(
            x.Id,
            x.Amount,
            _currencyService.FormatCurrency(x.Amount),
            x.PaymentFee,
            _currencyService.FormatCurrency(x.PaymentFee),
            x.OrderId,
            x.GatewayTransactionId,
            x.Status.ToString(),
            x.CreatedOn))];
    }
}
