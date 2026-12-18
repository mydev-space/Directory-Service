using DirectoryService.Domain.Entities;
using DirectoryService.Domain.ValueObject;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты связующей сущности DepartmentPosition — проверка конструктора
// и доступности свойств. Бизнес-логика связывания и рангов проверяется
// в DepartmentLinkTests и DepartmentPositionRankTests
public class DepartmentPositionLinkTests
{
    [Fact]
    public void Should_StoreDepartmentAndPosition_When_Created()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");

        var link = new DepartmentPosition(department, position, PositionRank.Create(1));

        Assert.Same(department, link.Department);
        Assert.Same(position, link.Position);
        Assert.Equal(department.Id, link.DepartmentId);
        Assert.Equal(position.Id, link.PositionId);
    }

    [Fact]
    public void Should_StoreRank_When_Created()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");

        var link = new DepartmentPosition(department, position, PositionRank.Create(3));

        Assert.Equal(3, link.Rank.Value);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsNull()
    {
        var position = DomainFactory.CreatePosition();

        var exception = Assert.Throws<ArgumentNullException>(
            () => new DepartmentPosition(null!, position, PositionRank.Create(1)));

        Assert.Equal("department", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_PositionIsNull()
    {
        var department = DomainFactory.CreateRoot();

        var exception = Assert.Throws<ArgumentNullException>(
            () => new DepartmentPosition(department, null!, PositionRank.Create(1)));

        Assert.Equal("position", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_RankIsNull()
    {
        var department = DomainFactory.CreateRoot();
        var position = DomainFactory.CreatePosition();

        var exception = Assert.Throws<ArgumentNullException>(
            () => new DepartmentPosition(department, position, null!));

        Assert.Equal("rank", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsNullFirst()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DepartmentPosition(null!, null!, null!));
    }

    #region ChangeRank

    [Fact]
    public void Should_ChangeRank_When_NewRankIsValid()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        var link = new DepartmentPosition(department, position, PositionRank.Create(1));

        link.ChangeRank(PositionRank.Create(5));

        Assert.Equal(5, link.Rank.Value);
    }

    [Fact]
    public void Should_KeepDepartmentAndPosition_When_ChangingRank()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        var link = new DepartmentPosition(department, position, PositionRank.Create(1));

        link.ChangeRank(PositionRank.Create(2));

        Assert.Same(department, link.Department);
        Assert.Same(position, link.Position);
    }

    [Fact]
    public void Should_Throw_When_ChangingRankToNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        var link = new DepartmentPosition(department, position, PositionRank.Create(1));

        var exception = Assert.Throws<ArgumentNullException>(() => link.ChangeRank(null!));

        Assert.Equal("newRank", exception.ParamName);
    }

    #endregion
}
