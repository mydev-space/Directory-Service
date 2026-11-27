namespace DirectoryService.Domain.ValueObject;

// Типизированный идентификатор позиции
public sealed record PositionId : EntityId
{
    private PositionId(Guid value) : base(value, "позиции") { }

    public static PositionId Create(Guid value) => new(value);

    public static PositionId New() => new(Guid.NewGuid());
}
