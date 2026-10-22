using EduPlan.Models;
using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EduPlan.Controllers;

[Authorize]
public class DownloadsController : Controller
{
    private readonly IMaterialService _materialService;
    private readonly IOrderService _orderService;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;

    public DownloadsController(
        IMaterialService materialService,
        IOrderService orderService,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager)
    {
        _materialService = materialService;
        _orderService = orderService;
        _fileStorageService = fileStorageService;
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

        var materials = orders
            .Where(order =>
                order.Status ==
                Models.Enums.OrderStatus.Paid)
            .SelectMany(order => order.OrderItems)
            .Where(item => item.Material is not null)
            .Select(item => item.Material!)
            .GroupBy(material => material.Id)
            .Select(group => group.First())
            .ToList();

        return View(materials);
    }

    [HttpGet]
    public async Task<IActionResult> Material(int id)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var ownsMaterial = await _orderService
            .UserOwnsMaterialAsync(userId, id);

        if (!ownsMaterial)
        {
            return Forbid();
        }

        var material = await _materialService
    .GetByIdForDownloadAsync(id);

        if (material is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(material.FilePath) ||
            string.IsNullOrWhiteSpace(material.FileName))
        {
            return NotFound();
        }

        if (!_fileStorageService.FileExists(
                material.FilePath))
        {
            return NotFound();
        }

        var absolutePath = _fileStorageService
            .GetAbsolutePath(material.FilePath);

        var contentType = _fileStorageService
            .GetContentType(material.FileName);

        var safeDownloadName = Path.GetFileName(
            material.FileName);

        return PhysicalFile(
            absolutePath,
            contentType,
            safeDownloadName,
            enableRangeProcessing: true);
    }
}