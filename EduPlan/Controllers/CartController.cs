using System.Text.Json;
using EduPlan.Models;
using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduPlan.Controllers;

[Authorize]
public class CartController : Controller
{
    public const string CartSessionKey = "EduPlan.Cart";

    private readonly IMaterialService _materialService;

    public CartController(
        IMaterialService materialService)
    {
        _materialService = materialService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var materialIds = GetCartMaterialIds();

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

        ViewBag.Total = materials.Sum(material => material.Price);

        return View(materials);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id)
    {
        var material = await _materialService
            .GetByIdAsync(id);

        if (material is null)
        {
            return NotFound();
        }

        var materialIds = GetCartMaterialIds();

        if (materialIds.Contains(id))
        {
            TempData["InfoMessage"] =
                "The material already exists in the cart.";

            return RedirectToAction(nameof(Index));
        }

        materialIds.Add(id);
        SaveCartMaterialIds(materialIds);

        TempData["SuccessMessage"] =
            "The material has been added to the cart.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var materialIds = GetCartMaterialIds();

        materialIds.Remove(id);
        SaveCartMaterialIds(materialIds);

        TempData["SuccessMessage"] =
            "The material has been removed from the cart.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        HttpContext.Session.Remove(CartSessionKey);

        TempData["SuccessMessage"] =
            "The cart has been cleared.";

        return RedirectToAction(nameof(Index));
    }

    public static List<int> ReadCartFromSession(
        ISession session)
    {
        var json = session.GetString(CartSessionKey);

        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<int>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<int>>(json)
                   ?? new List<int>();
        }
        catch (JsonException)
        {
            session.Remove(CartSessionKey);
            return new List<int>();
        }
    }

    public static void SaveCartToSession(
        ISession session,
        IEnumerable<int> materialIds)
    {
        var distinctIds = materialIds
            .Distinct()
            .ToList();

        session.SetString(
            CartSessionKey,
            JsonSerializer.Serialize(distinctIds));
    }

    private List<int> GetCartMaterialIds()
    {
        return ReadCartFromSession(
            HttpContext.Session);
    }

    private void SaveCartMaterialIds(
        IEnumerable<int> materialIds)
    {
        SaveCartToSession(
            HttpContext.Session,
            materialIds);
    }
}