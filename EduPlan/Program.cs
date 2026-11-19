using EduPlan.Configuration;
using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Services;
using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Globalization;
using System.Threading.RateLimiting;
// Necesary pentru WebApplicationFactory în testele de integrare.

public partial class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(
                "Logs/eduplan-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                shared: true)
            .CreateLogger();

        builder.Host.UseSerilog();

        var connectionString = builder.Configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string-ul DefaultConnection nu a fost găsit.");

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null));
        });

        builder.Services
            .AddDefaultIdentity<ApplicationUser>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;

                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;

                options.User.RequireUniqueEmail = true;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan =
                    TimeSpan.FromMinutes(10);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy =>
            {
                policy.RequireRole("Admin");
            });

            options.AddPolicy("AuthorOrAdmin", policy =>
            {
                policy.RequireRole("Author", "Admin");
            });
        });

        builder.Services.AddControllersWithViews();
        builder.Services.AddRazorPages();

        builder.Services.AddDistributedMemoryCache();

        builder.Services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(30);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
        });

        builder.Services.AddHttpContextAccessor();

        builder.Services.Configure<StripeSettings>(
            builder.Configuration.GetSection("Stripe"));

        builder.Services.AddScoped<IMaterialService, MaterialService>();
        builder.Services.AddScoped<IOrderService, OrderService>();
        builder.Services.AddScoped<IPaymentService, PaymentService>();
        builder.Services.AddScoped<IFileStorageService, FileStorageService>();
        builder.Services.AddScoped<IDiscountService, DiscountService>();

        // Localizare în limba engleză.
        // Pentru input-uri decimal se va folosi punctul: 25.50
        var supportedCultures = new[]
        {
    new CultureInfo("en-US")
};

        builder.Services.Configure<RequestLocalizationOptions>(
            options =>
            {
                options.DefaultRequestCulture =
                    new RequestCulture("en-US");

                options.SupportedCultures =
                    supportedCultures;

                options.SupportedUICultures =
                    supportedCultures;
            });

        // Rate limiting: maximum 100 de cereri într-un minut,
        // separat pentru fiecare adresă IP.
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode =
                StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter =
                PartitionedRateLimiter.Create<HttpContext, string>(
                    httpContext =>
                    {
                        var ipAddress =
                            httpContext.Connection.RemoteIpAddress?
                                .ToString()
                            ?? "unknown";

                        return RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: ipAddress,
                            factory: _ =>
                                new FixedWindowRateLimiterOptions
                                {
                                    PermitLimit = 100,
                                    Window = TimeSpan.FromMinutes(1),
                                    QueueLimit = 0,
                                    AutoReplenishment = true
                                });
                    });
        });

        var app = builder.Build();

        app.UseRequestLocalization();

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();

        app.UseStaticFiles();

        app.UseRouting();

        app.UseRateLimiter();

        app.UseSession();

        app.UseAuthentication();

        app.UseAuthorization();

        // Antete de securitate.
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            context.Response.Headers["X-Frame-Options"] =
                "DENY";

            context.Response.Headers["Referrer-Policy"] =
                "strict-origin-when-cross-origin";

            context.Response.Headers["Permissions-Policy"] =
                "camera=(), microphone=(), geolocation=()";

            context.Response.Headers["Cross-Origin-Opener-Policy"] =
                "same-origin";

            context.Response.Headers["Cross-Origin-Resource-Policy"] =
                "same-origin";

            context.Response.Headers["Content-Security-Policy"] =
                "default-src 'self'; " +
                "base-uri 'self'; " +
                "frame-ancestors 'none'; " +
                "form-action 'self'; " +
                "script-src 'self' https://cdn.jsdelivr.net; " +
                "style-src 'self' https://cdn.jsdelivr.net " +
                    "'unsafe-inline'; " +
                "img-src 'self' data: https:; " +
                "font-src 'self' https:;";

            await next();
        });

        app.MapControllerRoute(
            name: "areas",
            pattern: "{area:exists}/{controller=Home}/" +
                     "{action=Index}/{id?}");

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapRazorPages();

        using (var scope = app.Services.CreateScope())
        {
            await DbInitializer.InitializeAsync(
                scope.ServiceProvider,
                app.Configuration);
        }

        app.Run();
    }
}

// Necesary pentru WebApplicationFactory în testele de integrare.
public partial class Program
{
}