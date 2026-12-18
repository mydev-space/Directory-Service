using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты названия (локации, подразделения, должности).
// Общие для строковых Value Object проверки (пустая строка, нормализация
// пробелов, превышение лимита, равенство) наследуются из StringValueTestsBase
// и прогоняются для Name отдельно. Здесь — собственные кейсы названия:
// живые названия городов и подразделений, лимит в 100 символов
public sealed class NameTests : StringValueTestsBase
{
    private const int Limit = 100;

    protected override int MaxLength => Name.maxLength;

    protected override object Create(string value) => Name.Create(value);

    #region Корректные названия

    [Theory]
    [InlineData("Москва")]
    [InlineData("New York")]
    [InlineData("Санкт-Петербург")]
    [InlineData("Отдел разработки")]
    [InlineData("Бухгалтерия №2")]
    public void Should_Create_When_NameIsValid(string validName)
    {
        var name = Name.Create(validName);

        Assert.Equal(validName, name.Value.Value);
    }

    [Fact]
    public void Should_LimitNameTo100Characters_When_MaxLengthDeclared()
    {
        Assert.Equal(Limit, Name.maxLength);
    }

    #endregion

    #region Равенство названий

    [Fact]
    public void Should_NotBeEqual_When_NamesDifferByLetterCase()
    {
        // Регистр различает названия, поэтому «Москва» и «москва» — разные значения
        Assert.NotEqual(Name.Create("Москва"), Name.Create("москва"));
    }

    [Fact]
    public void Should_NotBeEqual_When_ComparedWithRawString()
    {
        Assert.False(Name.Create("Москва").Equals("Москва"));
    }

    #endregion
}
