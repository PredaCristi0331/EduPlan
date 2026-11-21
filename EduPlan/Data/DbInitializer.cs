using EduPlan.Models;
using EduPlan.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var logger = services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("EduPlan.Data.DbInitializer");

        var maxAttempts = Math.Clamp(
            configuration.GetValue("DatabaseStartup:MaxAttempts", 10),
            1,
            30);

        var delay = TimeSpan.FromSeconds(
            Math.Clamp(
                configuration.GetValue("DatabaseStartup:RetryDelaySeconds", 2),
                1,
                30));

        Exception? lastException = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await InitializeOnceAsync(services, configuration);
                return;
            }
            catch (Exception exception) when (attempt < maxAttempts)
            {
                lastException = exception;

                logger.LogWarning(
                    exception,
                    "   The database is not yet available. " +
                    "Retrying {Attempt}/{MaxAttempts} in {DelaySeconds} seconds.",
                    attempt,
                    maxAttempts,
                    delay.TotalSeconds);

                await Task.Delay(delay);
            }
            catch (Exception exception)
            {
                lastException = exception;
            }
        }

        throw new InvalidOperationException(
            "EduPlan Could not initialize the PostgreSQL database after " +
            $"{maxAttempts} attempts. Start PostgreSQL with " +
            "'docker compose up -d postgres' and verify " +
            "ConnectionStrings:DefaultConnection.",
            lastException);
    }

    private static async Task InitializeOnceAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var context = services
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.MigrateAsync();

        var roleManager = services
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = services
            .GetRequiredService<UserManager<ApplicationUser>>();

        await SeedRolesAsync(roleManager);
        await SeedAdminAsync(userManager, configuration);
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Enum.GetNames<Role>())
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole(role));

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Role {role} could not be created: {errors}");
            }
        }
    }

    private static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        var fullName = configuration["SeedAdmin:FullName"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            throw new InvalidOperationException(
                "Configuration for SeedAdmin is incomplete.");
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                Role = Role.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager
                .CreateAsync(admin, password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    createResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"The administrator could not be created: {errors}");
            }
        }
        else
        {
            var resetPassword = configuration
                    .GetValue("SeedAdmin:ResetPassword", false);

            if (resetPassword)
            {
                    var resetToken = await userManager
                        .GeneratePasswordResetTokenAsync(admin);

                    var passwordResult = await userManager
                        .ResetPasswordAsync(admin, resetToken, password);

                    if (!passwordResult.Succeeded)
                    {
                        var errors = string.Join(
                            "; ",
                            passwordResult.Errors.Select(error => error.Description));

                        throw new InvalidOperationException(
                            $"Password for administrator could not be reset: {errors}");
                    }

                    await userManager.SetLockoutEndDateAsync(
                        admin,
                        null);

                    await userManager.ResetAccessFailedCountAsync(admin);
            }

            if (admin.Role != Role.Admin)
            {
                    admin.Role = Role.Admin;
                    admin.IsActive = true;

                    await userManager.UpdateAsync(admin);
            }
            else
            {
                    admin.IsActive = true;
                    await userManager.UpdateAsync(admin);
            }
        }

        if (!await userManager.IsInRoleAsync(
                admin,
                nameof(Role.Admin)))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin,
                nameof(Role.Admin));

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    roleResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Role {nameof(Role.Admin)} could not be assigned: {errors}");
            }
        }
    }
}