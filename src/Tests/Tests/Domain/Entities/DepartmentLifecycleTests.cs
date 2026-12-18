using DirectoryService.Domain.Entities;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Жизненный цикл подразделения: переименование, деактивация
// и запрет изменений для архивированных подразделений
public class DepartmentLifecycleTests
{
    #region Rename

    [Fact]
    public void Should_ChangeName_When_NewNameIsValid()
    {
        var department = DomainFactory.CreateRoot("IT");

        department.Rename(DomainFactory.CreateName("Разработка"));

        Assert.Equal("Разработка", department.Name.Value.Value);
    }

    [Fact]
    public void Should_TouchDepartment_When_Renaming()
    {
        var department = DomainFactory.CreateRoot("IT");

        department.Rename(DomainFactory.CreateName("Разработка"));

        Assert.True(department.EntityLifeTime.UpdatedAt > department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepIdentifierAndPath_When_Renaming()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.Rename(DomainFactory.CreateName("Разработка"));

        Assert.Equal("it", department.Identifier.Value.Value);
        Assert.Equal("it", department.Path.Value.Value);
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewNameEqualsCurrent()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var updatedAt = department.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        department.Rename(DomainFactory.CreateName("IT"));

        Assert.Equal("IT", department.Name.Value.Value);
        Assert.Equal(updatedAt, department.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NewNameIsNull()
    {
        var department = DomainFactory.CreateRoot();

        var exception = Assert.Throws<ArgumentNullException>(() => department.Rename(null!));

        Assert.Contains("Новое название подразделения не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NewNameIsBlank(string value)
    {
        var department = DomainFactory.CreateRoot();

        Assert.Throws<ArgumentException>(() => department.Rename(DomainFactory.CreateName(value)));
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsArchived()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.Rename(DomainFactory.CreateName("Разработка")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_NameConflictsWithSiblingUnderSameParent()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        DomainFactory.CreateChild(parent, "Разработка", "dev");
        var second = DomainFactory.CreateChild(parent, "Дизайн", "design");

        var exception = Assert.Throws<InvalidOperationException>(
            () => second.Rename(DomainFactory.CreateName("Разработка")));

        Assert.Contains("уже есть дочернее подразделение с названием", exception.Message);
    }

    [Fact]
    public void Should_KeepOldName_When_RenameFailsBecauseOfConflict()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        DomainFactory.CreateChild(parent, "Разработка", "dev");
        var second = DomainFactory.CreateChild(parent, "Дизайн", "design");

        Assert.Throws<InvalidOperationException>(() => second.Rename(DomainFactory.CreateName("Разработка")));

        Assert.Equal("Дизайн", second.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowSameNameAsInactiveSibling()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        var archived = DomainFactory.CreateChild(parent, "Разработка", "dev");
        archived.Deactivate();
        var second = DomainFactory.CreateChild(parent, "Дизайн", "design");

        second.Rename(DomainFactory.CreateName("Разработка"));

        Assert.Equal("Разработка", second.Name.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_RenamingRestoredDepartmentWithMissingParent()
    {
        var restored = DomainFactory.RestoreWithMissingParent(identifier: "restored", name: "Восстановленное");

        var exception = Assert.Throws<InvalidOperationException>(
            () => restored.Rename(DomainFactory.CreateName("Новое")));

        Assert.Contains("родитель не загружен", exception.Message);
    }

    [Fact]
    public void Should_AllowRootRenameWithoutParentCheck_When_ParentIsNull()
    {
        var root = DomainFactory.CreateRoot("IT", "it");

        root.Rename(DomainFactory.CreateName("Разработка"));

        Assert.Equal("Разработка", root.Name.Value.Value);
    }

    [Fact]
    public void Should_NotChangePath_When_Renaming()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var originalPath = department.Path.Value.Value;

        department.Rename(DomainFactory.CreateName("Разработка"));

        Assert.Equal(originalPath, department.Path.Value.Value);
    }

    #endregion

    #region Deactivate

    [Fact]
    public void Should_BecomeInactive_When_DeactivatingDepartmentWithoutChildren()
    {
        var department = DomainFactory.RestoreWithMissingParent(
            name: "Отдел",
            identifier: "dept",
            isActive: true);

        department.Deactivate();

        Assert.False(department.IsActive);
    }

    [Fact]
    public void Should_SetDeletedDate_When_Deactivating()
    {
        var department = DomainFactory.RestoreWithMissingParent(name: "Отдел", identifier: "dept");
        var before = DateTime.UtcNow;

        department.Deactivate();

        Assert.NotNull(department.EntityLifeTime.DeletedAt);
        Assert.InRange(department.EntityLifeTime.DeletedAt!.Value, before, DateTime.UtcNow);
        Assert.True(department.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_SetUpdatedAtEqualToDeletedAt_When_Deactivating()
    {
        var department = DomainFactory.RestoreWithMissingParent(name: "Отдел", identifier: "dept");

        department.Deactivate();

        Assert.Equal(department.EntityLifeTime.DeletedAt, department.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_KeepCreatedAt_When_Deactivating()
    {
        var department = DomainFactory.RestoreWithMissingParent(name: "Отдел", identifier: "dept");
        var createdAt = department.EntityLifeTime.CreatedAt;

        department.Deactivate();

        Assert.Equal(createdAt, department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_Throw_When_DeactivatingAlreadyArchivedDepartment()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(() => department.Deactivate());

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentHasActiveChild()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        DomainFactory.CreateChild(parent, "Дочернее", "child");

        var exception = Assert.Throws<InvalidOperationException>(() => parent.Deactivate());

        Assert.Contains("Нельзя архивировать подразделение, у которого есть активные дочерние подразделения", exception.Message);
    }

    [Fact]
    public void Should_StayActive_When_DeactivateFailsBecauseOfActiveChild()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        DomainFactory.CreateChild(parent, "Дочернее", "child");

        Assert.Throws<InvalidOperationException>(() => parent.Deactivate());

        Assert.True(parent.IsActive);
        Assert.False(parent.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_AllowDeactivate_When_OnlyArchivedChildrenRemain()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        var child = DomainFactory.CreateChild(parent, "Дочернее", "child");
        child.Deactivate();

        parent.Deactivate();

        Assert.False(parent.IsActive);
    }

    [Fact]
    public void Should_Throw_When_AtLeastOneOfSeveralChildrenIsActive()
    {
        var parent = DomainFactory.CreateRoot("Корень", "root");
        var archivedChild = DomainFactory.CreateChild(parent, "Архив", "old");
        DomainFactory.CreateChild(parent, "Активное", "active");
        archivedChild.Deactivate();

        Assert.Throws<InvalidOperationException>(() => parent.Deactivate());

        Assert.True(parent.IsActive);
    }

    [Fact]
    public void Should_AllowDeactivateOfDeepLeaf_When_ParentChainIsActive()
    {
        var root = DomainFactory.CreateRoot("Корень", "root");
        var middle = DomainFactory.CreateChild(root, "Середина", "middle");
        var leaf = DomainFactory.CreateChild(middle, "Лист", "leaf");

        leaf.Deactivate();

        Assert.False(leaf.IsActive);
        Assert.True(middle.IsActive);
    }

    [Fact]
    public void Should_AllowDeactivateFromBottomUp_When_DeepChain()
    {
        var root = DomainFactory.CreateRoot("Корень", "root");
        var middle = DomainFactory.CreateChild(root, "Середина", "middle");
        var leaf = DomainFactory.CreateChild(middle, "Лист", "leaf");

        leaf.Deactivate();
        middle.Deactivate();
        root.Deactivate();

        Assert.False(root.IsActive);
        Assert.False(middle.IsActive);
        Assert.False(leaf.IsActive);
    }

    #endregion
}
