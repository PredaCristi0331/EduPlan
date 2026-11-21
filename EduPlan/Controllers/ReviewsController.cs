using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IOrderService _orderService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReviewsController(
        ApplicationDbContext context,
        IOrderService orderService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _orderService = orderService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int materialId)
    {
        var material = await _context.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == materialId &&
                item.IsActive);

        if (material is null)
        {
            return NotFound();
        }

        ViewBag.Material = material;

        return View(new Review
        {
            MaterialId = materialId,
            Rating = 5
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Review review)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var material = await _context.Materials
            .FirstOrDefaultAsync(item =>
                item.Id == review.MaterialId &&
                item.IsActive);

        if (material is null)
        {
            return NotFound();
        }

        var ownsMaterial = await _orderService
            .UserOwnsMaterialAsync(
                userId,
                review.MaterialId);

        if (!ownsMaterial)
        {
            return Forbid();
        }

        var reviewExists = await _context.Reviews
            .AnyAsync(item =>
                item.UserId == userId &&
                item.MaterialId == review.MaterialId);

        if (reviewExists)
        {
            ModelState.AddModelError(
                string.Empty,
                "You have already added a review for this material.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Material = material;
            return View(review);
        }

        review.UserId = userId;
        review.CreatedAt = DateTime.UtcNow;

        _context.Reviews.Add(review);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "The review has been added.";

        return RedirectToAction(
            "Details",
            "Materials",
            new
            {
                id = review.MaterialId
            });
    }
}