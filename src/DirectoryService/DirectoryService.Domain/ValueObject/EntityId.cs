namespace DirectoryService.Domain.ValueObject;

// Базовый типизированный идентификатор
public abstract record EntityId
{
    public Guid Value { get; }

    protected EntityId(Guid value, string entityName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException($"Идентификатор {entityName} не может быть пустым");
        Value = value;
    }

    // sealed обязателен: без него компилятор генерирует ToString
    // в каждом производном record и формат "Guid D" теряется
    public sealed override string ToString() => Value.ToString("D");
}
