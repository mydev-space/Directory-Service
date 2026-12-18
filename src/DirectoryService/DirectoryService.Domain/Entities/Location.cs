using System;
using System.Collections.Generic;
using System.Linq;
using DirectoryService.Domain.ValueObject;

namespace DirectoryService.Domain.Entities;

public class Location : Entity
{
    public LocationId Id { get; private set; }
    public Name Name { get; private set; }
    public Address Address { get; private set; }
    // Часовой пояс локации
    public IanaTimeZone TimeZone { get; private set; }

    // Подразделения в которых используется локация
    private readonly List<DepartmentLocation> _departmentLocations = new();

    public IReadOnlyList <DepartmentLocation> DepartmentLocations => _departmentLocations.AsReadOnly();

    // Закрытый конструктор
    private Location(LocationId id, Name name, Address address, IanaTimeZone timezone, bool isActive, global::DirectoryService.Domain.ValueObject.EntityLifeTime entityLife)
        : base(isActive, entityLife)
    {
        Id = id;
        Name = name;
        Address = address;
        TimeZone = timezone;
    }
    // Фабричный метод - единственный метод создать локацию
    public static Location Create (Name name, Address address, IanaTimeZone timezone)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name), "Название локации не может быть пустым");
        }
        if (address is null)
        {
            throw new ArgumentNullException(nameof(address), "Адрес локации не может быть пустым");
        }
        if (timezone is null)
        {
            throw new ArgumentNullException(nameof(timezone), "Часовой пояс локации не может быть пустым");
        }

        return new Location (LocationId.New(), name, address, timezone, isActive: true, EntityLifeTime.CreatedNew());
    }

    // Восстановление локации из базы данных, в том числе архивированной.
    // Используется инфраструктурным слоем при загрузке aggregate
    internal static Location Restore(LocationId id, Name name, Address address, IanaTimeZone timezone, bool isActive, EntityLifeTime entityLife)
    {
        return new Location(id, name, address, timezone, isActive, entityLife);
    }

    // Изменение названия локации
    public void Rename (Name newName)
    {
        if (newName is null)
        {
            throw new ArgumentNullException(nameof(newName), "Новое название локации не может быть пустым");
        }

        EnsureIsActive();

        if (Name.Equals(newName))
        {
            return;
        }

        // Проверяем новое название во всех связанных активных подразделениях
        foreach (var link in _departmentLocations)
        {
            if (!link.Department.IsActive)
            {
                continue;
            }

            link.Department.EnsureLocationNameIsUnique(this, newName);
        }

        Name = newName;
        Touch();
    }

    // Изменение временной зоны локации
    public void UpdateTimeZone (IanaTimeZone newTimeZone)
    {
        if (newTimeZone is null)
        {
            throw new ArgumentNullException(nameof(newTimeZone), "Новый часовой пояс локации не может быть пустым");
        }

        EnsureIsActive();

        // Если часовой пояс не изменился, ничего не делаем
        if (TimeZone.Equals(newTimeZone))
        {
            return;
        }

        TimeZone = newTimeZone;
        Touch();
    }
    // Изменение адреса локации
    public void UpdateAddress (Address newAddress)
    {
        if (newAddress is null)
        {
            throw new ArgumentNullException(nameof(newAddress), "Новый адрес локации не может быть пустым");
        }

        EnsureIsActive();

        if (Address.Equals(newAddress))
        {
            return;
        }

        // Проверяем новый адрес во всех связанных активных подразделениях
        foreach (var link in _departmentLocations)
        {
            if (!link.Department.IsActive)
            {
                continue;
            }

            link.Department.EnsureLocationAddressIsUnique(this, newAddress);
        }
        
        Address = newAddress;
        Touch();
    }

    // Деактивация локации
    public void Deactivate()
    {
        EnsureIsActive();

        // Нельзя архивировать локацию, которая используется в активных подразделениях
        if (_departmentLocations.Any(link => link.Department.IsActive))
        {
            throw new InvalidOperationException("Нельзя архивировать локацию, которая используется в активных подразделениях");
        }

        IsActive = false;
        EntityLifeTime = EntityLifeTime.Delete();
    }

    // Добавление обратной связи с подразделением
    internal void AddDepartmentLocation(DepartmentLocation link) => AddLink(_departmentLocations, link);

    // Удаление обратной связи с подразделением
    internal void RemoveDepartmentLocation(DepartmentLocation link) => RemoveLink(_departmentLocations, link);
}

