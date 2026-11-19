using System.ComponentModel.DataAnnotations.Schema;

namespace EduPlan.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public int MaterialId { get; set; }

    public Material? Material { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    public decimal OriginalPrice { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    public decimal Price { get; set; }
}