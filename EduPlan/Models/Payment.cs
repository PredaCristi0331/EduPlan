using EduPlan.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace EduPlan.Models;

public class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    [Required]
    [StringLength(3)]
    public string Currency { get; set; } = "RON";

    [StringLength(200)]
    public string? StripeSessionId { get; set; }

    [StringLength(200)]
    public string? StripePaymentIntentId { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAt { get; set; }

    public ICollection<PaymentHistory> History { get; set; } =
        new List<PaymentHistory>();
}