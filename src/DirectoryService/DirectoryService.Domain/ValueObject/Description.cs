using DirectoryService.Domain.Utilit;

namespace DirectoryService.Domain.ValueObject;

// Описание позиции
public sealed record Description : StringValue
{
    public const int maxLength = 500;

    private Description(NotEmptyString value) : base(value) { }

    public static Description Create(string value) => new(NotEmptyString.Create(value, maxLength));
}