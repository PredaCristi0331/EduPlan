using EduPlan.Models;

namespace EduPlan.Services.Interfaces;

public interface IPaymentService
{
    Task<Payment?> CreatePendingPaymentAsync(
        int orderId,
        decimal amount,
        string currency = "RON");

    Task<Payment?> GetByOrderIdAsync(
        int orderId);

    Task<string?> CreateCheckoutSessionAsync(
        Order order,
        string customerEmail,
        string successUrl,
        string cancelUrl);

    Task<bool> MarkAsPaidAsync(
        int orderId,
        string? stripeSessionId = null,
        string? stripePaymentIntentId = null);

    Task<bool> MarkAsFailedAsync(
        int orderId);

    Task<bool> RefundAsync(
        int orderId);
}