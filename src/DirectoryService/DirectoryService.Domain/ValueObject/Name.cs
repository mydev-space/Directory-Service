using DirectoryService.Domain.Utilit;

namespace DirectoryService.Domain.ValueObject;

// Название (подразделения, локации, позиции)
public sealed record Name : StringValue
{
    public const int maxLength = 100;

    private Name(NotEmptyString value) : base(value) { }

    public static Name Create(string value) => new(NotEmptyString.Create(value, maxLength));
}