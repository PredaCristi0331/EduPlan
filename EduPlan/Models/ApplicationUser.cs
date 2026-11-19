using EduPlan.Models.Enums;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace EduPlan.Models;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Numele complet este obligatoriu.")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public Role Role { get; set; } = Role.User;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    public bool IsStudentTeacherMaster { get; set; }

    public ICollection<Material> Materials { get; set; } = new List<Material>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}