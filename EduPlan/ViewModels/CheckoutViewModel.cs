using EduPlan.Models;

namespace EduPlan.ViewModels;

public class CheckoutViewModel
{
    public List<Material> Materials { get; set; } = new();

    public decimal Total =>
        Materials.Sum(material => material.Price);

    public int NumberOfMaterials =>
        Materials.Count;
}