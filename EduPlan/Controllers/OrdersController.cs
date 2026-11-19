using EduPlan.Models;
using EduPlan.Services.Interfaces;
using EduPlan.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EduPlan.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IPaymentService _paymentService;
    private readonly IMaterialService _materialService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<OrdersController> _logger;
    private readonly IDiscountService _discountService;

    public OrdersController(
        IOrderService orderService,
        IPaymentService paymentService,
        IMaterialService materialService,
        UserManager<ApplicationUser> userManager,
        ILogger<OrdersController> logger,
        IDiscountService discountService)
    {
        _orderService = orderService;
        _paymentService = paymentService;
        _materialService = materialService;
        _userManager = userManager;
        _logger = logger;
        _discountService = discountService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var orders = await _orderService
            .GetUserOrdersAsync(userId);

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var order = await _orderService
            .GetUserOrderByIdAsync(id, userId);

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> CheckoutMaterial()
    {
        var materialIds = CartController
            .ReadCartFromSession(HttpContext.Session);

        if (materialIds.Count == 0)
        {
            TempData["ErrorMessage"] =
                "Cart is empty.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        var materials = new List<Material>();

        foreach (var materialId in materialIds)
        {
            var material = await _materialService
                .GetByIdAsync(materialId);

            if (material is not null)
            {
                materials.Add(material);
            }
        }

        if (materials.Count == 0)
        {
            TempData["ErrorMessage"] =
                "The materials in the cart are no longer available.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        var user = await _userManager.GetUserAsync(User);
        var discount = user is null
        ? null
        : await _discountService.GetApplicableAsync(
            user,
            DateTime.UtcNow);

        return View(
            "Checkout",
            new CheckoutViewModel
        {
            Materials = materials,
            Discount = discount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckoutUser()
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var materialIds = CartController
            .ReadCartFromSession(HttpContext.Session);

        if (materialIds.Count == 0)
        {
            _logger.LogWarning(
                "Checkout POST reached with an empty cart for user {UserId}.",
                userId);

            TempData["ErrorMessage"] =
                "Cart is empty.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        Order? order;

        try
        {
            order = await _orderService
                .CreatePendingOrderAsync(userId, materialIds);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Creating pending order failed for user {UserId}.",
                userId);

            TempData["ErrorMessage"] =
                "The order could not be created. " +
                "Please try again.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        if (order is null)
        {
            TempData["ErrorMessage"] =
                "The order could not be created. " +
                "Check if the materials are available " +
                "or if they have already been purchased.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        var payment = await _paymentService
            .CreatePendingPaymentAsync(
                order.Id,
            order.OrderItems.Sum(item => item.Price),
                "RON");

        if (payment is null)
        {
            await _orderService.CancelAsync(
                order.Id,
                userId);

            TempData["ErrorMessage"] =
                "The payment could not be initialized.";

            return RedirectToAction(nameof(Index));
        }

        HttpContext.Session.Remove(
            CartController.CartSessionKey);

        return RedirectToAction(
            "Create",
            "Payment",
            new
            {
                orderId = order.Id
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var cancelled = await _orderService
            .CancelAsync(id, userId);

        if (!cancelled)
        {
            TempData["ErrorMessage"] =
                "The order could not be cancelled.";
        }
        else
        {
            TempData["SuccessMessage"] =
                "The order has been cancelled.";
        }

        return RedirectToAction(nameof(Index));
    }
}