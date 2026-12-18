using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Общие тесты типизированных идентификаторов (DepartmentId, LocationId, PositionId).
// Правила у них одинаковые и живут в базовом EntityId: запрет пустого Guid,
// формат строкового представления и сравнение по значению.
// Различается только имя сущности в сообщении об ошибке
public abstract class EntityIdTestsBase
{
    protected static readonly Guid SampleGuid = Guid.Parse("11111111-2222-3333-4444-555555555555");

    // Имя сущности в тексте ошибки ("подразделения", "локации", "позиции")
    protected abstract string EntityName { get; }

    protected abstract EntityId Create(Guid value);

    protected abstract EntityId CreateNew();

    #region Корректные значения

    [Fact]
    public void Should_StoreGivenGuid_When_CreateWithNonEmptyGuid()
    {
        var result = Create(SampleGuid);

        Assert.Equal(SampleGuid, result.Value);
    }

    [Fact]
    public void Should_CreateNonEmptyGuid_When_CreateNew()
    {
        var result = CreateNew();

        Assert.NotEqual(Guid.Empty, result.Value);
    }

    [Fact]
    public void Should_CreateManyDifferentValues_When_CreateNewCalledManyTimes()
    {
        var values = Enumerable.Range(0, 100).Select(_ => CreateNew().Value).ToList();

        Assert.Equal(100, values.Distinct().Count());
    }

    #endregion

    #region Пустой идентификатор

    [Fact]
    public void Should_Throw_When_GuidIsEmpty()
    {
        var exception = Assert.Throws<ArgumentException>(() => Create(Guid.Empty));

        Assert.Contains($"Идентификатор {EntityName} не может быть пустым", exception.Message);
    }

    #endregion

    #region Строковое представление

    [Fact]
    public void Should_ReturnGuidInDFormat_When_ToString()
    {
        var result = Create(SampleGuid);

        Assert.Equal("11111111-2222-3333-4444-555555555555", result.ToString());
    }

    [Fact]
    public void Should_ReturnSameStringAsGuidDFormat_When_ToString()
    {
        var guid = Guid.NewGuid();

        var result = Create(guid);

        Assert.Equal(guid.ToString("D"), result.ToString());
    }

    #endregion

    #region Равенство значений

    [Fact]
    public void Should_BeEqual_When_GuidValuesAreEqual()
    {
        Assert.Equal(Create(SampleGuid), Create(SampleGuid));
    }

    [Fact]
    public void Should_NotBeEqual_When_GuidValuesDiffer()
    {
        Assert.NotEqual(Create(SampleGuid), Create(Guid.NewGuid()));
    }

    [Fact]
    public void Should_NotBeEqual_When_ComparedWithRawGuid()
    {
        // Guid сам по себе не равен типизированному идентификатору,
        // неяжного приведения здесь нет
        Assert.False(Create(SampleGuid).Equals(SampleGuid));
    }

    #endregion
}

public sealed class DepartmentIdTests : EntityIdTestsBase
{
    protected override string EntityName => "подразделения";

    protected override EntityId Create(Guid value) => DepartmentId.Create(value);

    protected override EntityId CreateNew() => DepartmentId.New();

    [Fact]
    public void Should_ReturnDepartmentIdType_When_Created()
    {
        Assert.IsType<DepartmentId>(DepartmentId.New());
    }

    [Fact]
    public void Should_Create_When_GuidIsNotSequentialButValid()
    {
        var guid = Guid.Parse("00000000-0000-0000-0000-000000000001");

        var result = DepartmentId.Create(guid);

        Assert.Equal(guid, result.Value);
    }

}

public sealed class LocationIdTests : EntityIdTestsBase
{
    protected override string EntityName => "локации";

    protected override EntityId Create(Guid value) => LocationId.Create(value);

    protected override EntityId CreateNew() => LocationId.New();

    [Fact]
    public void Should_ReturnLocationIdType_When_Created()
    {
        Assert.IsType<LocationId>(LocationId.New());
    }

    [Fact]
    public void Should_Create_When_GuidIsNotSequentialButValid()
    {
        var guid = Guid.Parse("00000000-0000-0000-0000-000000000001");

        var result = LocationId.Create(guid);

        Assert.Equal(guid, result.Value);
    }

}

public sealed class PositionIdTests : EntityIdTestsBase
{
    protected override string EntityName => "позиции";

    protected override EntityId Create(Guid value) => PositionId.Create(value);

    protected override EntityId CreateNew() => PositionId.New();

    [Fact]
    public void Should_ReturnPositionIdType_When_Created()
    {
        Assert.IsType<PositionId>(PositionId.New());
    }

    [Fact]
    public void Should_Create_When_GuidIsNotSequentialButValid()
    {
        var guid = Guid.Parse("00000000-0000-0000-0000-000000000001");

        var result = PositionId.Create(guid);

        Assert.Equal(guid, result.Value);
    }

}

// Типизация идентификаторов — главная причина, почему они не могут быть
// простым Guid: код не должен перепутать идентификаторы разных сущностей
public class TypedIdIsolationTests
{
    private static readonly Guid SameGuid = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Fact]
    public void Should_NotBeEqual_When_DepartmentIdAndLocationIdHaveSameGuid()
    {
        Assert.False(DepartmentId.Create(SameGuid).Equals(LocationId.Create(SameGuid)));
    }

    [Fact]
    public void Should_NotBeEqual_When_DepartmentIdAndPositionIdHaveSameGuid()
    {
        Assert.False(DepartmentId.Create(SameGuid).Equals(PositionId.Create(SameGuid)));
    }

    [Fact]
    public void Should_NotBeEqual_When_LocationIdAndPositionIdHaveSameGuid()
    {
        Assert.False(LocationId.Create(SameGuid).Equals(PositionId.Create(SameGuid)));
    }

    [Fact]
    public void Should_HaveSameStringRepresentation_When_DifferentTypesHaveSameGuid()
    {
        // Строковое представление одинаковое, поэтому в БД и логах
        // идентификаторы разных типов неотличимы — различает их только тип
        Assert.Equal(
            DepartmentId.Create(SameGuid).ToString(),
            LocationId.Create(SameGuid).ToString());
    }

}
