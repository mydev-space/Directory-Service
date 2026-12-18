using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.ValueObjects;

// Тесты адреса локации.
// Общие для строковых Value Object проверки наследуются из
// StringValueTestsBase и прогоняются для Address отдельно.
// Здесь — собственные кейсы адреса: реальные адресные строки
// с цифрами и знаками препинания, лимит в 200 символов
public sealed class AddressTests : StringValueTestsBase
{
    private const int Limit = 200;

    protected override int MaxLength => Address.maxLength;

    protected override object Create(string value) => Address.Create(value);

    #region Корректные адреса

    [Theory]
    [InlineData("г. Москва, ул. Тестовая, д. 1")]
    [InlineData("Москва")]
    [InlineData("New York, 5th Avenue 1")]
    [InlineData("г. Санкт-Петербург, наб. реки Фонтанки, д. 20, лит. А")]
    [InlineData("125008, г. Москва, Ленинградский пр-т, д. 39, стр. 80")]
    [InlineData("г. Уфа, ул. Ленина, д. 5, кв. 12")]
    public void Should_Create_When_AddressIsValid(string validAddress)
    {
        var address = Address.Create(validAddress);

        Assert.Equal(validAddress, address.Value.Value);
    }

    [Fact]
    public void Should_LimitAddressTo200Characters_When_MaxLengthDeclared()
    {
        Assert.Equal(Limit, Address.maxLength);
    }

    #endregion

    #region Равенство адресов

    [Fact]
    public void Should_NotBeEqual_When_AddressesDifferByHouseNumber()
    {
        Assert.NotEqual(
            Address.Create("г. Москва, ул. Ленина, д. 1"),
            Address.Create("г. Москва, ул. Ленина, д. 2"));
    }

    [Fact]
    public void Should_NotBeEqual_When_AddressComparedWithIdenticalName()
    {
        // Одинаковое содержимое, но другой Value Object — адреса и названия
        // не должны взаимозаменяться
        Assert.False(Address.Create("Москва").Equals(Name.Create("Москва")));
    }

    #endregion
}
