using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Services;

public class DiscountService : IDiscountService
{
    private readonly ApplicationDbContext _context;

    public DiscountService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Discount?> GetApplicableAsync(
        ApplicationUser user,
        DateTime utcNow)
    {
        return _context.Discounts
            .AsNoTracking()
            .Where(discount =>
                discount.IsActive &&
                discount.StartsAt <= utcNow &&
                discount.EndsAt >= utcNow &&
                (!discount.StudentTeacherMasterOnly ||
                 user.IsStudentTeacherMaster))
            .OrderByDescending(discount => discount.Percentage)
            .FirstOrDefaultAsync();
    }
}
