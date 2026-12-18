using DirectoryService.Domain.Entities;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты связующей сущности DepartmentLocation — проверка конструктора
// и доступности свойств. Бизнес-логика связывания проверяется
// в DepartmentTests (через department.AddLocation/RemoveLocation)
public class DepartmentLocationLinkTests
{
    [Fact]
    public void Should_StoreDepartmentAndLocation_When_Created()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        var link = new DepartmentLocation(department, location);

        Assert.Same(department, link.Department);
        Assert.Same(location, link.Location);
        Assert.Equal(department.Id, link.DepartmentId);
        Assert.Equal(location.Id, link.LocationId);
    }

    [Fact]
    public void Should_StoreIds_When_Created()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");

        var link = new DepartmentLocation(department, location);

        Assert.Equal(department.Id, link.DepartmentId);
        Assert.Equal(location.Id, link.LocationId);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsNull()
    {
        var location = DomainFactory.CreateLocation();

        var exception = Assert.Throws<ArgumentNullException>(
            () => new DepartmentLocation(null!, location));

        Assert.Equal("department", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_LocationIsNull()
    {
        var department = DomainFactory.CreateRoot();

        var exception = Assert.Throws<ArgumentNullException>(
            () => new DepartmentLocation(department, null!));

        Assert.Equal("location", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_BothAreNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DepartmentLocation(null!, null!));
    }
}
