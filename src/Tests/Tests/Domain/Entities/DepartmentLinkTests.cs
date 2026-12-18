using DirectoryService.Domain.Entities;
using DirectoryService.Domain.ValueObject;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты связывания подразделения с должностями и локациями:
// добавление, удаление, защита от дублей и запрет работы с архивом
public class DepartmentLinkTests
{
    #region AddPosition

    [Fact]
    public void Should_AddPositionToDepartment_When_ValidData()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");

        department.AddPosition(position);

        Assert.Single(department.Positions);
        Assert.Equal(position.Id, department.Positions[0].PositionId);
    }

    [Fact]
    public void Should_LinkDepartmentAndPositionOnBothSides_When_AddingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");

        department.AddPosition(position);

        Assert.Same(department, position.DepartmentPositions[0].Department);
        Assert.Same(position, department.Positions[0].Position);
    }

    [Fact]
    public void Should_TouchDepartment_When_AddingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        Assert.True(department.EntityLifeTime.UpdatedAt > department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_AddSeveralDifferentPositions_When_NamesDiffer()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));
        department.AddPosition(DomainFactory.CreatePosition("Тестировщик"));

        Assert.Equal(3, department.Positions.Count);
    }

    [Fact]
    public void Should_AllowSamePositionInDifferentDepartments_When_Adding()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        var position = DomainFactory.CreatePosition("Разработчик");

        first.AddPosition(position);
        second.AddPosition(position);

        Assert.Single(first.Positions);
        Assert.Single(second.Positions);
    }

    [Fact]
    public void Should_Throw_When_PositionIsNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<ArgumentNullException>(() => department.AddPosition(null!));

        Assert.Contains("Должность не может быть пустой", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsArchivedOnAddPosition()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddPosition(DomainFactory.CreatePosition("Разработчик")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_PositionIsArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddPosition(DomainFactory.CreateArchivedPosition()));

        Assert.Contains("Нельзя добавить в подразделение архивированную должность", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_SamePositionAddedTwice()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        var exception = Assert.Throws<InvalidOperationException>(() => department.AddPosition(position));

        Assert.Contains("уже добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_PositionWithSameNameAlreadyAdded()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddPosition(DomainFactory.CreatePosition("Разработчик")));

        Assert.Contains("уже добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_KeepPositionsUnchanged_When_AddingDuplicateFails()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        Assert.Throws<InvalidOperationException>(
            () => department.AddPosition(DomainFactory.CreatePosition("Разработчик")));

        Assert.Single(department.Positions);
    }

    [Fact]
    public void Should_AllowSameName_When_SameNamePositionIsArchivedInDepartment()
    {
        // Подразделение активно, но связь ведёт на архивированную должность:
        // такое состояние возможно только при загрузке связки из БД
        var department = DomainFactory.CreateRoot("IT", "it");
        var archived = DomainFactory.CreateArchivedPosition("Разработчик");
        department.AttachPositionLink(new DepartmentPosition(department, archived, PositionRank.Create(1)));

        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        Assert.Equal(2, department.Positions.Count);
    }

    #endregion

    #region RemovePosition

    [Fact]
    public void Should_RemovePosition_When_PositionIsLinked()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        department.RemovePosition(position.Id);

        Assert.Empty(department.Positions);
    }

    [Fact]
    public void Should_RemoveLinkOnBothSides_When_RemovingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        department.RemovePosition(position.Id);

        Assert.Empty(position.DepartmentPositions);
    }

    [Fact]
    public void Should_TouchDepartment_When_RemovingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);
        Thread.Sleep(5);

        department.RemovePosition(position.Id);

        Assert.True(department.EntityLifeTime.UpdatedAt > department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepOtherPositions_When_RemovingOne()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var first = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(first);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        department.RemovePosition(first.Id);

        Assert.Single(department.Positions);
        Assert.Equal("Аналитик", department.Positions[0].Position.Name.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_PositionIdIsNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<ArgumentNullException>(() => department.RemovePosition(null!));

        Assert.Contains("Идентификатор должности не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsArchivedOnRemovePosition()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.RemovePosition(PositionId.New()));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_PositionIsNotLinked()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.RemovePosition(PositionId.New()));

        Assert.Contains("Эта должность не добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_RemovingSamePositionTwice()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);
        department.RemovePosition(position.Id);

        Assert.Throws<InvalidOperationException>(() => department.RemovePosition(position.Id));
    }

    #endregion

    #region AddLocation

    [Fact]
    public void Should_AddLocationToDepartment_When_ValidData()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");

        department.AddLocation(location);

        Assert.Single(department.Locations);
        Assert.Equal(location.Id, department.Locations[0].LocationId);
    }

    [Fact]
    public void Should_LinkDepartmentAndLocationOnBothSides_When_AddingLocation()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");

        department.AddLocation(location);

        Assert.Same(department, location.DepartmentLocations[0].Department);
        Assert.Same(location, department.Locations[0].Location);
    }

    [Fact]
    public void Should_TouchDepartment_When_AddingLocation()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddLocation(DomainFactory.CreateLocation("Офис"));

        Assert.True(department.EntityLifeTime.UpdatedAt > department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_AddSeveralDifferentLocations_When_NamesAndAddressesDiffer()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        department.AddLocation(DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1"));

        Assert.Equal(2, department.Locations.Count);
    }

    [Fact]
    public void Should_AllowSameLocationInDifferentDepartments_When_Adding()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        var location = DomainFactory.CreateLocation("Офис");

        first.AddLocation(location);
        second.AddLocation(location);

        Assert.Single(first.Locations);
        Assert.Single(second.Locations);
    }

    [Fact]
    public void Should_Throw_When_LocationIsNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<ArgumentNullException>(() => department.AddLocation(null!));

        Assert.Contains("Локация не может быть пустой", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsArchivedOnAddLocation()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddLocation(DomainFactory.CreateLocation("Офис")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_LocationIsArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddLocation(DomainFactory.CreateArchivedLocation()));

        Assert.Contains("Нельзя добавить в подразделение архивированную локацию", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_SameLocationAddedTwice()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        var exception = Assert.Throws<InvalidOperationException>(() => department.AddLocation(location));

        Assert.Contains("уже добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_LocationWithSameNameAlreadyAdded()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Казань, ул. Баумана, д. 20")));

        Assert.Contains("уже добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_LocationWithSameAddressAlreadyAdded()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.AddLocation(DomainFactory.CreateLocation("Склад", "г. Москва, ул. Офисная, д. 5")));

        Assert.Contains("уже добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_AllowSameName_When_SameNameLocationIsArchivedInDepartment()
    {
        // Подразделение активно, но связь ведёт на архивированную локацию:
        // такое состояние возможно только при загрузке связки из БД
        var department = DomainFactory.CreateRoot("IT", "it");
        var archived = DomainFactory.CreateArchivedLocation("Офис", "г. Москва, ул. Офисная, д. 5");
        department.AttachLocationLink(new DepartmentLocation(department, archived));

        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Казань, ул. Баумана, д. 20"));

        Assert.Equal(2, department.Locations.Count);
    }

    #endregion

    #region RemoveLocation

    [Fact]
    public void Should_RemoveLocation_When_LocationIsLinked()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        department.RemoveLocation(location.Id);

        Assert.Empty(department.Locations);
    }

    [Fact]
    public void Should_RemoveLinkOnBothSides_When_RemovingLocation()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        department.RemoveLocation(location.Id);

        Assert.Empty(location.DepartmentLocations);
    }

    [Fact]
    public void Should_TouchDepartment_When_RemovingLocation()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);
        Thread.Sleep(5);

        department.RemoveLocation(location.Id);

        Assert.True(department.EntityLifeTime.UpdatedAt > department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepOtherLocations_When_RemovingOne()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var first = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5");
        department.AddLocation(first);
        department.AddLocation(DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1"));

        department.RemoveLocation(first.Id);

        Assert.Single(department.Locations);
        Assert.Equal("Склад", department.Locations[0].Location.Name.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_LocationIdIsNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<ArgumentNullException>(() => department.RemoveLocation(null!));

        Assert.Contains("Идентификатор локации не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsArchivedOnRemoveLocation()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.RemoveLocation(LocationId.New()));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_LocationIsNotLinked()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.RemoveLocation(LocationId.New()));

        Assert.Contains("Эта локация не добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_RemovingSameLocationTwice()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);
        department.RemoveLocation(location.Id);

        Assert.Throws<InvalidOperationException>(() => department.RemoveLocation(location.Id));
    }

    #endregion
}
