namespace DirectoryService.Domain.ValueObject;

// Типизированный идентификатор подразделения
public sealed record DepartmentId : EntityId
{
    private DepartmentId(Guid value) : base(value, "подразделения") { }

    public static DepartmentId Create(Guid value) => new(value);

    public static DepartmentId New() => new(Guid.NewGuid());
}