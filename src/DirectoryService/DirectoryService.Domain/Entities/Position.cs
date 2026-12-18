using System;
using System.Collections.Generic;
using System.Linq;
using DirectoryService.Domain.ValueObject;

namespace DirectoryService.Domain.Entities;

public class Position : Entity
{
    // Идентификатор
    public PositionId Id { get; private set; }
    // Название позиции
    public Name Name { get; private set; }
    // Описание позиции
    public Description Description { get; private set; }
    // Активна позиция или нет
    // Унаследовано от Entity
    // Даты создания и обновления
    // Унаследовано от Entity

    // Подразделения, в которых используется должность
    private readonly List<DepartmentPosition> _departmentPositions = new();

    public IReadOnlyList <DepartmentPosition> DepartmentPositions => _departmentPositions.AsReadOnly();

    private Position(PositionId id, Name name, Description description, bool isActive, global::DirectoryService.Domain.ValueObject.EntityLifeTime entityLife)
        : base(isActive, entityLife)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    // Фабричный метод - единственный способ создать позицию
    public static Position CreateNew(Name name, Description description)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name), "Название должности не может быть пустым");
        }
        if (description is null)
        {
            throw new ArgumentNullException(nameof(description), "Описание должности не может быть пустым");
        }

        return new Position(PositionId.New(), name, description, isActive: true, EntityLifeTime.CreatedNew());
    }

    // Восстановление должности из базы данных, в том числе архивированной.
    // Используется инфраструктурным слоем при загрузке aggregate
    internal static Position Restore(PositionId id, Name name, Description description, bool isActive, EntityLifeTime entityLife)
    {
        return new Position(id, name, description, isActive, entityLife);
    }

    // Деактивация позиции
    public void Deactivate()
    {
        EnsureIsActive();

        // Нельзя архивировать должность, которая используется в активных подразделениях
        if (_departmentPositions.Any(link => link.Department.IsActive))
        {
            throw new InvalidOperationException("Нельзя архивировать должность, которая используется в активных подразделениях");
        }

        IsActive = false;
        EntityLifeTime = EntityLifeTime.Delete();
    }

    // Изменение описания позиции
    public void UpdateDescription(Description newDescription)
    {
        if (newDescription is null)
        {
            throw new ArgumentNullException(nameof(newDescription), "Новое описание должности не может быть пустым");
        }

        EnsureIsActive();

        // Если описание не изменилось, ничего не делаем
        if (Description.Equals(newDescription))
        {
            return;
        }

        Description = newDescription;
        Touch();
    }

    // Переименование позиции
    public void Rename(Name newName)
    {
        if (newName is null)
        {
            throw new ArgumentNullException(nameof(newName), "Новое название должности не может быть пустым");
        }

        EnsureIsActive();

        // Если название не изменилось, ничего не делаем
        if (Name.Equals(newName))
        {
            return;
        }

        // Проверяем уникальность во всех связанных активных подразделениях.
        // В архивированном подразделении уникальность не нужна
        foreach (var link in _departmentPositions)
        {
            if (!link.Department.IsActive)
            {
                continue;
            }

            link.Department.EnsurePositionNameIsUnique(this, newName);
        }
        
        Name = newName;
        Touch();
    }


    // Добавляем обратные связи с подразделением
    internal void AddDepartmentPosition(DepartmentPosition link) => AddLink(_departmentPositions, link);

    // Удаляем обратные связи с подразделением
    internal void RemoveDepartmentPosition(DepartmentPosition link) => RemoveLink(_departmentPositions, link);
}

