using DirectoryService.Domain.Utilit;

namespace DirectoryService.Domain.ValueObject;

// Базовый строковой value object
public abstract record StringValue
{
    public NotEmptyString Value { get; }

    protected StringValue(NotEmptyString value) => Value = value;
}
