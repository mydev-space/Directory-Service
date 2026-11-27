namespace DirectoryService.Domain.ValueObject;

// Типизированный идентификатор локации
public sealed record LocationId : EntityId
{
    private LocationId(Guid value) : base(value, "локации") { }

    public static LocationId Create(Guid value) => new(value);

    public static LocationId New() => new(Guid.NewGuid());
}