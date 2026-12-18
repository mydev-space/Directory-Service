using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты описания должности.
// Общие для строковых Value Object проверки наследуются из
// StringValueTestsBase и прогоняются для Description отдельно.
// Здесь — собственные кейсы описания: длинные текстовые описания,
// многоточия и переносы, лимит в 500 символов
public sealed class DescriptionTests : StringValueTestsBase
{
    private const int Limit = 500;

    protected override int MaxLength => Description.maxLength;

    protected override object Create(string value) => Description.Create(value);

    #region Корректные описания

    [Theory]
    [InlineData("Разрабатывает серверные сервисы")]
    [InlineData("Ведёт документооборот подразделения")]
    [InlineData("Руководит командой из 5 человек")]
    [InlineData("Старший специалист (высшая категория)")]
    public void Should_Create_When_DescriptionIsValid(string validDescription)
    {
        var description = Description.Create(validDescription);

        Assert.Equal(validDescription, description.Value.Value);
    }

    [Fact]
    public void Should_LimitDescriptionTo500Characters_When_MaxLengthDeclared()
    {
        Assert.Equal(Limit, Description.maxLength);
    }

    [Fact]
    public void Should_KeepSentencePunctuation_When_DescriptionIsMultiSentence()
    {
        const string validDescription = "Пишет код. Проводит код-ревью; наставляет junior-разработчиков.";

        var description = Description.Create(validDescription);

        Assert.Equal(validDescription, description.Value.Value);
    }

    #endregion

    #region Равенство описаний

    [Fact]
    public void Should_NotBeEqual_When_DescriptionsDifferByText()
    {
        Assert.NotEqual(
            Description.Create("Пишет код"),
            Description.Create("Тестирует код"));
    }

    [Fact]
    public void Should_NotBeEqual_When_DescriptionComparedWithIdenticalName()
    {
        // Одинаковое содержимое, но другой Value Object — описание и название
        // не должны взаимозаменяться
        Assert.False(Description.Create("Разработчик").Equals(Name.Create("Разработчик")));
    }

    #endregion
}
