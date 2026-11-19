using EduPlan.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduPlan.Models;

public class Order
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    [NotMapped]
    public decimal TotalAmount =>
        OrderItems.Sum(item => item.Price);

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAt { get; set; }

    public int? DiscountId { get; set; }

    public Discount? Discount { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    public decimal DiscountAmount { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public Payment? Payment { get; set; }

    public ICollection<PaymentHistory> PaymentHistory { get; set; } =
        new List<PaymentHistory>();
}