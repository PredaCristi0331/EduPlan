using EduPlan.Configuration;
using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Models.Enums;
using EduPlan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace EduPlan.Services;

public class PaymentService : IPaymentService
{
    private readonly ApplicationDbContext _context;
    private readonly StripeSettings _stripeSettings;

    public PaymentService(
        ApplicationDbContext context,
        IOptions<StripeSettings> stripeOptions)
    {
        _context = context;
        _stripeSettings = stripeOptions.Value;

        if (string.IsNullOrWhiteSpace(_stripeSettings.SecretKey))
        {
            throw new InvalidOperationException(
                "Cheia Stripe nu este configurată. " +
                "Verifică secțiunea Stripe din appsettings.json.");
        }

        StripeConfiguration.ApiKey =
            _stripeSettings.SecretKey;
    }

    public async Task<Payment?> CreatePendingPaymentAsync(
        int orderId,
        decimal amount,
        string currency = "RON")
    {
        if (amount <= 0)
        {
            return null;
        }

        var order = await _context.Orders
            .Include(item => item.Payment)
            .FirstOrDefaultAsync(item =>
                item.Id == orderId);

        if (order is null)
        {
            return null;
        }

        if (order.Status != OrderStatus.Pending)
        {
            return order.Payment;
        }

        if (order.Payment is not null)
        {
            return order.Payment;
        }

        var payment = new Payment
        {
            OrderId = orderId,
            Amount = amount,
            Currency = currency.ToUpperInvariant(),
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Payments.Add(payment);

        await _context.SaveChangesAsync();

        return payment;
    }

    public async Task<Payment?> GetByOrderIdAsync(
        int orderId)
    {
        return await _context.Payments
            .AsNoTracking()
            .Include(payment => payment.Order)
            .FirstOrDefaultAsync(payment =>
                payment.OrderId == orderId);
    }

    public async Task<string?> CreateCheckoutSessionAsync(
        Order order,
        string customerEmail,
        string successUrl,
        string cancelUrl)
    {
        if (order.Status != OrderStatus.Pending)
        {
            return null;
        }

        if (order.OrderItems is null ||
            order.OrderItems.Count == 0)
        {
            return null;
        }

        var payment = await _context.Payments
            .FirstOrDefaultAsync(item =>
                item.OrderId == order.Id);

        if (payment is null)
        {
            payment = new Payment
            {
                OrderId = order.Id,
                Amount = order.TotalAmount,
                Currency = GetCurrency(),
                Status = PaymentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.Payments.Add(payment);

            await _context.SaveChangesAsync();
        }

        var lineItems = new List<SessionLineItemOptions>();

        foreach (var orderItem in order.OrderItems)
        {
            if (orderItem.Material is null)
            {
                continue;
            }

            var productName = orderItem.Material.Title;

            var productDescription =
                $"{orderItem.Material.Subject} - " +
                $"{orderItem.Material.SchoolLevel} - " +
                $"Clasa {orderItem.Material.ClassName}";

            var lineItem = new SessionLineItemOptions
            {
                Quantity = 1,

                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = GetCurrency().ToLowerInvariant(),

                    UnitAmount = ConvertToSmallestUnit(
                        orderItem.Price),

                    ProductData =
                        new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = productName,
                            Description = productDescription
                        }
                }
            };

            lineItems.Add(lineItem);
        }

        if (lineItems.Count == 0)
        {
            return null;
        }

        var sessionOptions = new SessionCreateOptions
        {
            Mode = "payment",

            SuccessUrl = successUrl,

            CancelUrl = cancelUrl,

            CustomerEmail = string.IsNullOrWhiteSpace(customerEmail)
                ? null
                : customerEmail,

            ClientReferenceId = order.Id.ToString(),

            Metadata = new Dictionary<string, string>
            {
                ["order_id"] = order.Id.ToString()
            },

            LineItems = lineItems
        };

        var sessionService = new SessionService();

        var session = await sessionService.CreateAsync(
            sessionOptions);

        payment.StripeSessionId = session.Id;

        await _context.SaveChangesAsync();

        return session.Url;
    }

    public async Task<bool> MarkAsPaidAsync(
        int orderId,
        string? stripeSessionId = null,
        string? stripePaymentIntentId = null)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(item =>
                    item.OrderId == orderId);

            var order = await _context.Orders
                .FirstOrDefaultAsync(item =>
                    item.Id == orderId);

            if (payment is null || order is null)
            {
                return false;
            }

            if (payment.Status == PaymentStatus.Paid &&
                order.Status == OrderStatus.Paid)
            {
                return true;
            }

            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(stripeSessionId))
            {
                payment.StripeSessionId =
                    stripeSessionId;
            }

            if (!string.IsNullOrWhiteSpace(
                    stripePaymentIntentId))
            {
                payment.StripePaymentIntentId =
                    stripePaymentIntentId;
            }

            order.Status = OrderStatus.Paid;
            order.PaidAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> MarkAsFailedAsync(
        int orderId)
    {
        var payment = await _context.Payments
            .FirstOrDefaultAsync(item =>
                item.OrderId == orderId);

        var order = await _context.Orders
            .FirstOrDefaultAsync(item =>
                item.Id == orderId);

        if (payment is null || order is null)
        {
            return false;
        }

        if (order.Status == OrderStatus.Paid)
        {
            return false;
        }

        payment.Status = PaymentStatus.Failed;
        order.Status = OrderStatus.Failed;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> RefundAsync(
        int orderId)
    {
        var payment = await _context.Payments
            .FirstOrDefaultAsync(item =>
                item.OrderId == orderId);

        var order = await _context.Orders
            .FirstOrDefaultAsync(item =>
                item.Id == orderId);

        if (payment is null ||
            order is null ||
            payment.Status != PaymentStatus.Paid)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(
                payment.StripePaymentIntentId))
        {
            return false;
        }

        var refundOptions = new RefundCreateOptions
        {
            PaymentIntent =
                payment.StripePaymentIntentId
        };

        var refundService = new RefundService();

        var refund = await refundService.CreateAsync(
            refundOptions);

        if (refund.Status != "succeeded" &&
            refund.Status != "pending")
        {
            return false;
        }

        payment.Status = PaymentStatus.Refunded;
        order.Status = OrderStatus.Cancelled;

        await _context.SaveChangesAsync();

        return true;
    }

    private string GetCurrency()
    {
        if (string.IsNullOrWhiteSpace(
                _stripeSettings.Currency))
        {
            return "RON";
        }

        return _stripeSettings.Currency
            .Trim()
            .ToUpperInvariant();
    }

    private static long ConvertToSmallestUnit(
        decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Suma trebuie să fie mai mare decât zero.");
        }

        // Pentru RON, 1 leu = 100 bani.
        return checked(
            (long)Math.Round(
                amount * 100m,
                MidpointRounding.AwayFromZero));
    }
}