namespace EduPlan.Tests.ViewModels;

public class CheckoutViewModelTests
{
    [Fact]
    public void Total_ShouldBeCalculatedFromMaterials()
    {
        var model = new CheckoutViewModel
        {
            Materials = new List<Material>
            {
                new()
                {
                    Title = "Material 1",
                    Price = 12.50m
                },
                new()
                {
                    Title = "Material 2",
                    Price = 7.50m
                }
            }
        };

        model.Total.Should().Be(20m);
        model.NumberOfMaterials.Should().Be(2);
    }

    [Fact]
    public void Total_ShouldBeZeroForEmptyCart()
    {
        var model = new CheckoutViewModel();

        model.Total.Should().Be(0m);
        model.NumberOfMaterials.Should().Be(0);
    }
}