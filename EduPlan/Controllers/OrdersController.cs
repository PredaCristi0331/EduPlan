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

    public OrdersController(
        IOrderService orderService,
        IPaymentService paymentService,
        IMaterialService materialService,
        UserManager<ApplicationUser> userManager)
    {
        _orderService = orderService;
        _paymentService = paymentService;
        _materialService = materialService;
        _userManager = userManager;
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
    [HttpGet]
    public async Task<IActionResult> CheckoutMaterial()
    {
        var materialIds = CartController
            .ReadCartFromSession(HttpContext.Session);

        if (materialIds.Count == 0)
        {
            TempData["ErrorMessage"] =
                "Coșul de cumpărături este gol.";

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
                "Materialele din coș nu mai sunt disponibile.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        return View(new CheckoutViewModel
        {
            Materials = materials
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
            TempData["ErrorMessage"] =
                "Coșul de cumpărături este gol.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        var order = await _orderService
            .CreatePendingOrderAsync(userId, materialIds);

        if (order is null)
        {
            TempData["ErrorMessage"] =
                "Comanda nu a putut fi creată. " +
                "Verifică dacă materialele sunt disponibile " +
                "sau dacă nu au fost deja cumpărate.";

            return RedirectToAction(
                "Index",
                "Cart");
        }

        var payment = await _paymentService
            .CreatePendingPaymentAsync(
                order.Id,
                order.TotalAmount,
                "RON");

        if (payment is null)
        {
            await _orderService.CancelAsync(
                order.Id,
                userId);

            TempData["ErrorMessage"] =
                "Plata nu a putut fi inițializată.";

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
                "Comanda nu poate fi anulată.";
        }
        else
        {
            TempData["SuccessMessage"] =
                "Comanda a fost anulată.";
        }

        return RedirectToAction(nameof(Index));
    }
}