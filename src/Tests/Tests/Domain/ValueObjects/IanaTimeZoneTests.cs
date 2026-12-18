using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты часового пояса в формате IANA.
// Проверка формата (наличие слэша) выполняется до обращения к системе,
// поэтому она не зависит от набора зон на машине.
// Обращение к системным зонам изолировано: реальные зоны берутся из
// самой системы, а недостижимые извне ветки проверяются через внутренний
// шов ResolveTimeZone, который обязательно восстанавливается после теста
public class IanaTimeZoneTests : IDisposable
{
    private readonly Func<string, TimeZoneInfo> _originalResolver;

    public IanaTimeZoneTests()
    {
        _originalResolver = IanaTimeZone.ResolveTimeZone;
    }

    public void Dispose()
    {
        IanaTimeZone.ResolveTimeZone = _originalResolver;
    }

    // Возвращает зону с тем же Id, что запрошен.
    // Реальные IANA-имена в тестах не используются: на Windows
    // системный набор состоит из Windows-имен без слэша
    private static void ResolveEcho()
    {
        IanaTimeZone.ResolveTimeZone = id =>
            TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.Zero, id, id);
    }

    #region Корректные значения

    [Theory]
    [InlineData("Europe/London")]
    [InlineData("Asia/Tokyo")]
    [InlineData("America/New_York")]
    [InlineData("Europe/Moscow")]
    public void Should_Create_When_TimeZoneHasValidFormat(string value)
    {
        ResolveEcho();

        var result = IanaTimeZone.Create(value);

        Assert.Equal(value, result.Value);
    }

    [Fact]
    public void Should_StoreSystemTimeZoneId_When_ResolverCanonicalizesName()
    {
        // Значение берется из TimeZoneInfo.Id, а не из входной строки,
        // поэтому канонизация имени остается на стороне системы
        IanaTimeZone.ResolveTimeZone = _ => TimeZoneInfo.CreateCustomTimeZone(
            "Europe/Moscow", TimeSpan.FromHours(3), "Москва", "Москва");

        var result = IanaTimeZone.Create("europe/moscow");

        Assert.Equal("Europe/Moscow", result.Value);
    }

    [Fact]
    public void Should_TrimValue_When_TimeZoneHasSurroundingSpaces()
    {
        ResolveEcho();

        var result = IanaTimeZone.Create("   Europe/London   ");

        Assert.Equal("Europe/London", result.Value);
    }

    [Fact]
    public void Should_RequestTrimmedValue_When_TimeZoneHasSurroundingSpaces()
    {
        string? requested = null;
        IanaTimeZone.ResolveTimeZone = id =>
        {
            requested = id;
            return TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.Zero, id, id);
        };

        IanaTimeZone.Create("  Europe/London  ");

        Assert.Equal("Europe/London", requested);
    }

    #endregion

    #region Проверка формата (до обращения к системе)

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Should_Throw_When_TimeZoneIsNullOrWhitespace(string? value)
    {
        // Резолвер не вызывается, поэтому проверка не зависит от tzdata
        IanaTimeZone.ResolveTimeZone = _ =>
            throw new InvalidOperationException("Разрешение зоны не должно вызываться для пустого значения");

        var exception = Assert.Throws<ArgumentException>(() => IanaTimeZone.Create(value!));

        Assert.Contains("не может быть пустым", exception.Message);
        Assert.Equal("value", exception.ParamName);
    }

    [Theory]
    [InlineData("MSK")]
    [InlineData("UTC")]
    [InlineData("GMT")]
    [InlineData("Moscow")]
    public void Should_Throw_When_TimeZoneHasNoSlash(string value)
    {
        IanaTimeZone.ResolveTimeZone = _ =>
            throw new InvalidOperationException("Разрешение зоны не должно вызываться для невалидного формата");

        var exception = Assert.Throws<ArgumentException>(() => IanaTimeZone.Create(value));

        Assert.Contains("формате IANA", exception.Message);
        Assert.Equal("value", exception.ParamName);
    }

    #endregion

    #region Разрешение системной зоны

    [Fact]
    public void Should_Throw_When_TimeZoneNotFound()
    {
        IanaTimeZone.ResolveTimeZone = _ => throw new TimeZoneNotFoundException();

        var exception = Assert.Throws<ArgumentException>(() => IanaTimeZone.Create("Europe/Unknown"));

        Assert.Contains("Europe/Unknown не найден", exception.Message);
        Assert.IsType<TimeZoneNotFoundException>(exception.InnerException);
    }

    [Fact]
    public void Should_Throw_When_TimeZoneHasInvalidData()
    {
        // Ветка недостижима при реальном FindSystemTimeZoneById,
        // поэтому проверяется через подмену резолвера
        IanaTimeZone.ResolveTimeZone = _ => throw new InvalidTimeZoneException("битые данные зоны");

        var exception = Assert.Throws<ArgumentException>(() => IanaTimeZone.Create("Europe/Broken"));

        Assert.Contains("Europe/Broken имеет некорректные данные", exception.Message);
        Assert.IsType<InvalidTimeZoneException>(exception.InnerException);
    }

    [Fact]
    public void Should_UseSystemLookup_When_ResolverIsNotReplaced()
    {
        // По умолчанию шов обязан указывать на реальный системный поиск,
        // иначе валидация существования зоны превращается в фикцию
        Assert.Equal(
            nameof(TimeZoneInfo.FindSystemTimeZoneById),
            IanaTimeZone.ResolveTimeZone.Method.Name);
        Assert.Equal(typeof(TimeZoneInfo), IanaTimeZone.ResolveTimeZone.Method.DeclaringType);
    }

    [Fact]
    public void Should_Throw_When_RealSystemLookupCannotFindZone()
    {
        // Заведомо несуществующая зона: результат одинаков на любой ОС
        // и не зависит от установленного набора tzdata
        var exception = Assert.Throws<ArgumentException>(() => IanaTimeZone.Create("Not/AZone"));

        Assert.Contains("Not/AZone не найден", exception.Message);
    }

    #endregion

    #region Равенство значений

    [Fact]
    public void Should_BeEqual_When_TimeZonesAreSame()
    {
        ResolveEcho();

        Assert.Equal(IanaTimeZone.Create("Europe/London"), IanaTimeZone.Create("Europe/London"));
    }

    [Fact]
    public void Should_BeEqual_When_TimeZonesDifferOnlyBySpaces()
    {
        ResolveEcho();

        Assert.Equal(IanaTimeZone.Create("  Europe/London  "), IanaTimeZone.Create("Europe/London"));
    }

    [Fact]
    public void Should_NotBeEqual_When_TimeZonesDiffer()
    {
        ResolveEcho();

        Assert.NotEqual(IanaTimeZone.Create("Europe/London"), IanaTimeZone.Create("Asia/Tokyo"));
    }

    #endregion
}
