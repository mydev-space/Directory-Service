using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Общие тесты для строковых Value Object (Name, Description, Address).
// Правила у них одинаковые: значение берет на себя NotEmptyString,
// различается только лимит длины. Конкретные классы задают лимит
// и фабричный метод, а тесты наследуются и прогоняются для каждого типа.
// Собственные кейсы каждого типа лежат в его файле:
// NameTests.cs, AddressTests.cs, DescriptionTests.cs
public abstract class StringValueTestsBase
{
    // Лимит проверяемого Value Object
    protected abstract int MaxLength { get; }

    // Фабричный метод проверяемого Value Object
    protected abstract object Create(string value);

    #region Корректные значения

    [Fact]
    public void Should_Create_When_ValidData()
    {
        var result = Create("Главное управление");

        Assert.Equal("Главное управление", ValueOf(result));
    }

    [Fact]
    public void Should_Create_When_ValueLengthEqualsMaxLength()
    {
        var value = new string('a', MaxLength);

        var result = Create(value);

        Assert.Equal(value, ValueOf(result));
    }

    [Fact]
    public void Should_Create_When_ValueLengthIsOne()
    {
        var result = Create("a");

        Assert.Equal("a", ValueOf(result));
    }

    [Theory]
    [InlineData("г. Москва, ул. Ленина, д. 1, кв. 2")]
    [InlineData("Отдел №5 (филиал)")]
    [InlineData("IT-поддержка / helpdesk")]
    [InlineData("123")]
    public void Should_KeepValueUnchanged_When_ValueContainsPunctuationAndDigits(string value)
    {
        var result = Create(value);

        Assert.Equal(value, ValueOf(result));
    }

    #endregion

    #region Нормализация значения

    [Theory]
    [InlineData("   отдел   ", "отдел")]
    [InlineData("отдел    разработки", "отдел разработки")]
    [InlineData("\tотдел\n", "отдел")]
    [InlineData(" a b c ", "a b c")]
    public void Should_StoreNormalizedValue_When_ValueHasExtraSpaces(string value, string expected)
    {
        var result = Create(value);

        Assert.Equal(expected, ValueOf(result));
    }

    #endregion

    #region Пустые значения

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("    ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Should_Throw_When_ValueIsNullOrWhitespace(string? value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Create(value!));

        Assert.Contains("Строка не может быть пустой", exception.Message);
    }

    #endregion

    #region Превышение длины

    [Fact]
    public void Should_Throw_When_ValueIsOneSymbolLongerThanMaxLength()
    {
        var value = new string('a', MaxLength + 1);

        var exception = Assert.Throws<ArgumentException>(
            () => Create(value));

        Assert.Contains($"не может быть длиннее {MaxLength} символов", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ValueIsMuchLongerThanMaxLength()
    {
        var value = new string('a', MaxLength * 3);

        Assert.Throws<ArgumentException>(() => Create(value));
    }

    [Fact]
    public void Should_Throw_When_ValueLongerThanMaxLengthBecauseOfSpaces()
    {
        // Лимит считается по нормализованной строке,
        // но пробелы между словами сохраняются и тоже тратят длину
        var word = new string('a', MaxLength);
        var value = $" {word} {word} ";

        Assert.Throws<ArgumentException>(() => Create(value));
    }

    #endregion

    #region Равенство значений

    [Fact]
    public void Should_BeEqual_When_ValuesAreEqual()
    {
        Assert.Equal(Create("отдел"), Create("отдел"));
    }

    [Fact]
    public void Should_BeEqual_When_ValuesDifferOnlyBySpaces()
    {
        Assert.Equal(Create("  отдел  разработки "), Create("отдел разработки"));
    }

    [Fact]
    public void Should_NotBeEqual_When_ValuesDiffer()
    {
        Assert.NotEqual(Create("отдел"), Create("управление"));
    }

    [Fact]
    public void Should_NotBeEqual_When_ComparedWithNull()
    {
        Assert.False(Create("отдел").Equals(null));
    }

    [Fact]
    public void Should_NotBeEqual_When_ComparedWithAnotherStringValueType()
    {
        // Значения совпадают, но типы разные — смешивать их нельзя
        Assert.False(Create("текст").Equals(new OtherStringValueProbe("текст")));
    }

    #endregion

    // Достаёт строку из Value Object, не привязываясь к конкретному типу
    private static string ValueOf(object value) =>
        ((StringValue)value!).Value.Value;

    // Другой строковый Value Object с тем же содержимым,
    // нужен для проверки, что типы не равны между собой
    private sealed record OtherStringValueProbe(string Text) : StringValue(NotEmptyStringProbe.Create(Text));

    private static class NotEmptyStringProbe
    {
        public static DirectoryService.Domain.Utilit.NotEmptyString Create(string value) =>
            DirectoryService.Domain.Utilit.NotEmptyString.Create(value, 100);
    }
}


