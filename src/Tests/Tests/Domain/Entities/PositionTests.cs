using DirectoryService.Domain.Entities;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты должности: создание, переименование, смена описания, архивация
// и запрет изменений в связанном активном подразделении
public class PositionTests
{
    #region CreateNew

    [Theory]
    [InlineData("Разработчик")]
    [InlineData("Генеральный директор")]
    [InlineData("Ведущий инженер по защите информации")]
    [InlineData("QA")]
    public void Should_Create_When_NameIsValid(string name)
    {
        var result = Position.CreateNew(DomainFactory.CreateName(name), DomainFactory.CreateDescription());

        Assert.Equal(name, result.Name.Value.Value);
    }

    [Theory]
    [InlineData("Пишет код")]
    [InlineData("Разрабатывает, тестирует и поддерживает сервисы компании.")]
    [InlineData("a")]
    public void Should_StoreDescription_When_DescriptionIsValid(string description)
    {
        var result = DomainFactory.CreatePosition("Инженер", description);

        Assert.Equal(description, result.Description.Value.Value);
    }

    [Fact]
    public void Should_GenerateNonEmptyId_When_CreatingPosition()
    {
        var result = DomainFactory.CreatePosition();

        Assert.NotEqual(Guid.Empty, result.Id.Value);
    }

    [Fact]
    public void Should_GenerateDifferentIds_When_CreatingTwoPositions()
    {
        var first = DomainFactory.CreatePosition("Разработчик");
        var second = DomainFactory.CreatePosition("Дизайнер");

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Should_BeActive_When_CreatingPosition()
    {
        var result = DomainFactory.CreatePosition();

        Assert.True(result.IsActive);
        Assert.False(result.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_HaveNoDepartmentLinks_When_CreatingPosition()
    {
        var result = DomainFactory.CreatePosition();

        Assert.Empty(result.DepartmentPositions);
    }

    [Fact]
    public void Should_SetCreatedDates_When_CreatingPosition()
    {
        var before = DateTime.UtcNow;

        var result = DomainFactory.CreatePosition();

        Assert.InRange(result.EntityLifeTime.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(result.EntityLifeTime.CreatedAt, result.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NameIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Position.CreateNew(null!, DomainFactory.CreateDescription()));

        Assert.Contains("Название должности не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DescriptionIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Position.CreateNew(DomainFactory.CreateName("Разработчик"), null!));

        Assert.Contains("Описание должности не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NameIsBlank(string value)
    {
        Assert.Throws<ArgumentException>(
            () => Position.CreateNew(DomainFactory.CreateName(value), DomainFactory.CreateDescription()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_DescriptionIsBlank(string value)
    {
        Assert.Throws<ArgumentException>(
            () => Position.CreateNew(DomainFactory.CreateName("Разработчик"), DomainFactory.CreateDescription(value)));
    }

    #endregion

    #region Rename

    [Fact]
    public void Should_ChangeName_When_NewNameIsValid()
    {
        var position = DomainFactory.CreatePosition("Разработчик");

        position.Rename(DomainFactory.CreateName("Старший разработчик"));

        Assert.Equal("Старший разработчик", position.Name.Value.Value);
    }

    [Fact]
    public void Should_TouchPosition_When_Renaming()
    {
        var position = DomainFactory.CreatePosition("Разработчик");
        Thread.Sleep(5);

        position.Rename(DomainFactory.CreateName("Дизайнер"));

        Assert.True(position.EntityLifeTime.UpdatedAt > position.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepDescription_When_Renaming()
    {
        var position = DomainFactory.CreatePosition("Разработчик", "Пишет код");

        position.Rename(DomainFactory.CreateName("Аналитик"));

        Assert.Equal("Пишет код", position.Description.Value.Value);
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewNameEqualsCurrent()
    {
        var position = DomainFactory.CreatePosition("Разработчик");
        var updatedAt = position.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        position.Rename(DomainFactory.CreateName("Разработчик"));

        Assert.Equal("Разработчик", position.Name.Value.Value);
        Assert.Equal(updatedAt, position.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NewNameIsNull()
    {
        var position = DomainFactory.CreatePosition("Разработчик");

        var exception = Assert.Throws<ArgumentNullException>(() => position.Rename(null!));

        Assert.Contains("Новое название должности не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NewNameIsBlank(string value)
    {
        var position = DomainFactory.CreatePosition("Разработчик");

        Assert.Throws<ArgumentException>(() => position.Rename(DomainFactory.CreateName(value)));
    }

    [Fact]
    public void Should_Throw_When_RenamingArchivedPosition()
    {
        var position = DomainFactory.CreatePosition("Разработчик");
        position.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(
            () => position.Rename(DomainFactory.CreateName("Дизайнер")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_NewNameConflictsWithAnotherPositionInDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));
        var second = DomainFactory.CreatePosition("Аналитик");
        department.AddPosition(second);

        var exception = Assert.Throws<InvalidOperationException>(
            () => second.Rename(DomainFactory.CreateName("Разработчик")));

        Assert.Contains("В подразделении уже есть должность с названием", exception.Message);
    }

    [Fact]
    public void Should_KeepOldName_When_RenameFailsBecauseOfConflict()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));
        var second = DomainFactory.CreatePosition("Аналитик");
        department.AddPosition(second);

        Assert.Throws<InvalidOperationException>(() => second.Rename(DomainFactory.CreateName("Разработчик")));

        Assert.Equal("Аналитик", second.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowRenameToNameOfPositionInArchivedDepartment_When_DepartmentIsArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));
        var second = DomainFactory.CreatePosition("Аналитик");
        department.AddPosition(second);
        department.Deactivate();

        second.Rename(DomainFactory.CreateName("Разработчик"));

        Assert.Equal("Разработчик", second.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowSameNameInDifferentDepartments_When_Renaming()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        first.AddPosition(DomainFactory.CreatePosition("Разработчик"));
        var analyst = DomainFactory.CreatePosition("Аналитик");
        second.AddPosition(analyst);

        analyst.Rename(DomainFactory.CreateName("Разработчик"));

        Assert.Equal("Разработчик", analyst.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowRenameToOwnName_When_PositionLinkedToDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        position.Rename(DomainFactory.CreateName("Разработчик"));

        Assert.Equal("Разработчик", position.Name.Value.Value);
    }

    #endregion

    #region UpdateDescription

    [Theory]
    [InlineData("Тестирует сервисы")]
    [InlineData("Разрабатывает бэкенд и участвует в код-ревью.")]
    public void Should_ChangeDescription_When_NewDescriptionIsValid(string description)
    {
        var position = DomainFactory.CreatePosition("Разработчик", "Пишет код");

        position.UpdateDescription(DomainFactory.CreateDescription(description));

        Assert.Equal(description, position.Description.Value.Value);
    }

    [Fact]
    public void Should_TouchPosition_When_UpdatingDescription()
    {
        var position = DomainFactory.CreatePosition("Разработчик", "Пишет код");

        position.UpdateDescription(DomainFactory.CreateDescription("Тестирует"));

        Assert.True(position.EntityLifeTime.UpdatedAt > position.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepName_When_UpdatingDescription()
    {
        var position = DomainFactory.CreatePosition("Разработчик", "Пишет код");

        position.UpdateDescription(DomainFactory.CreateDescription("Тестирует"));

        Assert.Equal("Разработчик", position.Name.Value.Value);
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewDescriptionEqualsCurrent()
    {
        var position = DomainFactory.CreatePosition("Разработчик", "Пишет код");
        var updatedAt = position.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        position.UpdateDescription(DomainFactory.CreateDescription("Пишет код"));

        Assert.Equal("Пишет код", position.Description.Value.Value);
        Assert.Equal(updatedAt, position.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NewDescriptionIsNull()
    {
        var position = DomainFactory.CreatePosition();

        var exception = Assert.Throws<ArgumentNullException>(() => position.UpdateDescription(null!));

        Assert.Contains("Новое описание должности не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NewDescriptionIsBlank(string value)
    {
        var position = DomainFactory.CreatePosition();

        Assert.Throws<ArgumentException>(() => position.UpdateDescription(DomainFactory.CreateDescription(value)));
    }

    [Fact]
    public void Should_Throw_When_UpdatingDescriptionOfArchivedPosition()
    {
        var position = DomainFactory.CreatePosition("Разработчик", "Пишет код");
        position.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(
            () => position.UpdateDescription(DomainFactory.CreateDescription("Тестирует")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_AllowDescriptionUpdateRegardlessOfDepartments_When_PositionIsLinked()
    {
        // Уникальность описания не проверяется — она нужна только для названия
        var department = DomainFactory.CreateRoot("IT", "it");
        var first = DomainFactory.CreatePosition("Разработчик", "Пишет код");
        var second = DomainFactory.CreatePosition("Аналитик", "Пишет код");
        department.AddPosition(first);
        department.AddPosition(second);

        second.UpdateDescription(DomainFactory.CreateDescription("Пишет код"));

        Assert.Equal("Пишет код", second.Description.Value.Value);
    }

    #endregion

    #region Deactivate

    [Fact]
    public void Should_BecomeInactive_When_DeactivatingUnusedPosition()
    {
        var position = DomainFactory.CreatePosition("Разработчик");

        position.Deactivate();

        Assert.False(position.IsActive);
    }

    [Fact]
    public void Should_SetDeletedDate_When_Deactivating()
    {
        var position = DomainFactory.CreatePosition("Разработчик");
        var before = DateTime.UtcNow;

        position.Deactivate();

        Assert.NotNull(position.EntityLifeTime.DeletedAt);
        Assert.InRange(position.EntityLifeTime.DeletedAt!.Value, before, DateTime.UtcNow);
        Assert.True(position.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_KeepCreatedAt_When_Deactivating()
    {
        var position = DomainFactory.CreatePosition("Разработчик");
        var createdAt = position.EntityLifeTime.CreatedAt;

        position.Deactivate();

        Assert.Equal(createdAt, position.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_Throw_When_DeactivatingAlreadyArchivedPosition()
    {
        var position = DomainFactory.CreatePosition("Разработчик");
        position.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(() => position.Deactivate());

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_PositionIsUsedInActiveDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        var exception = Assert.Throws<InvalidOperationException>(() => position.Deactivate());

        Assert.Contains("Нельзя архивировать должность, которая используется в активных подразделениях", exception.Message);
    }

    [Fact]
    public void Should_StayActive_When_DeactivateFailsBecauseOfActiveDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        Assert.Throws<InvalidOperationException>(() => position.Deactivate());

        Assert.True(position.IsActive);
        Assert.False(position.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_AllowDeactivate_When_OnlyLinkedDepartmentsAreArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);
        department.Deactivate();

        position.Deactivate();

        Assert.False(position.IsActive);
    }

    [Fact]
    public void Should_AllowDeactivate_AfterRemovingFromDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        department.RemovePosition(position.Id);
        position.Deactivate();

        Assert.False(position.IsActive);
    }

    [Fact]
    public void Should_Throw_When_UsedInAtLeastOneOfSeveralActiveDepartments()
    {
        var archived = DomainFactory.CreateRoot("Старое", "old");
        var active = DomainFactory.CreateRoot("Новое", "new");
        var position = DomainFactory.CreatePosition("Разработчик");
        archived.AddPosition(position);
        active.AddPosition(position);
        archived.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(() => position.Deactivate());

        Assert.Contains("Нельзя архивировать должность, которая используется в активных подразделениях", exception.Message);
    }

    #endregion

    #region Связь с подразделением

    [Fact]
    public void Should_AddLinkOnBothSides_When_DepartmentAddsPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");

        department.AddPosition(position);

        Assert.Single(department.Positions);
        Assert.Single(position.DepartmentPositions);
        Assert.Same(position, department.Positions[0].Position);
        Assert.Same(department, position.DepartmentPositions[0].Department);
    }

    [Fact]
    public void Should_RemoveLinkOnBothSides_When_DepartmentRemovesPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var position = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(position);

        department.RemovePosition(position.Id);

        Assert.Empty(department.Positions);
        Assert.Empty(position.DepartmentPositions);
    }

    #endregion
}
