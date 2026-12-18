using DirectoryService.Domain.Entities;
using DirectoryService.Domain.ValueObject;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты иерархии подразделений: создание корня, создание дочерних,
// перемещение по дереву и защита от циклов
public class DepartmentHierarchyTests
{
    #region CreateRoot

    [Fact]
    public void Should_CreateRootWithGivenNameAndIdentifier_When_ValidData()
    {
        var result = Department.CreateRoot(DomainFactory.CreateName("Главное управление"), DomainFactory.CreateIdentifier("main"));

        Assert.Equal("Главное управление", result.Name.Value.Value);
        Assert.Equal("main", result.Identifier.Value.Value);
    }

    [Fact]
    public void Should_CreateRootWithNoParent_When_CreatingRoot()
    {
        var result = DomainFactory.CreateRoot();

        Assert.Null(result.ParentId);
        Assert.Null(result.Parent);
    }

    [Fact]
    public void Should_CreateRootWithEmptyChildren_When_CreatingRoot()
    {
        var result = DomainFactory.CreateRoot();

        Assert.Empty(result.Children);
    }

    [Fact]
    public void Should_SetPathEqualIdentifier_When_CreatingRoot()
    {
        var result = Department.CreateRoot(DomainFactory.CreateName(), DomainFactory.CreateIdentifier("main"));

        Assert.Equal("main", result.Path.Value.Value);
    }

    [Fact]
    public void Should_SetDepthToZero_When_CreatingRoot()
    {
        var result = DomainFactory.CreateRoot();

        Assert.Equal((short)0, result.Depth);
    }

    [Fact]
    public void Should_GenerateNonEmptyId_When_CreatingRoot()
    {
        var result = DomainFactory.CreateRoot();

        Assert.NotEqual(Guid.Empty, result.Id.Value);
    }

    [Fact]
    public void Should_GenerateDifferentIds_When_CreatingTwoRoots()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Should_BeActive_When_CreatingRoot()
    {
        var result = DomainFactory.CreateRoot();

        Assert.True(result.IsActive);
        Assert.False(result.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_SetCreatedDates_When_CreatingRoot()
    {
        var before = DateTime.UtcNow;

        var result = DomainFactory.CreateRoot();

        Assert.InRange(result.EntityLifeTime.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(result.EntityLifeTime.CreatedAt, result.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NameIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Department.CreateRoot(null!, DomainFactory.CreateIdentifier("main")));

        Assert.Contains("Название подразделения не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_IdentifierIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Department.CreateRoot(DomainFactory.CreateName(), null!));

        Assert.Contains("Псевдоним подразделения не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NameIsBlank(string value)
    {
        Assert.Throws<ArgumentException>(() => Department.CreateRoot(DomainFactory.CreateName(value), DomainFactory.CreateIdentifier("main")));
    }

    [Fact]
    public void Should_Throw_When_IdentifierIsNotLatin()
    {
        Assert.Throws<ArgumentException>(
            () => Department.CreateRoot(DomainFactory.CreateName("Подразделение"), DomainFactory.CreateIdentifier("подразделение")));
    }

    #endregion

    #region CreateNewChildDepartment

    [Fact]
    public void Should_CreateChildWithGivenNameAndIdentifier_When_ValidData()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = Department.CreateNewChildDepartment(DomainFactory.CreateName("Разработка"), DomainFactory.CreateIdentifier("dev"), parent);

        Assert.Equal("Разработка", child.Name.Value.Value);
        Assert.Equal("dev", child.Identifier.Value.Value);
    }

    [Fact]
    public void Should_SetParentId_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = DomainFactory.CreateChild(parent);

        Assert.Equal(parent.Id, child.ParentId);
    }

    [Fact]
    public void Should_SetParentReference_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = DomainFactory.CreateChild(parent);

        Assert.Same(parent, child.Parent);
    }

    [Fact]
    public void Should_AddChildToParentCollection_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = DomainFactory.CreateChild(parent);

        Assert.Single(parent.Children);
        Assert.Same(child, parent.Children[0]);
    }

    [Fact]
    public void Should_BuildPathFromParentPathAndIdentifier_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = Department.CreateNewChildDepartment(DomainFactory.CreateName("Разработка"), DomainFactory.CreateIdentifier("dev"), parent);

        Assert.Equal("it.dev", child.Path.Value.Value);
    }

    [Fact]
    public void Should_BuildNestedPath_When_CreatingChildOfChild()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var middle = DomainFactory.CreateChild(root, "Разработка", "dev");

        var leaf = DomainFactory.CreateChild(middle, "Бэкенд", "backend");

        Assert.Equal("it.dev.backend", leaf.Path.Value.Value);
    }

    [Fact]
    public void Should_SetDepthAsParentDepthPlusOne_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = DomainFactory.CreateChild(parent);

        Assert.Equal((short)(parent.Depth + 1), child.Depth);
    }

    [Fact]
    public void Should_IncreaseDepthOnEachLevel_When_CreatingChain()
    {
        var root = DomainFactory.CreateRoot("L0", "zero");
        var level1 = DomainFactory.CreateChild(root, "L1", "one");
        var level2 = DomainFactory.CreateChild(level1, "L2", "two");
        var level3 = DomainFactory.CreateChild(level2, "L3", "three");

        Assert.Equal((short)0, root.Depth);
        Assert.Equal((short)1, level1.Depth);
        Assert.Equal((short)2, level2.Depth);
        Assert.Equal((short)3, level3.Depth);
    }

    [Fact]
    public void Should_CreateActiveChild_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");

        var child = DomainFactory.CreateChild(parent);

        Assert.True(child.IsActive);
    }

    [Fact]
    public void Should_TouchParent_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        Thread.Sleep(5);
        var before = parent.EntityLifeTime.UpdatedAt;

        DomainFactory.CreateChild(parent);

        Assert.True(parent.EntityLifeTime.UpdatedAt > before);
    }

    [Fact]
    public void Should_AllowSameNameUnderDifferentParents_When_CreatingChildren()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");

        var childOfFirst = DomainFactory.CreateChild(first, "Отдел", "dept");
        var childOfSecond = DomainFactory.CreateChild(second, "Отдел", "dept");

        Assert.NotEqual(childOfFirst.Path.Value.Value, childOfSecond.Path.Value.Value);
        Assert.Equal("first.dept", childOfFirst.Path.Value.Value);
        Assert.Equal("second.dept", childOfSecond.Path.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_ParentIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Department.CreateNewChildDepartment(DomainFactory.CreateName(), DomainFactory.CreateIdentifier(), null!));

        Assert.Contains("Родитель не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_CreatingChildWithNullName()
    {
        var parent = DomainFactory.CreateRoot();

        var exception = Assert.Throws<ArgumentNullException>(
            () => Department.CreateNewChildDepartment(null!, DomainFactory.CreateIdentifier(), parent));

        Assert.Contains("Название подразделения не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_CreatingChildWithNullIdentifier()
    {
        var parent = DomainFactory.CreateRoot();

        var exception = Assert.Throws<ArgumentNullException>(
            () => Department.CreateNewChildDepartment(DomainFactory.CreateName(), null!, parent));

        Assert.Contains("Псевдоним подразделения не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ParentIsInactive()
    {
        var parent = DomainFactory.CreateArchivedRoot("IT", "it");

        Assert.Throws<InvalidOperationException>(
            () => Department.CreateNewChildDepartment(DomainFactory.CreateName("Новое"), DomainFactory.CreateIdentifier("new"), parent));
    }

    [Fact]
    public void Should_HaveMessageAboutInactiveParent_When_ParentIsInactive()
    {
        var parent = DomainFactory.CreateArchivedRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(
            () => Department.CreateNewChildDepartment(DomainFactory.CreateName("Новое"), DomainFactory.CreateIdentifier("new"), parent));

        Assert.Contains("нельзя создать ребенка у неактивного родителя", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Should_Throw_When_ChildNameDuplicatesExistingActiveChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        DomainFactory.CreateChild(parent, "Разработка", "dev");

        var exception = Assert.Throws<InvalidOperationException>(
            () => DomainFactory.CreateChild(parent, "Разработка", "other"));

        Assert.Contains("уже есть дочернее подразделение с названием", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ChildIdentifierDuplicatesExistingActiveChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        DomainFactory.CreateChild(parent, "Разработка", "dev");

        var exception = Assert.Throws<InvalidOperationException>(
            () => DomainFactory.CreateChild(parent, "Дизайн", "dev"));

        Assert.Contains("уже есть дочернее подразделение с псевдонимом", exception.Message);
    }

    [Fact]
    public void Should_AllowSameNameAsInactiveSibling_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var archived = DomainFactory.CreateChild(parent, "Разработка", "dev");
        archived.Deactivate();

        var revived = DomainFactory.CreateChild(parent, "Разработка", "newdev");

        Assert.Equal("Разработка", revived.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowSameIdentifierAsInactiveSibling_When_CreatingChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var archived = DomainFactory.CreateChild(parent, "Разработка", "dev");
        archived.Deactivate();

        var revived = DomainFactory.CreateChild(parent, "Новая разработка", "dev");

        Assert.Equal("dev", revived.Identifier.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_DepthOverflowsShortMaxValue()
    {
        // Фиксируем поведение checked: на грани глубины арифметика не переполняется молча
        var deepest = Department.Restore(
            DepartmentId.New(),
            DomainFactory.CreateName("Родитель"),
            DomainFactory.CreateIdentifier("deep"),
            null,
            DepartmentPath.Create("deep"),
            short.MaxValue,
            isActive: true,
            EntityLifeTime.CreatedNew());

        Assert.Throws<OverflowException>(
            () => Department.CreateNewChildDepartment(DomainFactory.CreateName("Слишком глубоко"), DomainFactory.CreateIdentifier("deeper"), deepest));
    }

    #endregion

    #region AttachToParent

    [Fact]
    public void Should_SetNewParent_When_AttachingRootToParent()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateRoot("Разработка", "dev");

        child.AttachToParent(root);

        Assert.Same(root, child.Parent);
        Assert.Equal(root.Id, child.ParentId);
    }

    [Fact]
    public void Should_AddToNewParentChildren_When_Attaching()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateRoot("Разработка", "dev");

        child.AttachToParent(root);

        Assert.Single(root.Children);
        Assert.Same(child, root.Children[0]);
    }

    [Fact]
    public void Should_RecalculatePathFromNewParent_When_AttachingRoot()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateRoot("Разработка", "dev");

        child.AttachToParent(root);

        Assert.Equal("it.dev", child.Path.Value.Value);
    }

    [Fact]
    public void Should_RecalculateDepthFromNewParent_When_Attaching()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateRoot("Разработка", "dev");

        child.AttachToParent(root);

        Assert.Equal((short)(root.Depth + 1), child.Depth);
    }

    [Fact]
    public void Should_RemoveFromOldParent_When_ReattachingToAnotherParent()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        var child = DomainFactory.CreateChild(oldParent, "Разработка", "dev");

        child.AttachToParent(newParent);

        Assert.Empty(oldParent.Children);
        Assert.Single(newParent.Children);
    }

    [Fact]
    public void Should_UpdateDescendantsPaths_When_ReattachingBranch()
    {
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var branch = DomainFactory.CreateChild(oldParent, "IT", "it");
        var leaf = DomainFactory.CreateChild(branch, "Backend", "backend");

        branch.AttachToParent(newParent);

        Assert.Equal("new.it.backend", leaf.Path.Value.Value);
    }

    [Fact]
    public void Should_UpdateDescendantsDepths_When_ReattachingBranch()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        var branch = DomainFactory.CreateChild(oldParent, "IT", "it");
        var leaf = DomainFactory.CreateChild(branch, "Backend", "backend");

        branch.AttachToParent(newParent);

        Assert.Equal((short)1, branch.Depth);
        Assert.Equal((short)2, leaf.Depth);
    }

    [Fact]
    public void Should_UpdateDeepDescendants_When_ReattachingBranchWithSeveralLevels()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        var level1 = DomainFactory.CreateChild(oldParent, "A", "a");
        var level2 = DomainFactory.CreateChild(level1, "B", "b");
        var level3 = DomainFactory.CreateChild(level2, "C", "c");

        level1.AttachToParent(newParent);

        Assert.Equal("new.a.b.c", level3.Path.Value.Value);
        Assert.Equal((short)3, level3.Depth);
    }

    [Fact]
    public void Should_TouchOldAndNewParentAndDescendants_When_Reattaching()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        var branch = DomainFactory.CreateChild(oldParent, "IT", "it");
        var leaf = DomainFactory.CreateChild(branch, "Backend", "backend");
        Thread.Sleep(5);

        branch.AttachToParent(newParent);

        Assert.True(oldParent.EntityLifeTime.UpdatedAt > branch.EntityLifeTime.CreatedAt);
        Assert.True(newParent.EntityLifeTime.UpdatedAt > newParent.EntityLifeTime.CreatedAt);
        Assert.True(leaf.EntityLifeTime.UpdatedAt > leaf.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_AttachSuccessfullyWithSameNameAsSiblingUnderDifferentParent_When_Attaching()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        DomainFactory.CreateChild(newParent, "Разработка", "dev");

        var child = DomainFactory.CreateChild(oldParent, "Дизайн", "other");

        child.AttachToParent(newParent);

        Assert.Equal("Дизайн", child.Name.Value.Value);
        Assert.Equal("new.other", child.Path.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_AttachingToNullParent()
    {
        var child = DomainFactory.CreateRoot();

        var exception = Assert.Throws<ArgumentNullException>(() => child.AttachToParent(null!));

        Assert.Contains("Родитель не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsInactive()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateChild(root, "Разработка", "dev");
        child.Deactivate();

        var newParent = DomainFactory.CreateRoot("Новый", "new");

        Assert.Throws<InvalidOperationException>(() => child.AttachToParent(newParent));
    }

    [Fact]
    public void Should_Throw_When_AttachingToItself()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<InvalidOperationException>(() => department.AttachToParent(department));

        Assert.Contains("Нельзя быть родителем самому себе", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_AttachingToOwnDescendant()
    {
        var root = DomainFactory.CreateRoot("IT", "it");
        var middle = DomainFactory.CreateChild(root, "Разработка", "dev");
        var leaf = DomainFactory.CreateChild(middle, "Бэкенд", "backend");

        var exception = Assert.Throws<InvalidOperationException>(() => root.AttachToParent(leaf));

        Assert.Contains("нельзя присоединить подразделение к своему потомку", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Should_Throw_When_AlreadyAttachedToSameParent()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateChild(parent, "Разработка", "dev");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(parent));

        Assert.Contains("уже присоединено к этому родителю", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_NewParentIsInactive()
    {
        var parent = DomainFactory.CreateArchivedRoot("IT", "it");
        var child = DomainFactory.CreateRoot("Разработка", "dev");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(parent));

        Assert.Contains("нельзя присоединиться к неактивному родителю", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Should_Throw_When_NameConflictsWithExistingChildOfNewParent()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        DomainFactory.CreateChild(newParent, "Разработка", "existing");
        var child = DomainFactory.CreateChild(oldParent, "Разработка", "moved");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(newParent));

        Assert.Contains("уже есть дочернее подразделение с названием", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_IdentifierConflictsWithExistingChildOfNewParent()
    {
        var oldParent = DomainFactory.CreateRoot("Старый", "old");
        var newParent = DomainFactory.CreateRoot("Новый", "new");
        DomainFactory.CreateChild(newParent, "Существующее", "dev");
        var child = DomainFactory.CreateChild(oldParent, "Разработка", "dev");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(newParent));

        Assert.Contains("уже есть дочернее подразделение с псевдонимом", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_PreviousParentIsNotLoaded()
    {
        // Подразделение загружено из БД: ParentId есть, объект родителя не подтянут
        var child = DomainFactory.RestoreWithMissingParent();

        var newParent = DomainFactory.CreateRoot("Новый", "new");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(newParent));

        Assert.Contains("прежний родитель не загружен", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ParentReferenceDoesNotMatchParentId()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var otherParent = DomainFactory.CreateRoot("Другой", "other");
        var child = DomainFactory.RestoreWithParent(parent, "Разработка", "dev");

        // Портим согласованность: ссылка на родителя указывает на другую сущность
        child.ForceParentMismatch(otherParent);

        var newParent = DomainFactory.CreateRoot("Новый", "new");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(newParent));

        Assert.Contains("Идентификатор родителя не соответствует родительской ссылке", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ParentDoesNotContainThisChild()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.RestoreWithParent(parent, "Разработка", "dev");

        // Портим согласованность: убираем ребенка из коллекции родителя,
        // оставляя ссылку на родителя
        child.DetachFromParentChildrenOnly(parent);

        var newParent = DomainFactory.CreateRoot("Новый", "new");

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(newParent));

        Assert.Contains("Родитель не содержит это подразделение в списке дочерних", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ChildAlreadyInNewParentCollection()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var child = DomainFactory.CreateChild(parent, "Разработка", "dev");

        // Портим согласованность: ParentId обнулен, но ребенок остался
        // в коллекции дочерних у нового родителя
        child.ForceParentIdNullKeepingChild(parent);

        var exception = Assert.Throws<InvalidOperationException>(() => child.AttachToParent(parent));

        Assert.Contains("уже присутствует в списке дочерних подразделений нового родителя", exception.Message);
    }

    [Fact]
    public void Should_ReattachRootWithNoParent_When_ValidParent()
    {
        var parent = DomainFactory.CreateRoot("IT", "it");
        var orphan = DomainFactory.CreateRoot("Разработка", "dev");

        orphan.AttachToParent(parent);

        Assert.Equal("it.dev", orphan.Path.Value.Value);
        Assert.Equal((short)1, orphan.Depth);
    }

    [Fact]
    public void Should_MoveIntoOwnChildLevelOfDeeperBranch_When_AttachingToNonDescendant()
    {
        var root = DomainFactory.CreateRoot("Корень", "root");
        var branchA = DomainFactory.CreateChild(root, "Ветка A", "a");
        var branchB = DomainFactory.CreateChild(root, "Ветка B", "b");
        var leaf = DomainFactory.CreateChild(branchA, "Лист", "leaf");

        leaf.AttachToParent(branchB);

        Assert.Equal("root.b.leaf", leaf.Path.Value.Value);
        Assert.Equal((short)2, leaf.Depth);
    }

    #endregion
}
