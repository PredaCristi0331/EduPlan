using System.ComponentModel.DataAnnotations;

namespace EduPlan.Models;

public class Review
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    public int MaterialId { get; set; }

    public Material? Material { get; set; }

    [Range(1, 5, ErrorMessage = "Rating-ul trebuie să fie între 1 și 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Comentariul este obligatoriu.")]
    [StringLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}