using EduPlan.Models;

namespace EduPlan.ViewModels;

public class CheckoutViewModel
{
    public List<Material> Materials { get; set; } = new();

    public Discount? Discount { get; set; }

    public decimal DiscountAmount =>
        Discount is null
            ? 0m
            : Materials.Sum(material =>
                Math.Round(
                    material.Price * Discount.Percentage / 100m,
                    2,
                    MidpointRounding.AwayFromZero));

    public decimal Total =>
        Materials.Sum(material => material.Price) - DiscountAmount;

    public int NumberOfMaterials =>
        Materials.Count;
}