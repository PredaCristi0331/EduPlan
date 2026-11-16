using EduPlan.Models;
using EduPlan.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EduPlan.Controllers;

public class MaterialsController : Controller
{
    private const long MaxUploadSize =
        12L * 1024L * 1024L;

    private readonly IMaterialService _materialService;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<MaterialsController> _logger;

    public MaterialsController(
        IMaterialService materialService,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager,
        ILogger<MaterialsController> logger)
    {
        _materialService = materialService;
        _fileStorageService = fileStorageService;
        _userManager = userManager;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm,
        string? subject,
        string? schoolLevel,
        string? className,
        decimal? minPrice,
        decimal? maxPrice)
    {
        var materials = await _materialService.SearchAsync(
            searchTerm,
            subject,
            schoolLevel,
            className,
            minPrice,
            maxPrice);

        ViewBag.SearchTerm = searchTerm;
        ViewBag.Subject = subject;
        ViewBag.SchoolLevel = schoolLevel;
        ViewBag.ClassName = className;
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;

        _logger.LogInformation(
            "Materials were searched. SearchTerm: {SearchTerm}, " +
            "Subject: {Subject}",
            searchTerm,
            subject);

        return View(materials);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var material = await _materialService
            .GetByIdWithDetailsAsync(id.Value);

        if (material is null)
        {
            return NotFound();
        }

        return View(material);
    }

    [Authorize(Policy = "AuthorOrAdmin")]
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "AuthorOrAdmin")]
    [RequestSizeLimit(MaxUploadSize)]
    public async Task<IActionResult> Create(
        Material material,
        IFormFile? file)
    {
        // AuthorId is assigned from the authenticated user below.
        ModelState.Remove(nameof(Material.AuthorId));

        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(
                "File",
                "You must select a file.");
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning(
                "Material creation validation failed for user {UserId}. Errors: {Errors}",
                _userManager.GetUserId(User),
                string.Join(
                    " | ",
                    ModelState.Values
                        .SelectMany(value => value.Errors)
                        .Select(error => error.ErrorMessage)));

            return View(material);
        }

        var currentUser = await _userManager
            .GetUserAsync(User);

        if (currentUser is null)
        {
            return Challenge();
        }

        StoredFileResult? storedFile = null;

        try
        {
            storedFile = await _fileStorageService
                .SaveMaterialAsync(file!);

            material.AuthorId = currentUser.Id;
            material.FileName = storedFile.OriginalFileName;
            material.FilePath = storedFile.RelativePath;

            await _materialService.CreateAsync(material);

            _logger.LogInformation(
                "User {UserId} created material {MaterialId}.",
                currentUser.Id,
                material.Id);

            TempData["SuccessMessage"] =
                "The material was uploaded successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException exception)
        {
            _logger.LogWarning(
                exception,
                "Invalid file upload by user {UserId}.",
                currentUser.Id);

            AddFileError(exception.Message);

            DeleteTemporaryFile(storedFile);

            return View(material);
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(
                exception,
                "Rejected file upload by user {UserId}.",
                currentUser.Id);

            AddFileError(exception.Message);

            DeleteTemporaryFile(storedFile);

            return View(material);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unexpected error while creating material " +
                "for user {UserId}.",
                currentUser.Id);

            AddFileError(
                "The material could not be saved. " +
                "Please try again.");

            DeleteTemporaryFile(storedFile);

            return View(material);
        }
    }

    [HttpGet]
    [Authorize(Policy = "AuthorOrAdmin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var material = await _materialService
            .GetByIdAsync(id.Value);

        if (material is null)
        {
            return NotFound();
        }

        if (!CanManageMaterial(material))
        {
            return Forbid();
        }

        return View(material);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "AuthorOrAdmin")]
    [RequestSizeLimit(MaxUploadSize)]
    public async Task<IActionResult> Edit(
        int id,
        Material material,
        IFormFile? file)
    {
        if (id != material.Id)
        {
            return NotFound();
        }

        var existingMaterial = await _materialService
            .GetByIdAsync(id);

        if (existingMaterial is null)
        {
            return NotFound();
        }

        if (!CanManageMaterial(existingMaterial))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(material);
        }

        material.AuthorId = existingMaterial.AuthorId;
        material.FileName = existingMaterial.FileName;
        material.FilePath = existingMaterial.FilePath;
        material.PreviewImagePath =
            existingMaterial.PreviewImagePath;

        StoredFileResult? storedFile = null;

        try
        {
            if (file is not null && file.Length > 0)
            {
                storedFile = await _fileStorageService
                    .SaveMaterialAsync(file);

                material.FileName =
                    storedFile.OriginalFileName;

                material.FilePath =
                    storedFile.RelativePath;
            }

            var updated = await _materialService
                .UpdateAsync(material);

            if (!updated)
            {
                DeleteTemporaryFile(storedFile);
                return NotFound();
            }

            if (storedFile is not null &&
                !string.IsNullOrWhiteSpace(
                    existingMaterial.FilePath))
            {
                await _fileStorageService
                    .DeleteMaterialAsync(
                        existingMaterial.FilePath);
            }

            var currentUserId = _userManager
                .GetUserId(User);

            _logger.LogInformation(
                "User {UserId} updated material {MaterialId}.",
                currentUserId,
                id);

            TempData["SuccessMessage"] =
                "The material was updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException exception)
        {
            _logger.LogWarning(
                exception,
                "Invalid file update for material {MaterialId}.",
                id);

            AddFileError(exception.Message);
            DeleteTemporaryFile(storedFile);

            return View(material);
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(
                exception,
                "Rejected file update for material {MaterialId}.",
                id);

            AddFileError(exception.Message);
            DeleteTemporaryFile(storedFile);

            return View(material);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unexpected error while updating material " +
                "{MaterialId}.",
                id);

            AddFileError(
                "The material could not be updated. " +
                "Please try again.");

            DeleteTemporaryFile(storedFile);

            return View(material);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "AuthorOrAdmin")]
    public async Task<IActionResult> Delete(int id)
    {
        var material = await _materialService
            .GetByIdAsync(id);

        if (material is null)
        {
            return NotFound();
        }

        if (!CanManageMaterial(material))
        {
            return Forbid();
        }

        await _materialService.DeactivateAsync(id);

        var currentUserId = _userManager
            .GetUserId(User);

        _logger.LogInformation(
            "User {UserId} deactivated material {MaterialId}.",
            currentUserId,
            id);

        TempData["SuccessMessage"] =
            "The material was deactivated.";

        return RedirectToAction(nameof(Index));
    }

    private bool CanManageMaterial(
        Material material)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        return User.IsInRole("Author") &&
               material.AuthorId ==
               _userManager.GetUserId(User);
    }

    private void AddFileError(string message)
    {
        ModelState.AddModelError(
            string.Empty,
            message);
    }

    private void DeleteTemporaryFile(
        StoredFileResult? storedFile)
    {
        if (storedFile is null)
        {
            return;
        }

        try
        {
            _fileStorageService
                .DeleteMaterialAsync(
                    storedFile.RelativePath)
                .GetAwaiter()
                .GetResult();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Temporary uploaded file could not be deleted.");
        }
    }
}