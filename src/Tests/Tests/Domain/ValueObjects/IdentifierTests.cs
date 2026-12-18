using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты псевдонима подразделения.
// От обычных строковых Value Object отличается дополнительным правилом:
// после нормализации разрешены только латинские буквы без пробелов,
// потому что из псевдонима строится DepartmentPath
public class IdentifierTests
{
    private const int MaxLength = Identifier.maxLength;

    #region Корректные значения

    [Theory]
    [InlineData("it")]
    [InlineData("marketing")]
    [InlineData("sales")]
    [InlineData("IT")]
    [InlineData("Marketing")]
    [InlineData("iT")]
    [InlineData("b")]
    public void Should_Create_When_ValueContainsOnlyLatinLetters(string value)
    {
        var result = Identifier.Create(value);

        Assert.Equal(value, result.Value.Value);
    }

    [Fact]
    public void Should_Create_When_ValueLengthEqualsMaxLength()
    {
        var value = new string('a', MaxLength);

        var result = Identifier.Create(value);

        Assert.Equal(value, result.Value.Value);
        Assert.Equal(MaxLength, result.Value.Value.Length);
    }

    [Fact]
    public void Should_Create_When_MaxLengthDeclaredAsFifty()
    {
        Assert.Equal(50, Identifier.maxLength);
    }

    [Fact]
    public void Should_StoreNormalizedValue_When_ValueHasSurroundingSpaces()
    {
        var result = Identifier.Create("   marketing   ");

        Assert.Equal("marketing", result.Value.Value);
    }

    #endregion

    #region Запрещенные символы

    [Theory]
    [InlineData("it1")]
    [InlineData("1")]
    [InlineData("123")]
    [InlineData("dept2024")]
    public void Should_Throw_When_ValueContainsDigits(string value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Identifier.Create(value));

        Assert.Contains("только латиницу", exception.Message);
    }

    [Theory]
    [InlineData("it-dept")]
    [InlineData("it_dept")]
    [InlineData("it.dept")]
    [InlineData("it/dept")]
    [InlineData("it:dept")]
    [InlineData("it#dept")]
    [InlineData("it+dept")]
    public void Should_Throw_When_ValueContainsPunctuation(string value)
    {
        Assert.Throws<ArgumentException>(() => Identifier.Create(value));
    }

    [Theory]
    [InlineData("ит")]
    [InlineData("отдел")]
    [InlineData("ит-marketing")]
    [InlineData("_marketing")]
    public void Should_Throw_When_ValueContainsNonLatinLetters(string value)
    {
        Assert.Throws<ArgumentException>(() => Identifier.Create(value));
    }

    [Fact]
    public void Should_Throw_When_ValueContainsInnerSpace()
    {
        // Нормализация оставляет один пробел между словами,
        // а пробел не входит в разрешенный набор символов
        var exception = Assert.Throws<ArgumentException>(
            () => Identifier.Create("it dept"));

        Assert.Contains("только латиницу", exception.Message);
    }

    [Theory]
    [InlineData("it\tdept")]
    [InlineData("it\ndept")]
    [InlineData("it\rdept")]
    public void Should_Throw_When_ValueContainsInnerTabOrNewline(string value)
    {
        // Пробелы вокруг обрезаются, а внутренние табуляция
        // и перевод строки остаются и ломают проверку латиницы
        Assert.Throws<ArgumentException>(() => Identifier.Create(value));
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
    public void Should_Throw_When_ValueIsNullOrWhitespace(string? value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Identifier.Create(value!));

        Assert.Contains("Строка не может быть пустой", exception.Message);
    }

    #endregion

    #region Превышение длины

    [Fact]
    public void Should_Throw_When_ValueIsOneSymbolLongerThanMaxLength()
    {
        var value = new string('a', MaxLength + 1);

        var exception = Assert.Throws<ArgumentException>(
            () => Identifier.Create(value));

        Assert.Contains($"не может быть длиннее {MaxLength} символов", exception.Message);
    }

    [Fact]
    public void Should_CheckLengthBeforeLatinLetters_When_ValueIsLongAndNotLatin()
    {
        // Проверка длины выполняется в NotEmptyString раньше проверки латиницы,
        // поэтому сообщение именно про длину
        var value = new string('о', MaxLength + 10);

        var exception = Assert.Throws<ArgumentException>(
            () => Identifier.Create(value));

        Assert.Contains("не может быть длиннее", exception.Message);
    }

    #endregion

    #region Равенство значений

    [Fact]
    public void Should_BeEqual_When_ValuesDifferOnlyBySpaces()
    {
        Assert.Equal(Identifier.Create("  it  "), Identifier.Create("it"));
    }

    [Fact]
    public void Should_NotBeEqual_When_LettersCaseDiffers()
    {
        // Регистр сохраняется, "IT" и "it" дают разные DepartmentPath
        Assert.NotEqual(Identifier.Create("IT"), Identifier.Create("it"));
    }

    [Fact]
    public void Should_NotBeEqual_When_ValuesDiffer()
    {
        Assert.NotEqual(Identifier.Create("it"), Identifier.Create("hr"));
    }

    #endregion
}
