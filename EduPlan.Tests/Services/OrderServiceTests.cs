using EduPlan.Tests.Helpers;

namespace EduPlan.Tests.Services;

public class OrderServiceTests
{
    [Fact]
    public async Task CreatePendingOrderAsync_ShouldApplyActiveStudentDiscount()
    {
        await using var factory = new TestDbFactory();

        var user = new ApplicationUser
        {
            Id = "student-1",
            UserName = "student@test.ro",
            Email = "student@test.ro",
            FullName = "Teacher Test",
            Role = Role.User,
            IsActive = true,
            IsStudentTeacherMaster = true
        };

        var author = new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Author Test",
            Role = Role.Author,
            IsActive = true
        };

        var material = new Material
        {
            Title = "Material with discount",
            Description = "Description of the material with discount",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 100m,
            AuthorId = author.Id,
            IsActive = true
        };

        factory.Context.Users.AddRange(user, author);
        factory.Context.Materials.Add(material);
        factory.Context.Discounts.Add(new Discount
        {
            Name = "Discount master student",
            Percentage = 20m,
            StartsAt = DateTime.UtcNow.AddDays(-1),
            EndsAt = DateTime.UtcNow.AddDays(1),
            StudentTeacherMasterOnly = true,
            IsActive = true
        });
        await factory.Context.SaveChangesAsync();

        var service = new OrderService(
            factory.Context,
            new DiscountService(factory.Context));

        var order = await service.CreatePendingOrderAsync(
            user.Id,
            new[] { material.Id });

        order.Should().NotBeNull();
        order!.DiscountAmount.Should().Be(20m);
        order.OrderItems.Should().ContainSingle();
        order.OrderItems.Single().OriginalPrice.Should().Be(100m);
        order.OrderItems.Single().Price.Should().Be(80m);
    }

    [Fact]
    public async Task MarkAsPaidAsync_ShouldApproveOrderAndCreatePaymentHistory()
    {
        await using var factory = new TestDbFactory();

        var user = new ApplicationUser
        {
            Id = "user-1",
            UserName = "user@test.ro",
            Email = "user@test.ro",
            FullName = "User Test",
            Role = Role.User,
            IsActive = true
        };

        var author = new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Author Test",
            Role = Role.Author,
            IsActive = true
        };

        var material = new Material
        {
            Title = "Approved Material",
            Description = "Description of the approved material",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 25m,
            AuthorId = author.Id,
            IsActive = true
        };

        var order = new Order
        {
            UserId = user.Id,
            Status = OrderStatus.Pending,
            OrderItems = new List<OrderItem>
            {
                new()
                {
                    Material = material,
                    Price = material.Price
                }
            }
        };

        factory.Context.Users.AddRange(user, author);
        factory.Context.Orders.Add(order);
        await factory.Context.SaveChangesAsync();

        var service = new OrderService(
            factory.Context,
            new DiscountService(factory.Context));
        var approved = await service.MarkAsPaidAsync(order.Id);

        approved.Should().BeTrue();

        var savedOrder = await factory.Context.Orders
            .Include(item => item.Payment)
            .Include(item => item.PaymentHistory)
            .SingleAsync(item => item.Id == order.Id);

        savedOrder.Status.Should().Be(OrderStatus.Paid);
        savedOrder.PaidAt.Should().NotBeNull();
        savedOrder.Payment.Should().NotBeNull();
        savedOrder.Payment!.Status.Should().Be(PaymentStatus.Paid);
        savedOrder.PaymentHistory.Should().ContainSingle(history =>
            history.EventType == "approved_by_admin" &&
            history.Amount == 25m &&
            history.Status == PaymentStatus.Paid);
    }

    [Fact]
    public async Task OrderTotal_ShouldNotBeMappedToDatabase()
    {
        await using var factory = new TestDbFactory();

        var orderEntity = factory.Context.Model
            .FindEntityType(typeof(Order));

        orderEntity.Should().NotBeNull();
        orderEntity!.FindProperty(nameof(Order.TotalAmount))
            .Should().BeNull();
    }

    [Fact]
    public async Task CreatePendingOrderAsync_ShouldCreateOrderWithItems()
    {
        await using var factory = new TestDbFactory();

        var user = new ApplicationUser
        {
            Id = "user-1",
            UserName = "user@test.ro",
            Email = "user@test.ro",
            FullName = "User Test",
            Role = Role.User,
            IsActive = true
        };

        var author = new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Author Test",
            Role = Role.Author,
            IsActive = true
        };

        var firstMaterial = new Material
        {
            Title = "Material 1",
            Description = "Description of the first material",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 10m,
            AuthorId = "author-1",
            IsActive = true
        };

        var secondMaterial = new Material
        {
            Title = "Material 2",
            Description = "Description of the second material",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 15m,
            AuthorId = "author-1",
            IsActive = true
        };

        factory.Context.Users.AddRange(user, author);
        factory.Context.Materials.AddRange(
            firstMaterial,
            secondMaterial);

        await factory.Context.SaveChangesAsync();

        var service = new OrderService(
            factory.Context,
            new DiscountService(factory.Context));

        var order = await service.CreatePendingOrderAsync(
            user.Id,
            new[]
            {
                firstMaterial.Id,
                secondMaterial.Id
            });

        order.Should().NotBeNull();
        order!.Status.Should().Be(OrderStatus.Pending);
        order.TotalAmount.Should().Be(25m);
        order.OrderItems.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreatePendingOrderAsync_ShouldIgnoreAlreadyPaidMaterial()
    {
        await using var factory = new TestDbFactory();

        var user = new ApplicationUser
        {
            Id = "user-1",
            UserName = "user@test.ro",
            Email = "user@test.ro",
            FullName = "User Test",
            Role = Role.User,
            IsActive = true
        };

        var author = new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Author Test",
            Role = Role.Author,
            IsActive = true
        };

        var material = new Material
        {
            Title = "Buyed Material",
            Description = "Descriere",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 20m,
            AuthorId = "author-1",
            IsActive = true
        };

        var paidOrder = new Order
        {
            UserId = user.Id,
            Status = OrderStatus.Paid,
            PaidAt = DateTime.UtcNow,
            OrderItems = new List<OrderItem>
            {
                new()
                {
                    Material = material,
                    Price = material.Price
                }
            }
        };

        factory.Context.Users.AddRange(user, author);
        factory.Context.Orders.Add(paidOrder);

        await factory.Context.SaveChangesAsync();

        var service = new OrderService(
            factory.Context,
            new DiscountService(factory.Context));

        var result = await service.CreatePendingOrderAsync(
            user.Id,
            new[] { material.Id });

        result.Should().BeNull();
    }

    [Fact]
    public async Task UserOwnsMaterialAsync_ShouldReturnTrueForPaidOrder()
    {
        await using var factory = new TestDbFactory();

        var user = new ApplicationUser
        {
            Id = "user-1",
            UserName = "user@test.ro",
            Email = "user@test.ro",
            FullName = "User Test",
            Role = Role.User,
            IsActive = true
        };

        var author = new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Author Test",
            Role = Role.Author,
            IsActive = true
        };

        var material = new Material
        {
            Title = "Buyed Material",
            Description = "Description",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 20m,
            AuthorId = "author-1",
            IsActive = true
        };

        var order = new Order
        {
            UserId = user.Id,
            Status = OrderStatus.Paid,
            OrderItems = new List<OrderItem>
            {
                new()
                {
                    Material = material,
                    Price = 20m
                }
            }
        };

        factory.Context.Users.AddRange(user, author);
        factory.Context.Orders.Add(order);

        await factory.Context.SaveChangesAsync();

        var service = new OrderService(
            factory.Context,
            new DiscountService(factory.Context));

        var ownsMaterial =
            await service.UserOwnsMaterialAsync(
                user.Id,
                material.Id);

        ownsMaterial.Should().BeTrue();
    }
}