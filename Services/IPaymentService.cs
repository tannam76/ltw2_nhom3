using CourseManagement.DTOs.Commerce;
using CourseManagement.Models;

namespace CourseManagement.Services;

public interface IPaymentService
{
    string ProviderName { get; }
    bool IsSandboxMode { get; }

    Task<PaymentIntentResultDto> CreatePaymentIntentAsync(
        Order order,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    string ComputeWebhookSignature(string orderCode, string transactionCode, decimal amount, string status);

    bool VerifyWebhookSignature(PaymentWebhookDto webhook);

    Task<OrderDto> ProcessWebhookAsync(
        PaymentWebhookDto webhook,
        string? rawPayload = null,
        CancellationToken cancellationToken = default);
}
