using EduPlan.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduPlan.Models;

public class PaymentHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public int? PaymentId { get; set; }

    public Payment? Payment { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(3)]
    public string Currency { get; set; } = "RON";

    public PaymentStatus Status { get; set; }

    [StringLength(30)]
    public string EventType { get; set; } = "created";

    [StringLength(200)]
    public string? StripeSessionId { get; set; }

    [StringLength(200)]
    public string? StripePaymentIntentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAt { get; set; }
}
