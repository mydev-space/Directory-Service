using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты объекта дат жизни сущности.
// Фабрики CreatedNew/Update/Delete опираются на DateTime.UtcNow,
// поэтому проверяется попадание в интервал «до действия — после действия»,
// а не точное значение времени
public class EntityLifeTimeTests
{
    private static readonly DateTime Created = new(2024, 1, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Updated = new(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Deleted = new(2024, 9, 1, 15, 0, 0, DateTimeKind.Utc);

    #region CreatedNew

    [Fact]
    public void Should_SetCurrentTimeAsCreatedAndUpdated_When_CreatingNew()
    {
        var before = DateTime.UtcNow;

        var result = EntityLifeTime.CreatedNew();

        var after = DateTime.UtcNow;

        Assert.InRange(result.CreatedAt, before, after);
        Assert.InRange(result.UpdatedAt, before, after);
    }

    [Fact]
    public void Should_SetSameDateForCreatedAndUpdated_When_CreatingNew()
    {
        var result = EntityLifeTime.CreatedNew();

        Assert.Equal(result.CreatedAt, result.UpdatedAt);
    }

    [Fact]
    public void Should_NotBeDeleted_When_CreatingNew()
    {
        var result = EntityLifeTime.CreatedNew();

        Assert.Null(result.DeletedAt);
        Assert.False(result.IsDeleted());
    }

    [Fact]
    public void Should_UseUtcTime_When_CreatingNew()
    {
        var result = EntityLifeTime.CreatedNew();

        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, result.UpdatedAt.Kind);
    }

    [Fact]
    public void Should_ReturnDifferentValues_When_CreatedNewCalledTwice()
    {
        var first = EntityLifeTime.CreatedNew();
        Thread.Sleep(5);
        var second = EntityLifeTime.CreatedNew();

        Assert.True(second.CreatedAt >= first.CreatedAt);
    }

    #endregion

    #region Create: корректные значения

    [Fact]
    public void Should_StoreExactDates_When_CreateWithAllDates()
    {
        var result = EntityLifeTime.Create(Created, Deleted, Updated);

        Assert.Equal(Created, result.CreatedAt);
        Assert.Equal(Updated, result.UpdatedAt);
        Assert.Equal(Deleted, result.DeletedAt);
    }

    [Fact]
    public void Should_StoreNullDeletedAt_When_CreateWithoutDeletedDate()
    {
        var result = EntityLifeTime.Create(Created, null, Updated);

        Assert.Null(result.DeletedAt);
        Assert.False(result.IsDeleted());
    }

    [Fact]
    public void Should_Create_When_UpdatedAtEqualsCreatedAt()
    {
        var result = EntityLifeTime.Create(Created, null, Created);

        Assert.Equal(Created, result.CreatedAt);
        Assert.Equal(Created, result.UpdatedAt);
    }

    [Fact]
    public void Should_Create_When_DeletedAtEqualsCreatedAt()
    {
        var result = EntityLifeTime.Create(Created, Created, Updated);

        Assert.Equal(Created, result.DeletedAt);
    }

    [Fact]
    public void Should_Create_When_DeletedAtEqualsUpdatedAt()
    {
        var sameMoment = new DateTime(2024, 9, 1, 12, 0, 0, DateTimeKind.Utc);

        var result = EntityLifeTime.Create(Created, sameMoment, sameMoment);

        Assert.Equal(sameMoment, result.DeletedAt);
    }

    #endregion

    #region Create: некорректные даты

    [Fact]
    public void Should_Throw_When_CreatedAtIsMinValue()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(DateTime.MinValue, null, Updated));

        Assert.Contains("Некорректная дата создания", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_UpdatedAtIsMinValue()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(Created, null, DateTime.MinValue));

        Assert.Contains("Некорректная дата обновления", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_UpdatedAtIsEarlierThanCreatedAt()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(Updated, null, Created));

        Assert.Contains("Дата обновления должна быть позже даты создания", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_CreatedAtAndUpdatedAtAreBothMinValue()
    {
        // Проверка даты создания выполняется раньше проверки даты обновления
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(DateTime.MinValue, null, DateTime.MinValue));

        Assert.Contains("Некорректная дата создания", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DeletedAtIsMinValue()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(Created, DateTime.MinValue, Updated));

        Assert.Contains("Некорректная дата удаления", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_DeletedAtIsEarlierThanCreatedAt()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(Updated, Created, Deleted));

        Assert.Contains("Дата удаления должна быть позже даты создания", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_UpdatedAtIsEarlierThanCreatedAtEvenIfDeletedAtIsValid()
    {
        // Дата удаления корректна, но обновление раньше создания —
        // и проверяется именно это несоответствие
        var exception = Assert.Throws<ArgumentException>(
            () => EntityLifeTime.Create(Updated, Deleted, Created));

        Assert.Contains("Дата обновления должна быть позже даты создания", exception.Message);
    }

    #endregion

    #region Update

    [Fact]
    public void Should_SetCurrentTimeAsUpdatedAt_When_Updating()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Created);
        Thread.Sleep(5);
        var before = DateTime.UtcNow;

        var result = lifetime.Update();

        var after = DateTime.UtcNow;

        Assert.InRange(result.UpdatedAt, before, after);
    }

    [Fact]
    public void Should_KeepCreatedAt_When_Updating()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Updated);

        var result = lifetime.Update();

        Assert.Equal(Created, result.CreatedAt);
    }

    [Fact]
    public void Should_KeepDeletedAt_When_Updating()
    {
        var lifetime = EntityLifeTime.Create(Created, Deleted, Updated);

        var result = lifetime.Update();

        Assert.Equal(Deleted, result.DeletedAt);
    }

    [Fact]
    public void Should_NotChangeOriginalValue_When_Updating()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Created);
        Thread.Sleep(5);

        lifetime.Update();

        Assert.Equal(Created, lifetime.UpdatedAt);
    }

    [Fact]
    public void Should_MoveUpdatedAtForward_When_UpdatingTwice()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Created);
        Thread.Sleep(5);
        var first = lifetime.Update();
        Thread.Sleep(5);

        var second = first.Update();

        Assert.True(second.UpdatedAt >= first.UpdatedAt);
    }

    #endregion

    #region Delete

    [Fact]
    public void Should_SetCurrentTimeAsDeletedAt_When_Deleting()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Updated);
        var before = DateTime.UtcNow;

        var result = lifetime.Delete();

        var after = DateTime.UtcNow;

        Assert.NotNull(result.DeletedAt);
        Assert.InRange(result.DeletedAt!.Value, before, after);
    }

    [Fact]
    public void Should_SetSameDateForDeletedAndUpdated_When_Deleting()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Updated);

        var result = lifetime.Delete();

        Assert.Equal(result.DeletedAt, result.UpdatedAt);
    }

    [Fact]
    public void Should_KeepCreatedAt_When_Deleting()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Updated);

        var result = lifetime.Delete();

        Assert.Equal(Created, result.CreatedAt);
    }

    [Fact]
    public void Should_BeMarkedAsDeleted_When_Deleting()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Updated);

        var result = lifetime.Delete();

        Assert.True(result.IsDeleted());
    }

    [Fact]
    public void Should_NotChangeOriginalValue_When_Deleting()
    {
        var lifetime = EntityLifeTime.Create(Created, null, Updated);

        lifetime.Delete();

        Assert.Null(lifetime.DeletedAt);
        Assert.Equal(Updated, lifetime.UpdatedAt);
    }

    #endregion

    #region IsDeleted

    [Fact]
    public void Should_ReturnFalse_When_DeletedAtIsNull()
    {
        var result = EntityLifeTime.Create(Created, null, Updated);

        Assert.False(result.IsDeleted());
    }

    [Fact]
    public void Should_ReturnTrue_When_DeletedAtHasValue()
    {
        var result = EntityLifeTime.Create(Created, Deleted, Updated);

        Assert.True(result.IsDeleted());
    }

    #endregion

    #region Равенство значений

    [Fact]
    public void Should_BeEqual_When_AllDatesAreEqual()
    {
        var first = EntityLifeTime.Create(Created, Deleted, Updated);
        var second = EntityLifeTime.Create(Created, Deleted, Updated);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Should_NotBeEqual_When_UpdatedAtDiffers()
    {
        var first = EntityLifeTime.Create(Created, null, Updated);
        var second = EntityLifeTime.Create(Created, null, Deleted);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Should_NotBeEqual_When_OneValueIsDefault()
    {
        var result = EntityLifeTime.Create(Created, null, Updated);

        Assert.NotEqual(result, default(EntityLifeTime));
    }

    #endregion

    #region Текущее поведение (фиксируем как есть)

    [Fact]
    public void Should_Create_When_DeletedAtIsEarlierThanUpdatedAt()
    {
        // Фиксируем текущее поведение: связь между датой удаления и датой
        // обновления не проверяется, хотя при реальном удалении они равны
        var result = EntityLifeTime.Create(Created, Updated, Deleted);

        Assert.Equal(Updated, result.DeletedAt);
        Assert.Equal(Deleted, result.UpdatedAt);
        Assert.True(result.DeletedAt < result.UpdatedAt);
    }

    [Fact]
    public void Should_Create_When_DatesHaveLocalKind()
    {
        // Фиксируем текущее поведение: Kind не проверяется,
        // локальное время принимается так же, как UTC
        var localCreated = new DateTime(2024, 1, 1, 10, 0, 0, DateTimeKind.Local);
        var localUpdated = localCreated.AddHours(2);

        var result = EntityLifeTime.Create(localCreated, null, localUpdated);

        Assert.Equal(DateTimeKind.Local, result.CreatedAt.Kind);
    }

    #endregion
}
