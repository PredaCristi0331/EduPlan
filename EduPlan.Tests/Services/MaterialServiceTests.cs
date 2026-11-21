using EduPlan.Tests.Helpers;

namespace EduPlan.Tests.Services;

public class MaterialServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateActiveMaterial()
    {
        await using var factory = new TestDbFactory();

        var service = new MaterialService(
            factory.Context);

        var author = new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Autor Test",
            Role = Role.Author,
            IsActive = true
        };

        factory.Context.Users.Add(author);
        await factory.Context.SaveChangesAsync();

        var material = new Material
        {
            Title = "Planificare matematică",
            Description = "Material de test",
            Subject = "Matematică",
            SchoolLevel = "Gimnaziu",
            ClassName = "Clasa a V-a",
            Price = 25m,
            AuthorId = author.Id,
            FileName = "matematica.pdf",
            FilePath = "Uploads/Materials/test.pdf"
        };

        var result = await service.CreateAsync(material);

        result.Id.Should().BeGreaterThan(0);
        result.IsActive.Should().BeTrue();
        result.CreatedAt.Should().BeCloseTo(
            DateTime.UtcNow,
            TimeSpan.FromSeconds(5));

        var savedMaterial = await factory.Context.Materials
            .FirstOrDefaultAsync(item => item.Id == result.Id);

        savedMaterial.Should().NotBeNull();
        savedMaterial!.Title.Should()
            .Be("Planificare matematică");
    }

    [Fact]
    public async Task SearchAsync_ShouldFilterBySubject()
    {
        await using var factory = new TestDbFactory();

        factory.Context.Users.Add(new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Autor Test",
            Role = Role.Author,
            IsActive = true
        });

        factory.Context.Materials.AddRange(
            new Material
            {
                Title = "Mathematics Grade 5",
                Description = "Material 1",
                Subject = "Mathematics",
                SchoolLevel = "Middle School",
                ClassName = "5th Grade",
                Price = 20m,
                AuthorId = "author-1",
                IsActive = true
            },
            new Material
            {
                Title = "Romanian Language Grade 5",
                Description = "Material 2",
                Subject = "Romanian Language",
                SchoolLevel = "Middle School",
                ClassName = "5th Grade",
                Price = 20m,
                AuthorId = "author-1",
                IsActive = true
            },
            new Material
            {
                Title = "Inactive Material",
                Description = "Material 3",
                Subject = "Mathematics",
                SchoolLevel = "Middle School",
                ClassName = "5th Grade",
                Price = 20m,
                AuthorId = "author-1",
                IsActive = false
            });

        await factory.Context.SaveChangesAsync();

        var service = new MaterialService(
            factory.Context);

        var result = await service.SearchAsync(
            searchTerm: null,
            subject: "Mathematics",
            schoolLevel: null,
            className: null,
            minPrice: null,
            maxPrice: null);

        result.Should().ContainSingle();
        result[0].Title.Should()
            .Be("Mathematics Grade 5");
    }

    [Fact]
    public async Task DeactivateAsync_ShouldSetIsActiveToFalse()
    {
        await using var factory = new TestDbFactory();

        factory.Context.Users.Add(new ApplicationUser
        {
            Id = "author-1",
            UserName = "author@test.ro",
            Email = "author@test.ro",
            FullName = "Autor Test",
            Role = Role.Author,
            IsActive = true
        });

        var material = new Material
        {
            Title = "Material test",
            Description = "Descriere",
            Subject = "Mathematics",
            SchoolLevel = "Middle School",
            ClassName = "5th Grade",
            Price = 10m,
            AuthorId = "author-1",
            IsActive = true
        };

        factory.Context.Materials.Add(material);
        await factory.Context.SaveChangesAsync();

        var service = new MaterialService(
            factory.Context);

        var result = await service.DeactivateAsync(
            material.Id);

        result.Should().BeTrue();

        var savedMaterial = await factory.Context.Materials
            .FirstAsync(item => item.Id == material.Id);

        savedMaterial.IsActive.Should().BeFalse();
    }
}