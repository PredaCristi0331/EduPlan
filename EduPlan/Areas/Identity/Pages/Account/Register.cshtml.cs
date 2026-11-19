using EduPlan.Models;
using EduPlan.Models.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace EduPlan.Areas.Identity.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public RegisterModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public IList<AuthenticationScheme> ExternalLogins { get; set; }
        = new List<AuthenticationScheme>();

    public string CaptchaQuestion { get; private set; } = string.Empty;

    public class InputModel
    {
        [Required(ErrorMessage = "Complete name is required.")]
        [StringLength(150)]
        [Display(Name = "Complete name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Emailul is required.")]
        [EmailAddress(ErrorMessage = "Emailul is not valid.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(
            100,
            ErrorMessage =
                "Password must be at least {2} characters long.",
            MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare(
            "Password",
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "Student la carieră didactică și master")]
        public bool IsStudentTeacherMaster { get; set; }

        [Required(ErrorMessage = "Captcha answer is required.")]
        [Range(0, 18, ErrorMessage = "Captcha answer is invalid.")]
        [Display(Name = "Captcha answer")]
        public int? CaptchaAnswer { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        CreateCaptchaChallenge();

        ReturnUrl = returnUrl ??
                    Url.Content("~/");

        ExternalLogins = (
            await _signInManager
                .GetExternalAuthenticationSchemesAsync())
            .ToList();
    }

    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null)
    {
        ReturnUrl = returnUrl ??
                    Url.Content("~/");

        ExternalLogins = (
            await _signInManager
                .GetExternalAuthenticationSchemesAsync())
            .ToList();

        CaptchaQuestion = HttpContext.Session.GetString(
            "EduPlan:RegisterCaptchaQuestion") ?? string.Empty;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var expectedAnswer = HttpContext.Session.GetInt32(
            "EduPlan:RegisterCaptchaAnswer");

        if (expectedAnswer is null ||
            Input.CaptchaAnswer != expectedAnswer)
        {
            ModelState.AddModelError(
                nameof(Input.CaptchaAnswer),
                "Captcha answer is incorrect.");
            CreateCaptchaChallenge();
            return Page();
        }

        HttpContext.Session.Remove("EduPlan:RegisterCaptchaAnswer");
        HttpContext.Session.Remove("EduPlan:RegisterCaptchaQuestion");

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            FullName = Input.FullName,
            Role = Role.User,
            IsActive = true,
            IsStudentTeacherMaster = Input.IsStudentTeacherMaster,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager
            .CreateAsync(user, Input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return Page();
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            nameof(Role.User));

        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            await _userManager.DeleteAsync(user);

            return Page();
        }

        await _signInManager.SignInAsync(
            user,
            isPersistent: false);

        return LocalRedirect(ReturnUrl);
    }

    private void CreateCaptchaChallenge()
    {
        var firstNumber = Random.Shared.Next(1, 10);
        var secondNumber = Random.Shared.Next(1, 10);

        CaptchaQuestion =
            $"{firstNumber} + {secondNumber} = ?";

        HttpContext.Session.SetInt32(
            "EduPlan:RegisterCaptchaAnswer",
            firstNumber + secondNumber);

        HttpContext.Session.SetString(
            "EduPlan:RegisterCaptchaQuestion",
            CaptchaQuestion);
    }
}