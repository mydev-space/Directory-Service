using DirectoryService.Domain.Utilit;

namespace Tests.Domain.Utilities;

// Тесты нормализации строк. Метод используется внутри NotEmptyString,
// поэтому здесь проверяются только его собственные правила:
// обрезка пробелов по краям и схлопывание повторяющихся пробелов внутри.
public class StringUtilsTests
{
    #region Корректные значения

    [Fact]
    public void Should_ReturnSameValue_When_StringAlreadyFormatted()
    {
        var result = StringUtils.Format("Главное подразделение");

        Assert.Equal("Главное подразделение", result);
    }

    [Fact]
    public void Should_ReturnSingleWord_When_StringContainsOneWord()
    {
        var result = StringUtils.Format("Подразделение");

        Assert.Equal("Подразделение", result);
    }

    #endregion

    #region Пробелы по краям

    [Fact]
    public void Should_TrimSurroundingSpaces_When_StringHasLeadingAndTrailingSpaces()
    {
        var result = StringUtils.Format("   отдел разработки   ");

        Assert.Equal("отдел разработки", result);
    }

    [Theory]
    [InlineData("\tотдел\t", "отдел")]
    [InlineData("\nотдел\n", "отдел")]
    [InlineData(" \t \n отдел \r ", "отдел")]
    public void Should_TrimSurroundingWhitespaceOfAnyKind_When_StringHasControlCharactersAtEdges(string value, string expected)
    {
        var result = StringUtils.Format(value);

        Assert.Equal(expected, result);
    }

    #endregion

    #region Пробелы внутри строки

    [Theory]
    [InlineData("отдел   разработки", "отдел разработки")]
    [InlineData("  отдел    разработки   ", "отдел разработки")]
    [InlineData("a b  c   d    e", "a b c d e")]
    public void Should_CollapseRepeatedInnerSpaces_When_StringHasMultipleSpacesBetweenWords(string value, string expected)
    {
        var result = StringUtils.Format(value);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Should_KeepInnerTabAndNewline_When_StringHasWhitespaceThatIsNotASpace()
    {
        // Фиксируем текущее поведение: Split идет только по пробелу ' ',
        // поэтому табуляция и перевод строки внутри строки сохраняются
        var result = StringUtils.Format("отдел\tразработки\nглавный");

        Assert.Equal("отдел\tразработки\nглавный", result);
    }

    #endregion

    #region Пустые значения

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData(" \t\n ")]
    public void Should_ReturnEmptyString_When_StringIsWhitespace(string? value)
    {
        var result = StringUtils.Format(value!);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Should_ReturnEmptyString_When_ValueIsNull()
    {
        var result = StringUtils.Format(null!);

        Assert.Same(string.Empty, result);
    }

    #endregion

    #region Символы, не являющиеся пробелами

    [Theory]
    [InlineData("г. Москва, ул. Ленина, д. 1", "г. Москва, ул. Ленина, д. 1")]
    [InlineData("it-marketing_dev", "it-marketing_dev")]
    [InlineData("  123  ", "123")]
    [InlineData("  ñÑ  ", "ñÑ")]
    public void Should_KeepOtherCharactersUnchanged_When_StringContainsNonSpaceCharacters(string value, string expected)
    {
        var result = StringUtils.Format(value);

        Assert.Equal(expected, result);
    }

    #endregion
}
