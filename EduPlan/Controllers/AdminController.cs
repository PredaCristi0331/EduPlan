using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Models.Enums;
using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IMaterialService _materialService;
    private readonly IPaymentService _paymentService;
    private readonly IOrderService _orderService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminController(
        ApplicationDbContext context,
        IMaterialService materialService,
        IPaymentService paymentService,
        IOrderService orderService,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _materialService = materialService;
        _paymentService = paymentService;
        _orderService = orderService;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpGet]
    public async Task<IActionResult> Discounts()
    {
        var discounts = await _context.Discounts
            .AsNoTracking()
            .OrderByDescending(discount => discount.StartsAt)
            .ToListAsync();

        return View(discounts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDiscount(
        Discount discount)
    {
        discount.StartsAt = DateTime.SpecifyKind(
            discount.StartsAt,
            DateTimeKind.Utc);
        discount.EndsAt = DateTime.SpecifyKind(
            discount.EndsAt,
            DateTimeKind.Utc);

        if (discount.EndsAt < discount.StartsAt ||
            discount.Percentage <= 0 ||
            discount.Percentage > 100)
        {
            TempData["ErrorMessage"] =
                "Verifică procentul și perioada reducerii.";

            return RedirectToAction(nameof(Discounts));
        }

        _context.Discounts.Add(discount);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Reducerea a fost creată.";

        return RedirectToAction(nameof(Discounts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDiscount(int id)
    {
        var discount = await _context.Discounts
            .FirstOrDefaultAsync(item => item.Id == id);

        if (discount is null)
        {
            return NotFound();
        }

        discount.IsActive = !discount.IsActive;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Discounts));
    }

    // =====================================================
    // DASHBOARD
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        ViewBag.UsersCount = await _userManager.Users.CountAsync();

        ViewBag.ActiveUsersCount = await _userManager.Users
            .CountAsync(user => user.IsActive);

        ViewBag.MaterialsCount = await _context.Materials
            .CountAsync(material => material.IsActive);

        ViewBag.InactiveMaterialsCount = await _context.Materials
            .CountAsync(material => !material.IsActive);

        ViewBag.OrdersCount = await _context.Orders
            .CountAsync();

        ViewBag.PaidOrdersCount = await _context.Orders
            .CountAsync(order => order.Status == OrderStatus.Paid);

        ViewBag.PendingOrdersCount = await _context.Orders
            .CountAsync(order => order.Status == OrderStatus.Pending);

        ViewBag.TotalSales = await _context.OrderItems
            .Where(item => item.Order != null &&
                           item.Order.Status == OrderStatus.Paid)
            .SumAsync(item => (decimal?)item.Price) ?? 0m;

        ViewBag.RecentOrders = await _context.Orders
            .AsNoTracking()
            .Include(order => order.User)
            .OrderByDescending(order => order.CreatedAt)
            .Take(5)
            .ToListAsync();

        ViewBag.RecentMaterials = await _context.Materials
            .AsNoTracking()
            .Include(material => material.Author)
            .OrderByDescending(material => material.CreatedAt)
            .Take(5)
            .ToListAsync();

        return View();
    }

    // =====================================================
    // UTILIZATORI
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync();

        var userRoles = new Dictionary<string, IList<string>>();

        foreach (var user in users)
        {
            userRoles[user.Id] =
                await _userManager.GetRolesAsync(user);
        }

        ViewBag.UserRoles = userRoles;

        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        var currentAdminId = _userManager.GetUserId(User);

        if (user.Id == currentAdminId)
        {
            TempData["ErrorMessage"] =
                "Nu îți poți dezactiva propriul cont.";

            return RedirectToAction(nameof(Users));
        }

        if (user.Role == Role.Admin)
        {
            TempData["ErrorMessage"] =
                "Conturile de administrator nu pot fi dezactivate " +
                "din această secțiune.";

            return RedirectToAction(nameof(Users));
        }

        user.IsActive = !user.IsActive;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                "Statusul utilizatorului nu a putut fi modificat.";

            return RedirectToAction(nameof(Users));
        }

        TempData["SuccessMessage"] = user.IsActive
            ? "Utilizatorul a fost activat."
            : "Utilizatorul a fost dezactivat.";

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(
        string id,
        string role)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        var currentAdminId = _userManager.GetUserId(User);

        if (user.Id == currentAdminId)
        {
            TempData["ErrorMessage"] =
                "Nu îți poți modifica propriul rol.";

            return RedirectToAction(nameof(Users));
        }

        var validRoles = Enum.GetNames<Role>();

        if (!validRoles.Contains(
                role,
                StringComparer.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] =
                "Rolul selectat nu este valid.";

            return RedirectToAction(nameof(Users));
        }

        var normalizedRole = validRoles.First(
            item => item.Equals(
                role,
                StringComparison.OrdinalIgnoreCase));

        if (!await _roleManager.RoleExistsAsync(normalizedRole))
        {
            var createRoleResult = await _roleManager
                .CreateAsync(new IdentityRole(normalizedRole));

            if (!createRoleResult.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Rolul nu a putut fi creat.";

                return RedirectToAction(nameof(Users));
            }
        }

        var currentRoles = await _userManager
            .GetRolesAsync(user);

        if (currentRoles.Count > 0)
        {
            var removeRolesResult = await _userManager
                .RemoveFromRolesAsync(user, currentRoles);

            if (!removeRolesResult.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Rolul actual nu a putut fi eliminat.";

                return RedirectToAction(nameof(Users));
            }
        }

        var addRoleResult = await _userManager
            .AddToRoleAsync(user, normalizedRole);

        if (!addRoleResult.Succeeded)
        {
            TempData["ErrorMessage"] =
                "Noul rol nu a putut fi atribuit.";

            return RedirectToAction(nameof(Users));
        }

        user.Role = Enum.Parse<Role>(normalizedRole);

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            TempData["ErrorMessage"] =
                "Rolul utilizatorului nu a putut fi salvat.";

            return RedirectToAction(nameof(Users));
        }

        TempData["SuccessMessage"] =
            $"Rolul utilizatorului a fost schimbat în {normalizedRole}.";

        return RedirectToAction(nameof(Users));
    }

    // =====================================================
    // MATERIALE
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Materials(
        bool? active)
    {
        var query = _context.Materials
            .AsNoTracking()
            .Include(material => material.Author)
            .AsQueryable();

        if (active.HasValue)
        {
            query = query.Where(material =>
                material.IsActive == active.Value);
        }

        var materials = await query
            .OrderByDescending(material => material.CreatedAt)
            .ToListAsync();

        ViewBag.ActiveFilter = active;

        return View(materials);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateMaterial(
        int id)
    {
        var material = await _context.Materials
            .FirstOrDefaultAsync(item => item.Id == id);

        if (material is null)
        {
            return NotFound();
        }

        material.IsActive = false;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Materialul a fost dezactivat.";

        return RedirectToAction(nameof(Materials));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateMaterial(
        int id)
    {
        var material = await _context.Materials
            .FirstOrDefaultAsync(item => item.Id == id);

        if (material is null)
        {
            return NotFound();
        }

        material.IsActive = true;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Materialul a fost activat.";

        return RedirectToAction(nameof(Materials));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMaterial(
        int id)
    {
        var material = await _context.Materials
            .FirstOrDefaultAsync(item => item.Id == id);

        if (material is null)
        {
            return NotFound();
        }

        material.IsActive = false;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Materialul a fost eliminat logic.";

        return RedirectToAction(nameof(Materials));
    }

    // =====================================================
    // COMENZI
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Orders(
        OrderStatus? status)
    {
        var query = _context.Orders
            .AsNoTracking()
            .Include(order => order.User)
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Material)
            .Include(order => order.Payment)
            .Include(order => order.PaymentHistory)
            .Include(order => order.Discount)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(order =>
                order.Status == status.Value);
        }

        var orders = await query
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();

        ViewBag.StatusFilter = status;
        ViewBag.OrderStatuses = Enum.GetValues<OrderStatus>();

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(
        int id)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(item => item.User)
            .Include(item => item.OrderItems)
                .ThenInclude(item => item.Material)
            .Include(item => item.Payment)
            .Include(item => item.PaymentHistory)
            .Include(item => item.Discount)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(
        int id)
    {
        var order = await _context.Orders
            .FirstOrDefaultAsync(item => item.Id == id);

        if (order is null)
        {
            return NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            TempData["ErrorMessage"] =
                "Doar comenzile Pending pot fi anulate.";

            return RedirectToAction(
                nameof(OrderDetails),
                new { id });
        }

        order.Status = OrderStatus.Cancelled;

        if (order.Payment is not null)
        {
            order.Payment.Status = PaymentStatus.Failed;

            order.Payment.History.Add(new PaymentHistory
            {
                OrderId = order.Id,
                PaymentId = order.Payment.Id,
                Amount = order.OrderItems.Sum(item => item.Price),
                Currency = order.Payment.Currency,
                Status = PaymentStatus.Failed,
                EventType = "cancelled",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Comanda a fost anulată.";

        return RedirectToAction(
            nameof(OrderDetails),
            new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApprovePayment(
        int id)
    {
        var order = await _context.Orders
            .FirstOrDefaultAsync(item => item.Id == id);

        if (order is null)
        {
            return NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            TempData["ErrorMessage"] =
                "Doar comenzile Pending pot fi aprobate.";

            return RedirectToAction(
                nameof(OrderDetails),
                new { id });
        }

        var approved = await _orderService
            .MarkAsPaidAsync(id);

        TempData[approved
                ? "SuccessMessage"
                : "ErrorMessage"] = approved
            ? "Plata comenzii a fost acceptată."
            : "Plata comenzii nu a putut fi acceptată.";

        return RedirectToAction(
            nameof(OrderDetails),
            new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RefundOrder(
        int id)
    {
        var order = await _context.Orders
            .Include(item => item.Payment)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (order is null)
        {
            return NotFound();
        }

        if (order.Status != OrderStatus.Paid)
        {
            TempData["ErrorMessage"] =
                "Doar comenzile plătite pot fi rambursate.";

            return RedirectToAction(
                nameof(OrderDetails),
                new { id });
        }

        var result = await _paymentService.RefundAsync(id);

        TempData[result
                ? "SuccessMessage"
                : "ErrorMessage"] = result
            ? "Rambursarea a fost procesată."
            : "Rambursarea nu a putut fi procesată.";

        return RedirectToAction(
            nameof(OrderDetails),
            new { id });
    }
}