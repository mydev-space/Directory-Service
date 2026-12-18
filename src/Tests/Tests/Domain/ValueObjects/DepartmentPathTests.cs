using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты пути подразделения в иерархии.
// Путь строится из псевдонимов через точку: it.marketing.sales.
// Отдельно проверяется IsAncestorOf — на нем держится защита
// от присоединения подразделения к собственному потомку
public class DepartmentPathTests
{
    private const int MaxLength = DepartmentPath.maxLength;

    private static Identifier Id(string value) => Identifier.Create(value);

    #region Create: корректные значения

    [Theory]
    [InlineData("it")]
    [InlineData("it.marketing")]
    [InlineData("it.marketing.sales")]
    [InlineData("a.b.c.d.e.f")]
    public void Should_Create_When_ValueIsValidPath(string value)
    {
        var result = DepartmentPath.Create(value);

        Assert.Equal(value, result.Value.Value);
    }

    [Fact]
    public void Should_Create_When_ValueLengthEqualsMaxLength()
    {
        // Строим валидный путь из сегментов через точку ровно на 500 символов:
        // 4 сегмента по 99 + 1 сегмент на 100 + 4 точки = 500
        var segment = new string('a', 99);
        var value = string.Join(".", segment, segment, segment, segment, new string('a', 100));

        var result = DepartmentPath.Create(value);

        Assert.Equal(MaxLength, value.Length);
        Assert.Equal(value, result.Value.Value);
    }

    [Fact]
    public void Should_Create_When_PathHasSurroundingSpaces()
    {
        var result = DepartmentPath.Create("   it.marketing   ");

        Assert.Equal("it.marketing", result.Value.Value);
    }

    #endregion

    #region Create: некорректные значения

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Should_Throw_When_ValueIsNullOrWhitespace(string? value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => DepartmentPath.Create(value!));

        Assert.Contains("Строка не может быть пустой", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_ValueIsOneSymbolLongerThanMaxLength()
    {
        var value = new string('a', MaxLength + 1);

        var exception = Assert.Throws<ArgumentException>(
            () => DepartmentPath.Create(value));

        Assert.Contains($"не может быть длиннее {MaxLength} символов", exception.Message);
    }

    [Theory]
    [InlineData("it.")]
    [InlineData(".it")]
    [InlineData("it..marketing")]
    [InlineData("it marketing")]
    [InlineData("ит.marketing")]
    public void Should_Create_When_ValueLooksSuspicious(string value)
    {
        // Фиксируем текущее поведение: формат пути не валидируется,
        // проверяется только непустота и длина. Любая строка становится путем
        var result = DepartmentPath.Create(value);

        Assert.Equal(value, result.Value.Value);
    }

    #endregion

    #region CreateRoot

    [Theory]
    [InlineData("it", "it")]
    [InlineData("marketing", "marketing")]
    [InlineData("IT", "IT")]
    public void Should_BuildPathFromIdentifier_When_CreatingRoot(string identifier, string expected)
    {
        var result = DepartmentPath.CreateRoot(Id(identifier));

        Assert.Equal(expected, result.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_IdentifierIsNullOnCreateRoot()
    {
        Assert.Throws<NullReferenceException>(() => DepartmentPath.CreateRoot(null!));
    }

    #endregion

    #region CreateChild

    [Fact]
    public void Should_AppendIdentifierWithDot_When_CreatingChild()
    {
        var parentPath = DepartmentPath.Create("it");

        var result = DepartmentPath.CreateChild(parentPath, Id("marketing"));

        Assert.Equal("it.marketing", result.Value.Value);
    }

    [Fact]
    public void Should_BuildDeepPath_When_CreatingChildFromChild()
    {
        var levelOne = DepartmentPath.CreateRoot(Id("it"));
        var levelTwo = DepartmentPath.CreateChild(levelOne, Id("marketing"));
        var levelThree = DepartmentPath.CreateChild(levelTwo, Id("sales"));

        Assert.Equal("it.marketing.sales", levelThree.Value.Value);
    }

    [Fact]
    public void Should_Throw_When_ParentPathIsNullOnCreateChild()
    {
        Assert.Throws<NullReferenceException>(() => DepartmentPath.CreateChild(null!, Id("it")));
    }

    [Fact]
    public void Should_Throw_When_IdentifierIsNullOnCreateChild()
    {
        var parentPath = DepartmentPath.Create("it");

        Assert.Throws<NullReferenceException>(() => DepartmentPath.CreateChild(parentPath, null!));
    }

    [Fact]
    public void Should_Throw_When_ResultingPathExceedsMaxLength()
    {
        // Родительский путь уже занимает почти весь лимит,
        // добавление сегмента выводит путь за 500 символов
        var parentValue = string.Join(".", new string('a', 99), new string('a', 99),
            new string('a', 99), new string('a', 99), new string('a', 99));
        var parentPath = DepartmentPath.Create(parentValue);

        var exception = Assert.Throws<ArgumentException>(
            () => DepartmentPath.CreateChild(parentPath, Id("marketing")));

        Assert.Contains("не может быть длиннее", exception.Message);
    }

    #endregion

    #region IsAncestorOf

    [Theory]
    [InlineData("it", "it.marketing")]
    [InlineData("it", "it.marketing.sales")]
    [InlineData("it.marketing", "it.marketing.sales")]
    [InlineData("a", "a.b")]
    public void Should_ReturnTrue_When_OtherIsDirectOrDeepDescendant(string ancestor, string descendant)
    {
        var result = DepartmentPath.Create(ancestor).IsAncestorOf(DepartmentPath.Create(descendant));

        Assert.True(result);
    }

    [Theory]
    [InlineData("it.marketing", "it")]
    [InlineData("it.marketing.sales", "it")]
    [InlineData("it.marketing.sales", "it.marketing")]
    public void Should_ReturnFalse_When_OtherIsParentOrHigher(string ancestor, string other)
    {
        var result = DepartmentPath.Create(ancestor).IsAncestorOf(DepartmentPath.Create(other));

        Assert.False(result);
    }

    [Theory]
    [InlineData("it", "it")]
    [InlineData("it.marketing", "it.marketing")]
    public void Should_ReturnFalse_When_PathsAreEqual(string path, string other)
    {
        // Подразделение не считается предком самого себя
        var result = DepartmentPath.Create(path).IsAncestorOf(DepartmentPath.Create(other));

        Assert.False(result);
    }

    [Theory]
    [InlineData("it", "itx")]
    [InlineData("it", "it-marketing")]
    [InlineData("it.market", "it.marketing")]
    [InlineData("sales", "it.sales")]
    public void Should_ReturnFalse_When_PathIsOnlyAPrefixButNotASegment(string ancestor, string other)
    {
        // Сравнение идет по префиксу с точкой, поэтому "it" не является
        // предком "itx" или "it-marketing"
        var result = DepartmentPath.Create(ancestor).IsAncestorOf(DepartmentPath.Create(other));

        Assert.False(result);
    }

    [Fact]
    public void Should_BeCaseSensitive_When_ComparingPaths()
    {
        // Фиксируем текущее поведение: сравнение ординальное,
        // поэтому регистр имеет значение
        var result = DepartmentPath.Create("IT").IsAncestorOf(DepartmentPath.Create("it.marketing"));

        Assert.False(result);
    }

    #endregion

    #region Равенство значений

    [Fact]
    public void Should_BeEqual_When_ValuesAreEqual()
    {
        Assert.Equal(DepartmentPath.Create("it.marketing"), DepartmentPath.Create("it.marketing"));
    }

    [Fact]
    public void Should_BeEqual_When_ValuesDifferOnlyBySpaces()
    {
        Assert.Equal(DepartmentPath.Create("  it.marketing  "), DepartmentPath.Create("it.marketing"));
    }

    [Fact]
    public void Should_NotBeEqual_When_ValuesDiffer()
    {
        Assert.NotEqual(DepartmentPath.Create("it.marketing"), DepartmentPath.Create("it.sales"));
    }

    #endregion
}
