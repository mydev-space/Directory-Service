using DirectoryService.Domain.Utilit;

namespace Tests.Domain.Utilities;

// Тесты общего объекта для непустых строк.
// Через него проходят все строковые Value Object, поэтому здесь
// проверяются три правила: запрет пустых значений, нормализация пробелов
// и ограничение длины уже нормализованной строки.
public class NotEmptyStringTests
{
    private const int DefaultMaxLength = 50;

    #region Корректные значения

    [Fact]
    public void Should_CreateWithSameValue_When_ValidString()
    {
        var result = NotEmptyString.Create("отдел разработки", DefaultMaxLength);

        Assert.Equal("отдел разработки", result.Value);
    }

    [Fact]
    public void Should_Create_When_ValueLengthEqualsMaxLength()
    {
        var value = new string('a', DefaultMaxLength);

        var result = NotEmptyString.Create(value, DefaultMaxLength);

        Assert.Equal(value, result.Value);
        Assert.Equal(DefaultMaxLength, result.Value.Length);
    }

    [Fact]
    public void Should_Create_When_MaxLengthIsGreaterThanValueLength()
    {
        var result = NotEmptyString.Create("a", DefaultMaxLength);

        Assert.Equal("a", result.Value);
    }

    #endregion

    #region Нормализация значения

    [Theory]
    [InlineData("  отдел  ", "отдел")]
    [InlineData("отдел   разработки", "отдел разработки")]
    [InlineData("  отдел    разработки  ", "отдел разработки")]
    [InlineData("\tотдел\n", "отдел")]
    public void Should_StoreFormattedValue_When_StringHasExtraSpaces(string value, string expected)
    {
        var result = NotEmptyString.Create(value, DefaultMaxLength);

        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void Should_CheckLengthAfterFormatting_When_OriginalStringHasExtraSpaces()
    {
        // Исходная строка длиннее лимита из-за пробелов,
        // но после нормализации укладывается в лимит
        var value = "   abc   ";

        var result = NotEmptyString.Create(value, maxLength: 3);

        Assert.Equal("abc", result.Value);
    }

    [Fact]
    public void Should_Throw_When_FormattedValueLongerThanMaxLengthEvenIfOriginalLooksShorter()
    {
        // Нормализация схлопывает пробелы, но не удаляет их полностью:
        // " a b " превращается в "a b" и не влезает в лимит 2
        var exception = Assert.Throws<ArgumentException>(
            () => NotEmptyString.Create(" a b ", maxLength: 2));

        Assert.Contains("не может быть длиннее 2 символов", exception.Message);
    }

    #endregion

    #region Превышение длины

    [Fact]
    public void Should_Throw_When_ValueLongerThanMaxLength()
    {
        var value = new string('a', DefaultMaxLength + 1);

        var exception = Assert.Throws<ArgumentException>(
            () => NotEmptyString.Create(value, DefaultMaxLength));

        Assert.Contains($"не может быть длиннее {DefaultMaxLength} символов", exception.Message);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(500)]
    public void Should_Throw_When_ValueLengthExceedsAnyMaxLength(int maxLength)
    {
        var value = new string('a', maxLength + 1);

        Assert.Throws<ArgumentException>(() => NotEmptyString.Create(value, maxLength));
    }

    #endregion

    #region Пустые значения

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData(" \t\n ")]
    public void Should_Throw_When_ValueIsNullOrWhitespace(string? value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => NotEmptyString.Create(value!, DefaultMaxLength));

        Assert.Contains("Строка не может быть пустой", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ValueConsistsOfSpacesAndExceedsMaxLength()
    {
        // Пустая строка отклоняется раньше проверки длины
        var value = new string(' ', DefaultMaxLength + 10);

        Assert.Throws<ArgumentException>(() => NotEmptyString.Create(value, DefaultMaxLength));
    }

    #endregion

    #region Границы параметра maxLength

    [Fact]
    public void Should_Throw_When_MaxLengthIsZeroAndValueIsNotEmpty()
    {
        // Фиксируем текущее поведение: проверки maxLength > 0 нет,
        // поэтому любая непустая строка оказывается "длиннее" лимита
        Assert.Throws<ArgumentException>(
            () => NotEmptyString.Create("a", maxLength: 0));
    }

    [Fact]
    public void Should_Throw_When_MaxLengthIsNegative()
    {
        Assert.Throws<ArgumentException>(
            () => NotEmptyString.Create("a", maxLength: -1));
    }

    #endregion

    #region Значение объекта

    [Fact]
    public void Should_BeEqual_When_ValuesAreEqualAfterFormatting()
    {
        var first = NotEmptyString.Create("  отдел  ", DefaultMaxLength);
        var second = NotEmptyString.Create("отдел", DefaultMaxLength);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Should_NotBeEqual_When_ValuesDiffer()
    {
        var first = NotEmptyString.Create("отдел", DefaultMaxLength);
        var second = NotEmptyString.Create("управление", DefaultMaxLength);

        Assert.NotEqual(first, second);
    }

    #endregion
}
