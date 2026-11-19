using EduPlan.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Material> Materials => Set<Material>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<PaymentHistory> PaymentHistories =>
        Set<PaymentHistory>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<Discount> Discounts => Set<Discount>();

    protected override void OnModelCreating(
        ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureUser(builder);
        ConfigureMaterial(builder);
        ConfigureOrder(builder);
        ConfigureOrderItem(builder);
        ConfigurePayment(builder);
        ConfigureReview(builder);
        ConfigureDiscount(builder);
    }

    private static void ConfigureUser(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(user => user.Role)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(user => user.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(user => user.IsActive)
                .HasDefaultValue(true);

            entity.Property(user => user.IsStudentTeacherMaster)
                .HasDefaultValue(false);
        });
    }

    private static void ConfigureMaterial(ModelBuilder builder)
    {
        builder.Entity<Material>(entity =>
        {
            entity.Property(material => material.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(material => material.Description)
                .HasMaxLength(3000)
                .IsRequired();

            entity.Property(material => material.Subject)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(material => material.SchoolLevel)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(material => material.ClassName)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(material => material.SchoolYear)
                .HasMaxLength(50);

            entity.Property(material => material.Semester)
                .HasMaxLength(50);

            entity.Property(material => material.Price)
                .HasColumnType("numeric(18,2)")
                .IsRequired();

            entity.Property(material => material.FileName)
                .HasMaxLength(255);

            entity.Property(material => material.FilePath)
                .HasMaxLength(500);

            entity.Property(material => material.PreviewImagePath)
                .HasMaxLength(500);

            entity.Property(material => material.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(material => material.IsActive)
                .HasDefaultValue(true);

            entity.HasIndex(material => material.Subject);

            entity.HasIndex(material => material.ClassName);

            entity.HasIndex(material => material.IsActive);

            entity.HasOne(material => material.Author)
                .WithMany(user => user.Materials)
                .HasForeignKey(material => material.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureOrder(ModelBuilder builder)
    {
        builder.Entity<Order>(entity =>
        {
            entity.Property(order => order.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(order => order.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(order => order.PaidAt)
                .HasColumnType("timestamp with time zone");

            entity.HasOne(order => order.User)
                .WithMany(user => user.Orders)
                .HasForeignKey(order => order.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(order => order.DiscountAmount)
                .HasColumnType("numeric(18,2)")
                .HasDefaultValue(0m);

            entity.HasOne(order => order.Discount)
                .WithMany(discount => discount.Orders)
                .HasForeignKey(order => order.DiscountId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureOrderItem(ModelBuilder builder)
    {
        builder.Entity<OrderItem>(entity =>
        {
            entity.Property(item => item.Price)
                .HasColumnType("numeric(18,2)")
                .IsRequired();

            entity.Property(item => item.OriginalPrice)
                .HasColumnType("numeric(18,2)")
                .IsRequired();

            entity.HasOne(item => item.Order)
                .WithMany(order => order.OrderItems)
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(item => item.Material)
                .WithMany(material => material.OrderItems)
                .HasForeignKey(item => item.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(item => new
            {
                item.OrderId,
                item.MaterialId
            })
            .IsUnique();
        });
    }

    private static void ConfigurePayment(ModelBuilder builder)
    {
        builder.Entity<Payment>(entity =>
        {
            entity.Property(payment => payment.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(payment => payment.StripeSessionId)
                .HasMaxLength(200);

            entity.Property(payment => payment.StripePaymentIntentId)
                .HasMaxLength(200);

            entity.Property(payment => payment.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(payment => payment.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(payment => payment.PaidAt)
                .HasColumnType("timestamp with time zone");

            entity.HasOne(payment => payment.Order)
                .WithOne(order => order.Payment)
                .HasForeignKey<Payment>(payment => payment.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(payment => payment.StripeSessionId)
                .IsUnique()
                .HasFilter("\"StripeSessionId\" IS NOT NULL");
        });

        builder.Entity<PaymentHistory>(entity =>
        {
            entity.Property(history => history.Amount)
                .HasColumnType("numeric(18,2)")
                .IsRequired();

            entity.Property(history => history.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(history => history.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(history => history.EventType)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(history => history.StripeSessionId)
                .HasMaxLength(200);

            entity.Property(history => history.StripePaymentIntentId)
                .HasMaxLength(200);

            entity.Property(history => history.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(history => history.PaidAt)
                .HasColumnType("timestamp with time zone");

            entity.HasOne(history => history.Order)
                .WithMany(order => order.PaymentHistory)
                .HasForeignKey(history => history.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(history => history.Payment)
                .WithMany(payment => payment.History)
                .HasForeignKey(history => history.PaymentId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(history => history.OrderId);
            entity.HasIndex(history => history.PaymentId);
        });
    }

    private static void ConfigureReview(ModelBuilder builder)
    {
        builder.Entity<Review>(entity =>
        {
            entity.Property(review => review.Comment)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(review => review.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.HasOne(review => review.User)
                .WithMany(user => user.Reviews)
                .HasForeignKey(review => review.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(review => review.Material)
                .WithMany(material => material.Reviews)
                .HasForeignKey(review => review.MaterialId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(review => new
            {
                review.UserId,
                review.MaterialId
            })
            .IsUnique();
        });
    }

    private static void ConfigureDiscount(ModelBuilder builder)
    {
        builder.Entity<Discount>(entity =>
        {
            entity.Property(discount => discount.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(discount => discount.Percentage)
                .HasColumnType("numeric(5,2)")
                .IsRequired();

            entity.Property(discount => discount.StartsAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(discount => discount.EndsAt)
                .HasColumnType("timestamp with time zone");

            entity.HasIndex(discount => new
            {
                discount.IsActive,
                discount.StartsAt,
                discount.EndsAt
            });
        });
    }
}