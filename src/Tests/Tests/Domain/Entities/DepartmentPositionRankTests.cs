using DirectoryService.Domain.Entities;
using DirectoryService.Domain.ValueObject;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты ранга должности внутри подразделения.
// Ранг уникален среди должностей одного подразделения, при вставке
// и перемещении остальные ранги сдвигаются — дубликат возникнуть не может
public class DepartmentPositionRankTests
{
    // Возвращает список названий должностей в порядке возрастания ранга
    private static string[] RankedNames(Department department) =>
        [.. department.Positions
            .OrderBy(p => p.Rank)
            .Select(p => p.Position.Name.Value.Value)];

    private static int[] RankedValues(Department department) =>
        [.. department.Positions
            .OrderBy(p => p.Rank)
            .Select(p => p.Rank.Value)];

    #region Автоприсвоение ранга

    [Fact]
    public void Should_AssignFirstRank_When_AddingFirstPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        Assert.Equal(1, department.Positions[0].Rank.Value);
    }

    [Fact]
    public void Should_AssignSequentialRanks_When_AddingSeveralPositions()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        department.AddPosition(DomainFactory.CreatePosition("Заместитель"));
        department.AddPosition(DomainFactory.CreatePosition("Старший разработчик"));

        Assert.Equal([1, 2, 3], RankedValues(department));
    }

    [Fact]
    public void Should_AssignNextRankAfterMaximum_When_AddingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"), PositionRank.Create(5));

        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        Assert.Equal(6, department.Positions.Last(p => p.Position.Name.Value.Value == "Разработчик").Rank.Value);
    }

    #endregion

    #region Явный ранг при добавлении

    [Fact]
    public void Should_UseGivenRank_When_AddingPositionWithRank()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        department.AddPosition(DomainFactory.CreatePosition("Директор"), PositionRank.Create(1));

        Assert.Equal(1, department.Positions[0].Rank.Value);
    }

    [Fact]
    public void Should_KeepRanksUnique_When_AddingPositionWithExistingRank()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        // Вставка на первый ранг сдвигает остальных вниз
        department.AddPosition(DomainFactory.CreatePosition("Директор"), PositionRank.Create(1));

        Assert.Equal(["Директор", "Разработчик", "Аналитик"], RankedNames(department));
        Assert.Equal([1, 2, 3], RankedValues(department));
    }

    [Fact]
    public void Should_ShiftOnlyLowerRanks_When_InsertingIntoMiddle()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        department.AddPosition(DomainFactory.CreatePosition("Заместитель"));
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        department.AddPosition(DomainFactory.CreatePosition("Старший разработчик"), PositionRank.Create(2));

        Assert.Equal(["Директор", "Старший разработчик", "Заместитель", "Разработчик"], RankedNames(department));
    }

    [Fact]
    public void Should_Throw_When_RankIsNullOnAddPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        Assert.Throws<ArgumentNullException>(
            () => department.AddPosition(DomainFactory.CreatePosition("Разработчик"), null!));
    }

    [Fact]
    public void Should_Throw_When_PositionIsNullOnAddPositionWithRank()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        Assert.Throws<ArgumentNullException>(
            () => department.AddPosition(null!, PositionRank.Create(1)));
    }

    [Fact]
    public void Should_Throw_When_AddingPositionWithRankToArchivedDepartment()
    {
        var department = DomainFactory.CreateArchivedRoot("IT", "it");

        Assert.Throws<InvalidOperationException>(
            () => department.AddPosition(DomainFactory.CreatePosition("Разработчик"), PositionRank.Create(1)));
    }

    #endregion

    #region ChangePositionRank

    [Fact]
    public void Should_MovePositionUp_When_ChangingRankToLowerValue()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        department.AddPosition(DomainFactory.CreatePosition("Заместитель"));
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);

        department.ChangePositionRank(developer.Id, PositionRank.Create(1));

        Assert.Equal(["Разработчик", "Директор", "Заместитель"], RankedNames(department));
    }

    [Fact]
    public void Should_MovePositionDown_When_ChangingRankToHigherValue()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var director = DomainFactory.CreatePosition("Директор");
        department.AddPosition(director);
        department.AddPosition(DomainFactory.CreatePosition("Заместитель"));
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        department.ChangePositionRank(director.Id, PositionRank.Create(3));

        Assert.Equal(["Заместитель", "Разработчик", "Директор"], RankedNames(department));
    }

    [Fact]
    public void Should_KeepOtherRanksDense_When_MovingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        var second = DomainFactory.CreatePosition("Заместитель");
        department.AddPosition(second);
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        department.ChangePositionRank(second.Id, PositionRank.Create(3));

        Assert.Equal([1, 2, 3], RankedValues(department));
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewRankEqualsCurrent()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        department.AddPosition(developer);
        var updatedAt = department.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        department.ChangePositionRank(developer.Id, PositionRank.Create(2));

        Assert.Equal(["Директор", "Разработчик"], RankedNames(department));
        Assert.Equal(updatedAt, department.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_TouchDepartment_When_ChangingRank()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        department.ChangePositionRank(developer.Id, PositionRank.Create(2));

        Assert.True(department.EntityLifeTime.UpdatedAt > department.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_Throw_When_PositionIdIsNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        Assert.Throws<ArgumentNullException>(
            () => department.ChangePositionRank(null!, PositionRank.Create(1)));
    }

    [Fact]
    public void Should_Throw_When_NewRankIsNull()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);

        Assert.Throws<ArgumentNullException>(
            () => department.ChangePositionRank(developer.Id, null!));
    }

    [Fact]
    public void Should_Throw_When_PositionIsNotInDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.ChangePositionRank(PositionId.New(), PositionRank.Create(1)));

        Assert.Contains("Должность не добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DepartmentIsArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.Deactivate();

        Assert.Throws<InvalidOperationException>(
            () => department.ChangePositionRank(developer.Id, PositionRank.Create(2)));
    }

    [Fact]
    public void Should_Throw_When_RankExceedsNumberOfPositions()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        var exception = Assert.Throws<InvalidOperationException>(
            () => department.ChangePositionRank(developer.Id, PositionRank.Create(5)));

        Assert.Contains("не может быть больше", exception.Message);
    }

    #endregion

    #region Перемещение вверх и вниз

    [Fact]
    public void Should_SwapWithPrevious_When_MovingPositionUp()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        department.MovePositionUp(developer.Id);

        Assert.Equal(["Разработчик", "Директор", "Аналитик"], RankedNames(department));
    }

    [Fact]
    public void Should_SwapWithNext_When_MovingPositionDown()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var director = DomainFactory.CreatePosition("Директор");
        department.AddPosition(director);
        department.AddPosition(DomainFactory.CreatePosition("Заместитель"));
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        department.MovePositionDown(director.Id);

        Assert.Equal(["Заместитель", "Директор", "Разработчик"], RankedNames(department));
    }

    [Fact]
    public void Should_KeepRanksDense_When_MovingPositionUpAndDown()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        department.MovePositionUp(developer.Id);
        department.MovePositionDown(developer.Id);

        Assert.Equal([1, 2, 3], RankedValues(department));
    }

    [Fact]
    public void Should_Throw_When_MovingUpTopPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var director = DomainFactory.CreatePosition("Директор");
        department.AddPosition(director);
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        var exception = Assert.Throws<InvalidOperationException>(() => department.MovePositionUp(director.Id));

        Assert.Contains("уже имеет максимальный ранг", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_MovingDownBottomPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);

        var exception = Assert.Throws<InvalidOperationException>(() => department.MovePositionDown(developer.Id));

        Assert.Contains("уже имеет минимальный ранг", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_MovingPositionThatIsNotLinked()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        var exception = Assert.Throws<InvalidOperationException>(() => department.MovePositionUp(PositionId.New()));

        Assert.Contains("Должность не добавлена в подразделение", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_MovingUpPositionWithNullId()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<ArgumentNullException>(() => department.MovePositionUp(null!));

        Assert.Equal("positionId", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_MovingDownPositionWithNullId()
    {
        var department = DomainFactory.CreateRoot("IT", "it");

        var exception = Assert.Throws<ArgumentNullException>(() => department.MovePositionDown(null!));

        Assert.Equal("positionId", exception.ParamName);
    }

    [Fact]
    public void Should_Throw_When_MovingPositionInArchivedDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));
        department.Deactivate();

        Assert.Throws<InvalidOperationException>(() => department.MovePositionUp(developer.Id));
    }

    #endregion

    #region Удаление должности и ранги

    [Fact]
    public void Should_KeepOtherRanksUnchanged_When_RemovingPosition()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var director = DomainFactory.CreatePosition("Директор");
        department.AddPosition(director);
        var developer = DomainFactory.CreatePosition("Разработчик");
        department.AddPosition(developer);
        department.AddPosition(DomainFactory.CreatePosition("Аналитик"));

        department.RemovePosition(developer.Id);

        Assert.Equal([1, 3], RankedValues(department));
    }

    [Fact]
    public void Should_AssignFreedRankToNewPosition_When_AddingAfterRemoval()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var first = DomainFactory.CreatePosition("Директор");
        department.AddPosition(first);
        var second = DomainFactory.CreatePosition("Заместитель");
        department.AddPosition(second);
        department.RemovePosition(second.Id);

        department.AddPosition(DomainFactory.CreatePosition("Аналитик"), PositionRank.Create(2));

        Assert.Equal(["Директор", "Аналитик"], RankedNames(department));
        Assert.Equal([1, 2], RankedValues(department));
    }

    [Fact]
    public void Should_StartNumberingFromOne_When_AddingToDepartmentWithoutPositions()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddPosition(DomainFactory.CreatePosition("Директор"));
        department.RemovePosition(department.Positions[0].PositionId);

        department.AddPosition(DomainFactory.CreatePosition("Разработчик"));

        Assert.Equal(1, department.Positions[0].Rank.Value);
    }

    #endregion

    #region Ранг и уникальность в подразделении

    [Fact]
    public void Should_AllowSameRankInDifferentDepartments_When_AddingSamePosition()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        var position = DomainFactory.CreatePosition("Разработчик");

        first.AddPosition(position);
        second.AddPosition(position);

        Assert.Equal(1, first.Positions[0].Rank.Value);
        Assert.Equal(1, second.Positions[0].Rank.Value);
    }

    [Fact]
    public void Should_HaveIndependentRanksPerDepartment_When_PositionLinkedToSeveralDepartments()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        first.AddPosition(DomainFactory.CreatePosition("Директор"));
        var developer = DomainFactory.CreatePosition("Разработчик");
        first.AddPosition(developer);
        second.AddPosition(developer);

        Assert.Equal(2, developer.DepartmentPositions.Single(l => l.DepartmentId.Equals(first.Id)).Rank.Value);
        Assert.Equal(1, developer.DepartmentPositions.Single(l => l.DepartmentId.Equals(second.Id)).Rank.Value);
    }

    #endregion
}
