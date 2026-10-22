using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Services;

public class MaterialService : IMaterialService
{
    private readonly ApplicationDbContext _context;

    public MaterialService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Material>> GetAllAsync()
    {
        return await _context.Materials
            .AsNoTracking()
            .Include(material => material.Author)
            .Where(material => material.IsActive)
            .OrderByDescending(material => material.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Material>> SearchAsync(
        string? searchTerm,
        string? subject,
        string? schoolLevel,
        string? className,
        decimal? minPrice,
        decimal? maxPrice)
    {
        var query = _context.Materials
            .AsNoTracking()
            .Include(material => material.Author)
            .Where(material => material.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim();

            query = query.Where(material =>
                material.Title.Contains(searchTerm) ||
                material.Description.Contains(searchTerm) ||
                material.Subject.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(subject))
        {
            query = query.Where(material =>
                material.Subject == subject);
        }

        if (!string.IsNullOrWhiteSpace(schoolLevel))
        {
            query = query.Where(material =>
                material.SchoolLevel == schoolLevel);
        }

        if (!string.IsNullOrWhiteSpace(className))
        {
            query = query.Where(material =>
                material.ClassName == className);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(material =>
                material.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(material =>
                material.Price <= maxPrice.Value);
        }

        return await query
            .OrderByDescending(material => material.CreatedAt)
            .ToListAsync();
    }

    public async Task<Material?> GetByIdAsync(int id)
    {
        return await _context.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(material =>
                material.Id == id &&
                material.IsActive);
    }

    public async Task<Material?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.Materials
            .AsNoTracking()
            .Include(material => material.Author)
            .Include(material => material.Reviews)
                .ThenInclude(review => review.User)
            .FirstOrDefaultAsync(material =>
                material.Id == id &&
                material.IsActive);
    }
    public async Task<Material> CreateAsync(Material material)
    {
        material.CreatedAt = DateTime.UtcNow;
        material.IsActive = true;

        _context.Materials.Add(material);

        await _context.SaveChangesAsync();

        return material;
    }

    public async Task<bool> UpdateAsync(Material material)
    {
        var existingMaterial = await _context.Materials
            .FirstOrDefaultAsync(item => item.Id == material.Id);

        if (existingMaterial is null)
        {
            return false;
        }

        existingMaterial.Title = material.Title;
        existingMaterial.Description = material.Description;
        existingMaterial.Subject = material.Subject;
        existingMaterial.SchoolLevel = material.SchoolLevel;
        existingMaterial.ClassName = material.ClassName;
        existingMaterial.SchoolYear = material.SchoolYear;
        existingMaterial.Semester = material.Semester;
        existingMaterial.Price = material.Price;
        existingMaterial.FileName = material.FileName;
        existingMaterial.FilePath = material.FilePath;
        existingMaterial.PreviewImagePath = material.PreviewImagePath;
        existingMaterial.IsActive = material.IsActive;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var material = await _context.Materials
            .FirstOrDefaultAsync(item => item.Id == id);

        if (material is null)
        {
            return false;
        }

        material.IsActive = false;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Materials
            .AnyAsync(material =>
                material.Id == id &&
                material.IsActive);
    }


public async Task<Material?> GetByIdForDownloadAsync(int id)
    {
        return await _context.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(material =>
                material.Id == id);
    }
}

