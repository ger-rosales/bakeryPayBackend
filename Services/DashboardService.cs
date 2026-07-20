using BakeryPay.Backend.DTOs.Dashboard;
using BakeryPay.Backend.Interfaces.Repositories;
using BakeryPay.Backend.Interfaces.Services;

namespace BakeryPay.Backend.Services;

public class DashboardService : IDashboardService
{
    private readonly IProviderRepository _providerRepository;
    private readonly IPaymentRepository _paymentRepository;

    public DashboardService(IProviderRepository providerRepository, IPaymentRepository paymentRepository)
    {
        _providerRepository = providerRepository;
        _paymentRepository = paymentRepository;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var providers = await _providerRepository.GetAllAsync(cancellationToken);
        var payments = await _paymentRepository.GetAllAsync(cancellationToken);
        var recentPayments = await _paymentRepository.GetRecentPaymentsAsync(5, cancellationToken);

        return new DashboardSummaryDto
        {
            TotalProviders = providers.Count,
            TotalPayments = payments.Count,
            TotalAmountPaid = payments.Sum(x => x.Amount),
            PendingNotifications = providers.SelectMany(x => x.Notifications).Count(x => !x.IsRead),
            RecentPayments = recentPayments
                .Select(x => new RecentPaymentDto
                {
                    PaymentId = x.Id,
                    ProviderName = x.Provider?.BusinessName ?? string.Empty,
                    Amount = x.Amount,
                    PaymentDateUtc = x.PaymentDateUtc,
                    ReferenceNumber = x.ReferenceNumber
                })
                .ToList()
        };
    }
}
