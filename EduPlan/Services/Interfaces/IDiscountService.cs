using EduPlan.Models;

namespace EduPlan.Services.Interfaces;

public interface IDiscountService
{
    Task<Discount?> GetApplicableAsync(
        ApplicationUser user,
        DateTime utcNow);
}
