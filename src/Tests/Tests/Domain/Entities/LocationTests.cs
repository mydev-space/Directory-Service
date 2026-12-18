using DirectoryService.Domain.Entities;
using Tests.Infrastructure;

namespace Tests.Domain.Entities;

// Тесты локации: создание, смена названия, адреса и часового пояса,
// архивация и запрет изменений, пока локация используется в активном подразделении
public class LocationTests
{
    #region Create

    [Theory]
    [InlineData("Офис")]
    [InlineData("Головной офис")]
    [InlineData("Склад №3")]
    [InlineData("Fili")]
    public void Should_Create_When_NameIsValid(string name)
    {
        var result = Location.Create(DomainFactory.CreateName(name), DomainFactory.CreateAddress(), DomainFactory.CreateTimeZone());

        Assert.Equal(name, result.Name.Value.Value);
    }

    [Theory]
    [InlineData("г. Москва, ул. Ленина, д. 1")]
    [InlineData("125047, г. Москва, ул. Лесная, д. 5, стр. 2")]
    [InlineData("Невский проспект, 1")]
    public void Should_StoreAddress_When_AddressIsValid(string address)
    {
        var result = DomainFactory.CreateLocation("Офис", address);

        Assert.Equal(address, result.Address.Value.Value);
    }

    [Theory]
    [InlineData("Europe/Moscow")]
    [InlineData("Asia/Tokyo")]
    [InlineData("America/New_York")]
    public void Should_StoreTimeZone_When_TimeZoneIsValid(string timeZone)
    {
        var result = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", timeZone);

        Assert.Equal(timeZone, result.TimeZone.Value);
    }

    [Fact]
    public void Should_GenerateNonEmptyId_When_CreatingLocation()
    {
        var result = DomainFactory.CreateLocation();

        Assert.NotEqual(Guid.Empty, result.Id.Value);
    }

    [Fact]
    public void Should_GenerateDifferentIds_When_CreatingTwoLocations()
    {
        var first = DomainFactory.CreateLocation("Офис A");
        var second = DomainFactory.CreateLocation("Офис B");

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Should_BeActive_When_CreatingLocation()
    {
        var result = DomainFactory.CreateLocation();

        Assert.True(result.IsActive);
        Assert.False(result.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_HaveNoDepartmentLinks_When_CreatingLocation()
    {
        var result = DomainFactory.CreateLocation();

        Assert.Empty(result.DepartmentLocations);
    }

    [Fact]
    public void Should_SetCreatedDates_When_CreatingLocation()
    {
        var before = DateTime.UtcNow;

        var result = DomainFactory.CreateLocation();

        Assert.InRange(result.EntityLifeTime.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(result.EntityLifeTime.CreatedAt, result.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NameIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Location.Create(null!, DomainFactory.CreateAddress(), DomainFactory.CreateTimeZone()));

        Assert.Contains("Название локации не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_AddressIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Location.Create(DomainFactory.CreateName("Офис"), null!, DomainFactory.CreateTimeZone()));

        Assert.Contains("Адрес локации не может быть пустым", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_TimeZoneIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => Location.Create(DomainFactory.CreateName("Офис"), DomainFactory.CreateAddress(), null!));

        Assert.Contains("Часовой пояс локации не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NameIsBlank(string value)
    {
        Assert.Throws<ArgumentException>(
            () => DomainFactory.CreateLocation(value, "г. Москва, ул. Офисная, д. 5"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_AddressIsBlank(string value)
    {
        Assert.Throws<ArgumentException>(
            () => DomainFactory.CreateLocation("Офис", value));
    }

    [Theory]
    [InlineData("MSK")]
    [InlineData("UTC")]
    public void Should_Throw_When_TimeZoneHasInvalidFormat(string value)
    {
        Assert.Throws<ArgumentException>(() => DomainFactory.CreateTimeZone(value));
    }

    #endregion

    #region Rename

    [Fact]
    public void Should_ChangeName_When_NewNameIsValid()
    {
        var location = DomainFactory.CreateLocation("Офис");

        location.Rename(DomainFactory.CreateName("Склад"));

        Assert.Equal("Склад", location.Name.Value.Value);
    }

    [Fact]
    public void Should_TouchLocation_When_Renaming()
    {
        var location = DomainFactory.CreateLocation("Офис");

        location.Rename(DomainFactory.CreateName("Склад"));

        Assert.True(location.EntityLifeTime.UpdatedAt > location.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepAddressAndTimeZone_When_Renaming()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");

        location.Rename(DomainFactory.CreateName("Склад"));

        Assert.Equal("г. Москва, ул. Офисная, д. 5", location.Address.Value.Value);
        Assert.Equal("Europe/Moscow", location.TimeZone.Value);
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewNameEqualsCurrent()
    {
        var location = DomainFactory.CreateLocation("Офис");
        var updatedAt = location.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        location.Rename(DomainFactory.CreateName("Офис"));

        Assert.Equal("Офис", location.Name.Value.Value);
        Assert.Equal(updatedAt, location.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NewNameIsNull()
    {
        var location = DomainFactory.CreateLocation("Офис");

        var exception = Assert.Throws<ArgumentNullException>(() => location.Rename(null!));

        Assert.Contains("Новое название локации не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NewNameIsBlank(string value)
    {
        var location = DomainFactory.CreateLocation("Офис");

        Assert.Throws<ArgumentException>(() => location.Rename(DomainFactory.CreateName(value)));
    }

    [Fact]
    public void Should_Throw_When_RenamingArchivedLocation()
    {
        var location = DomainFactory.CreateLocation("Офис");
        location.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(
            () => location.Rename(DomainFactory.CreateName("Склад")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_NewNameConflictsWithAnotherLocationInDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var second = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        department.AddLocation(second);

        var exception = Assert.Throws<InvalidOperationException>(
            () => second.Rename(DomainFactory.CreateName("Офис")));

        Assert.Contains("В подразделении уже есть локация с названием", exception.Message);
    }

    [Fact]
    public void Should_KeepOldName_When_RenameFailsBecauseOfConflict()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var second = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        department.AddLocation(second);

        Assert.Throws<InvalidOperationException>(() => second.Rename(DomainFactory.CreateName("Офис")));

        Assert.Equal("Склад", second.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowRenameToNameOfLocationInArchivedDepartment_When_DepartmentIsArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var second = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        department.AddLocation(second);
        department.Deactivate();

        second.Rename(DomainFactory.CreateName("Офис"));

        Assert.Equal("Офис", second.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowSameNameInDifferentDepartments_When_Renaming()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        first.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var location = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        second.AddLocation(location);

        location.Rename(DomainFactory.CreateName("Офис"));

        Assert.Equal("Офис", location.Name.Value.Value);
    }

    [Fact]
    public void Should_AllowRenameToOwnName_When_LocationLinkedToDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        location.Rename(DomainFactory.CreateName("Офис"));

        Assert.Equal("Офис", location.Name.Value.Value);
    }

    #endregion

    #region UpdateAddress

    [Theory]
    [InlineData("г. Санкт-Петербург, Невский проспект, 1")]
    [InlineData("г. Казань, ул. Баумана, д. 20")]
    public void Should_ChangeAddress_When_NewAddressIsValid(string address)
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5");

        location.UpdateAddress(DomainFactory.CreateAddress(address));

        Assert.Equal(address, location.Address.Value.Value);
    }

    [Fact]
    public void Should_TouchLocation_When_UpdatingAddress()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5");

        location.UpdateAddress(DomainFactory.CreateAddress("г. Казань, ул. Баумана, д. 20"));

        Assert.True(location.EntityLifeTime.UpdatedAt > location.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepNameAndTimeZone_When_UpdatingAddress()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");

        location.UpdateAddress(DomainFactory.CreateAddress("г. Казань, ул. Баумана, д. 20"));

        Assert.Equal("Офис", location.Name.Value.Value);
        Assert.Equal("Europe/Moscow", location.TimeZone.Value);
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewAddressEqualsCurrent()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5");
        var updatedAt = location.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        location.UpdateAddress(DomainFactory.CreateAddress("г. Москва, ул. Офисная, д. 5"));

        Assert.Equal("г. Москва, ул. Офисная, д. 5", location.Address.Value.Value);
        Assert.Equal(updatedAt, location.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NewAddressIsNull()
    {
        var location = DomainFactory.CreateLocation("Офис");

        var exception = Assert.Throws<ArgumentNullException>(() => location.UpdateAddress(null!));

        Assert.Contains("Новый адрес локации не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_When_NewAddressIsBlank(string value)
    {
        var location = DomainFactory.CreateLocation("Офис");

        Assert.Throws<ArgumentException>(() => location.UpdateAddress(DomainFactory.CreateAddress(value)));
    }

    [Fact]
    public void Should_Throw_When_UpdatingAddressOfArchivedLocation()
    {
        var location = DomainFactory.CreateLocation("Офис");
        location.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(
            () => location.UpdateAddress(DomainFactory.CreateAddress("г. Казань, ул. Баумана, д. 20")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_NewAddressConflictsWithAnotherLocationInDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var second = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        department.AddLocation(second);

        var exception = Assert.Throws<InvalidOperationException>(
            () => second.UpdateAddress(DomainFactory.CreateAddress("г. Москва, ул. Офисная, д. 5")));

        Assert.Contains("В подразделении уже есть локация с адресом", exception.Message);
    }

    [Fact]
    public void Should_KeepOldAddress_When_UpdateFailsBecauseOfConflict()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var second = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        department.AddLocation(second);

        Assert.Throws<InvalidOperationException>(
            () => second.UpdateAddress(DomainFactory.CreateAddress("г. Москва, ул. Офисная, д. 5")));

        Assert.Equal("г. Москва, ул. Складская, д. 1", second.Address.Value.Value);
    }

    [Fact]
    public void Should_AllowAddressUpdateToAddressInArchivedDepartment_When_DepartmentIsArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        department.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var second = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        department.AddLocation(second);
        department.Deactivate();

        second.UpdateAddress(DomainFactory.CreateAddress("г. Москва, ул. Офисная, д. 5"));

        Assert.Equal("г. Москва, ул. Офисная, д. 5", second.Address.Value.Value);
    }

    [Fact]
    public void Should_AllowSameAddressInDifferentDepartments_When_UpdatingAddress()
    {
        var first = DomainFactory.CreateRoot("Первое", "first");
        var second = DomainFactory.CreateRoot("Второе", "second");
        first.AddLocation(DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5"));
        var location = DomainFactory.CreateLocation("Склад", "г. Москва, ул. Складская, д. 1");
        second.AddLocation(location);

        location.UpdateAddress(DomainFactory.CreateAddress("г. Москва, ул. Офисная, д. 5"));

        Assert.Equal("г. Москва, ул. Офисная, д. 5", location.Address.Value.Value);
    }

    #endregion

    #region UpdateTimeZone

    [Theory]
    [InlineData("Asia/Tokyo")]
    [InlineData("America/New_York")]
    [InlineData("Europe/London")]
    public void Should_ChangeTimeZone_When_NewTimeZoneIsValid(string timeZone)
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");

        location.UpdateTimeZone(DomainFactory.CreateTimeZone(timeZone));

        Assert.Equal(timeZone, location.TimeZone.Value);
    }

    [Fact]
    public void Should_TouchLocation_When_UpdatingTimeZone()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");

        location.UpdateTimeZone(DomainFactory.CreateTimeZone("Asia/Tokyo"));

        Assert.True(location.EntityLifeTime.UpdatedAt > location.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_KeepNameAndAddress_When_UpdatingTimeZone()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");

        location.UpdateTimeZone(DomainFactory.CreateTimeZone("Asia/Tokyo"));

        Assert.Equal("Офис", location.Name.Value.Value);
        Assert.Equal("г. Москва, ул. Офисная, д. 5", location.Address.Value.Value);
    }

    [Fact]
    public void Should_NotChangeAnything_When_NewTimeZoneEqualsCurrent()
    {
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");
        var updatedAt = location.EntityLifeTime.UpdatedAt;
        Thread.Sleep(5);

        location.UpdateTimeZone(DomainFactory.CreateTimeZone("Europe/Moscow"));

        Assert.Equal("Europe/Moscow", location.TimeZone.Value);
        Assert.Equal(updatedAt, location.EntityLifeTime.UpdatedAt);
    }

    [Fact]
    public void Should_Throw_When_NewTimeZoneIsNull()
    {
        var location = DomainFactory.CreateLocation("Офис");

        var exception = Assert.Throws<ArgumentNullException>(() => location.UpdateTimeZone(null!));

        Assert.Contains("Новый часовой пояс локации не может быть пустым", exception.Message);
    }

    [Theory]
    [InlineData("MSK")]
    [InlineData("")]
    public void Should_Throw_When_NewTimeZoneHasInvalidFormat(string value)
    {
        var location = DomainFactory.CreateLocation("Офис");

        Assert.Throws<ArgumentException>(() => location.UpdateTimeZone(DomainFactory.CreateTimeZone(value)));
    }

    [Fact]
    public void Should_Throw_When_UpdatingTimeZoneOfArchivedLocation()
    {
        var location = DomainFactory.CreateLocation("Офис");
        location.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(
            () => location.UpdateTimeZone(DomainFactory.CreateTimeZone("Asia/Tokyo")));

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_AllowTimeZoneUpdateWithoutDepartmentChecks_When_DepartmentIsArchived()
    {
        // Часовой пояс не участвует в проверках уникальности подразделения
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис", "г. Москва, ул. Офисная, д. 5", "Europe/Moscow");
        department.AddLocation(location);
        department.Deactivate();

        location.UpdateTimeZone(DomainFactory.CreateTimeZone("Asia/Tokyo"));

        Assert.Equal("Asia/Tokyo", location.TimeZone.Value);
    }

    #endregion

    #region Deactivate

    [Fact]
    public void Should_BecomeInactive_When_DeactivatingUnusedLocation()
    {
        var location = DomainFactory.CreateLocation("Офис");

        location.Deactivate();

        Assert.False(location.IsActive);
    }

    [Fact]
    public void Should_SetDeletedDate_When_Deactivating()
    {
        var location = DomainFactory.CreateLocation("Офис");
        var before = DateTime.UtcNow;

        location.Deactivate();

        Assert.NotNull(location.EntityLifeTime.DeletedAt);
        Assert.InRange(location.EntityLifeTime.DeletedAt!.Value, before, DateTime.UtcNow);
        Assert.True(location.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_KeepCreatedAt_When_Deactivating()
    {
        var location = DomainFactory.CreateLocation("Офис");
        var createdAt = location.EntityLifeTime.CreatedAt;

        location.Deactivate();

        Assert.Equal(createdAt, location.EntityLifeTime.CreatedAt);
    }

    [Fact]
    public void Should_Throw_When_DeactivatingAlreadyArchivedLocation()
    {
        var location = DomainFactory.CreateLocation("Офис");
        location.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(() => location.Deactivate());

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    [Fact]
    public void Should_Throw_When_LocationIsUsedInActiveDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        var exception = Assert.Throws<InvalidOperationException>(() => location.Deactivate());

        Assert.Contains("Нельзя архивировать локацию, которая используется в активных подразделениях", exception.Message);
    }

    [Fact]
    public void Should_StayActive_When_DeactivateFailsBecauseOfActiveDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        Assert.Throws<InvalidOperationException>(() => location.Deactivate());

        Assert.True(location.IsActive);
        Assert.False(location.EntityLifeTime.IsDeleted());
    }

    [Fact]
    public void Should_AllowDeactivate_When_OnlyLinkedDepartmentsAreArchived()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);
        department.Deactivate();

        location.Deactivate();

        Assert.False(location.IsActive);
    }

    [Fact]
    public void Should_AllowDeactivate_AfterRemovingFromDepartment()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        department.RemoveLocation(location.Id);
        location.Deactivate();

        Assert.False(location.IsActive);
    }

    [Fact]
    public void Should_Throw_When_UsedInAtLeastOneOfSeveralActiveDepartments()
    {
        var archived = DomainFactory.CreateRoot("Старое", "old");
        var active = DomainFactory.CreateRoot("Новое", "new");
        var location = DomainFactory.CreateLocation("Офис");
        archived.AddLocation(location);
        active.AddLocation(location);
        archived.Deactivate();

        var exception = Assert.Throws<InvalidOperationException>(() => location.Deactivate());

        Assert.Contains("Нельзя архивировать локацию, которая используется в активных подразделениях", exception.Message);
    }

    #endregion

    #region Связь с подразделением

    [Fact]
    public void Should_AddLinkOnBothSides_When_DepartmentAddsLocation()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");

        department.AddLocation(location);

        Assert.Single(department.Locations);
        Assert.Single(location.DepartmentLocations);
        Assert.Same(location, department.Locations[0].Location);
        Assert.Same(department, location.DepartmentLocations[0].Department);
    }

    [Fact]
    public void Should_RemoveLinkOnBothSides_When_DepartmentRemovesLocation()
    {
        var department = DomainFactory.CreateRoot("IT", "it");
        var location = DomainFactory.CreateLocation("Офис");
        department.AddLocation(location);

        department.RemoveLocation(location.Id);

        Assert.Empty(department.Locations);
        Assert.Empty(location.DepartmentLocations);
    }

    #endregion
}
