using EduPlan.Models;

namespace EduPlan.Services.Interfaces;

public interface IMaterialService
{
    Task<List<Material>> GetAllAsync();

    Task<List<Material>> SearchAsync(
        string? searchTerm,
        string? subject,
        string? schoolLevel,
        string? className,
        decimal? minPrice,
        decimal? maxPrice);

    Task<Material?> GetByIdAsync(int id);

    Task<Material?> GetByIdWithDetailsAsync(int id);

    Task<Material> CreateAsync(Material material);

    Task<bool> UpdateAsync(Material material);

    Task<bool> DeactivateAsync(int id);

    Task<bool> ExistsAsync(int id);

    Task<Material?> GetByIdForDownloadAsync(int id);
}