using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduPlan.Models;

public class Material
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu.")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie.")]
    [StringLength(3000)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Materia este obligatorie.")]
    [StringLength(100)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nivelul de învățământ este obligatoriu.")]
    [StringLength(100)]
    public string SchoolLevel { get; set; } = string.Empty;

    [Required(ErrorMessage = "Clasa este obligatorie.")]
    [StringLength(50)]
    public string ClassName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? SchoolYear { get; set; }

    [StringLength(50)]
    public string? Semester { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    [Range(typeof(decimal), "0.01", "100000")]
    public decimal Price { get; set; }

    [StringLength(255)]
    public string? FileName { get; set; }

    [StringLength(500)]
    public string? FilePath { get; set; }

    [StringLength(500)]
    public string? PreviewImagePath { get; set; }

    [Required]
    public string AuthorId { get; set; } = string.Empty;

    public ApplicationUser? Author { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}