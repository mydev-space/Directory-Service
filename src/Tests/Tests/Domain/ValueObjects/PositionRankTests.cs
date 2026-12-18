using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты ранга должности внутри подразделения.
// Ранг — целое число: 1 самый престижный (директор), дальше по убыванию
// значимости. Верхняя граница задана, чтобы отсеять опечатки и случайные
// большие значения при загрузке из БД
public class PositionRankTests
{
    #region Корректные значения

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(50)]
    public void Should_Create_When_ValueIsInRange(int value)
    {
        var result = PositionRank.Create(value);

        Assert.Equal(value, result.Value);
    }

    [Fact]
    public void Should_Create_When_ValueIsMinimum()
    {
        var result = PositionRank.Create(PositionRank.MinValue);

        Assert.Equal(1, result.Value);
    }

    [Fact]
    public void Should_Create_When_ValueIsMaximum()
    {
        var result = PositionRank.Create(PositionRank.MaxValue);

        Assert.Equal(999, result.Value);
    }

    #endregion

    #region Некорректные значения

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(int.MinValue)]
    public void Should_Throw_When_ValueIsBelowMinimum(int value)
    {
        var exception = Assert.Throws<ArgumentException>(() => PositionRank.Create(value));

        Assert.Contains("не может быть меньше", exception.Message);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(1001)]
    [InlineData(int.MaxValue)]
    public void Should_Throw_When_ValueIsAboveMaximum(int value)
    {
        var exception = Assert.Throws<ArgumentException>(() => PositionRank.Create(value));

        Assert.Contains("не может быть больше", exception.Message);
    }

    #endregion

    #region Сравнение рангов

    [Fact]
    public void Should_BeEqual_When_ValuesAreEqual()
    {
        Assert.Equal(PositionRank.Create(5), PositionRank.Create(5));
    }

    [Fact]
    public void Should_NotBeEqual_When_ValuesDiffer()
    {
        Assert.NotEqual(PositionRank.Create(1), PositionRank.Create(2));
    }

    [Fact]
    public void Should_BeLess_When_ComparingHigherAndLowerRank()
    {
        // Ранг 1 престижнее ранга 2, поэтому сравнение идёт по числовому значению
        Assert.True(PositionRank.Create(1).CompareTo(PositionRank.Create(2)) < 0);
    }

    [Fact]
    public void Should_BeGreater_When_ComparingLowerAndHigherRank()
    {
        Assert.True(PositionRank.Create(3).CompareTo(PositionRank.Create(2)) > 0);
    }

    [Fact]
    public void Should_BeZero_When_ComparingEqualRanks()
    {
        Assert.Equal(0, PositionRank.Create(4).CompareTo(PositionRank.Create(4)));
    }

    [Fact]
    public void Should_BeGreaterThanNull_When_ComparingWithNull()
    {
        // Любой ранг больше отсутствующего значения
        Assert.True(PositionRank.Create(1).CompareTo(null!) > 0);
    }

    #endregion

    #region Представление

    [Fact]
    public void Should_ReturnNumberAsText_When_ToString()
    {
        Assert.Equal("7", PositionRank.Create(7).ToString());
    }

    #endregion
}
