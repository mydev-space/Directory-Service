using DirectoryService.Domain.Utilit;

namespace DirectoryService.Domain.ValueObject;

// Адрес локации
public sealed record Address : StringValue
{
    public const int maxLength = 200;

    private Address(NotEmptyString value) : base(value) { }

    public static Address Create(string value) => new(NotEmptyString.Create(value, maxLength));
}