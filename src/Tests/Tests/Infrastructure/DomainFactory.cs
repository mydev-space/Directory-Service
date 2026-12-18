using DirectoryService.Domain.Entities;
using DirectoryService.Domain.ValueObject;
using AddressValue = DirectoryService.Domain.ValueObject.Address;
using DescriptionValue = DirectoryService.Domain.ValueObject.Description;
using IdentifierValue = DirectoryService.Domain.ValueObject.Identifier;
using NameValue = DirectoryService.Domain.ValueObject.Name;

namespace Tests.Infrastructure;

// Помогает быстро создавать корректные объекты для тестов,
// не повторяя одни и те же строки в каждом тестовом методе.
// Методы называются с префиксом Create, чтобы не совпадать
// с именами типов DirectoryService.Domain
public static class DomainFactory
{
    public const string DefaultTimeZone = "Europe/Moscow";

    public static NameValue CreateName(string value = "Тестовое подразделение") => NameValue.Create(value);

    public static IdentifierValue CreateIdentifier(string value = "test") => IdentifierValue.Create(value);

    public static DescriptionValue CreateDescription(string value = "Тестовое описание") => DescriptionValue.Create(value);

    public static AddressValue CreateAddress(string value = "г. Москва, ул. Тестовая, д. 1") => AddressValue.Create(value);

    // Набор системных часовых поясов на Windows состоит из Windows-имен без слэша,
    // поэтому реальный IANA-идентификатор не резолвится. Часовой пояс нужен тестам
    // только как корректный Value Object, поэтому он строится через тестовый шов
    // и шов сразу возвращается на место
    public static IanaTimeZone CreateTimeZone(string value = DefaultTimeZone)
    {
        var original = IanaTimeZone.ResolveTimeZone;
        try
        {
            IanaTimeZone.ResolveTimeZone = id =>
                TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.Zero, id, id);

            return IanaTimeZone.Create(value);
        }
        finally
        {
            IanaTimeZone.ResolveTimeZone = original;
        }
    }

    public static Department CreateRoot(string name = "Корневое", string identifier = "root") =>
        Department.CreateRoot(CreateName(name), CreateIdentifier(identifier));

    public static Department CreateChild(Department parent, string name = "Дочернее", string identifier = "child") =>
        Department.CreateNewChildDepartment(CreateName(name), CreateIdentifier(identifier), parent);

    public static Position CreatePosition(string name = "Разработчик", string description = "Пишет код") =>
        Position.CreateNew(CreateName(name), CreateDescription(description));

    // Уже архивированная должность — воспроизводится загрузкой из БД
    public static Position CreateArchivedPosition(string name = "Архивная должность", string description = "Описание") =>
        Position.Restore(
            PositionId.New(),
            CreateName(name),
            CreateDescription(description),
            isActive: false,
            EntityLifeTime.CreatedNew().Delete());

    public static Location CreateLocation(string name = "Офис", string address = "г. Москва, ул. Офисная, д. 5", string timeZone = DefaultTimeZone) =>
        Location.Create(CreateName(name), CreateAddress(address), CreateTimeZone(timeZone));

    // Уже архивированная локация — воспроизводится загрузкой из БД
    public static Location CreateArchivedLocation(string name = "Архивная локация", string address = "г. Москва, ул. Архивная, д. 1") =>
        Location.Restore(
            LocationId.New(),
            CreateName(name),
            CreateAddress(address),
            CreateTimeZone(),
            isActive: false,
            EntityLifeTime.CreatedNew().Delete());

    // Архивное подразделение: Deactivate() невозможен у узла с активными детьми,
    // поэтому «уже архивированное» состояние воспроизводится загрузкой из БД
    public static Department CreateArchivedRoot(string name = "Архивное", string identifier = "archived") =>
        Department.Restore(
            DepartmentId.New(),
            CreateName(name),
            CreateIdentifier(identifier),
            parentId: null,
            DepartmentPath.CreateRoot(CreateIdentifier(identifier)),
            depth: 0,
            isActive: false,
            EntityLifeTime.CreatedNew().Delete());

    // Восстанавливает подразделение «из БД»: ParentId заполнен, объект родителя не загружен
    public static Department RestoreWithMissingParent(
        DepartmentId? id = null,
        string name = "Восстановленное",
        string identifier = "restored",
        DepartmentId? parentId = null,
        string? path = null,
        short depth = 1,
        bool isActive = true)
    {
        var resolvedIdentifier = CreateIdentifier(identifier);
        var resolvedPath = path is not null
            ? DepartmentPath.Create(path)
            : DepartmentPath.CreateRoot(resolvedIdentifier);

        return Department.Restore(
            id ?? DepartmentId.New(),
            CreateName(name),
            resolvedIdentifier,
            parentId ?? DepartmentId.New(),
            resolvedPath,
            depth,
            isActive,
            EntityLifeTime.CreatedNew());
    }

    // Восстанавливает подразделение вместе с родителем — связывает их между собой
    public static Department RestoreWithParent(Department parent, string name = "Дочернее", string identifier = "child")
    {
        var childIdentifier = CreateIdentifier(identifier);

        var child = Department.Restore(
            DepartmentId.New(),
            CreateName(name),
            childIdentifier,
            parent.Id,
            DepartmentPath.CreateChild(parent.Path, childIdentifier),
            checked((short)(parent.Depth + 1)),
            isActive: true,
            EntityLifeTime.CreatedNew());

        parent.AttachChildToParent(child);
        return child;
    }
}
