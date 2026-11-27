using System;
using System.Collections.Generic;
using System.Linq;
using DirectoryService.Domain.ValueObject;

namespace DirectoryService.Domain.Entities;

public class Department : Entity
{
    // Идентификатор
    public DepartmentId Id { get; private set; }
    // Название подразделения
    public Name Name { get; private set; }
    // Псевдоним (только латиница)
    public Identifier Identifier { get; private set; }
    // Корневое подразделение
    public DepartmentId? ParentId { get; private set; }
    // Путь подразделения в иерархии
    public DepartmentPath Path { get; private set; }
    // Глубина подразделения на уровне иерархии
    public short Depth { get; private set; }

    // Связи с должностями
    private readonly List<DepartmentPosition> _positions = new();

    public IReadOnlyList<DepartmentPosition> Positions => _positions.AsReadOnly();

    // Связи с локациями
    private readonly List<DepartmentLocation> _locations = new();

    public IReadOnlyList<DepartmentLocation> Locations => _locations.AsReadOnly();

    // Дочерние подразделения. Навигация нужна для проверок иерархии
    // Заполняется либо при создании, либо слоем доступа к данным при загрузке
    private readonly List<Department> _children = new();

    public IReadOnlyList<Department> Children => _children.AsReadOnly();

    // Родительское подразделение, null - у корневого
    public Department? Parent { get; private set; }


    // Приватный конструктор - снаружи нельзя создать через new
    private Department(DepartmentId id, Name name, Identifier identifier, DepartmentId? parentId, DepartmentPath path, short depth, bool isActive, global::DirectoryService.Domain.ValueObject.EntityLifeTime entityLife)
        : base(isActive, entityLife)
    {
        Id = id;
        Name = name;
        Identifier = identifier;
        ParentId = parentId;
        Path = path;
        Depth = depth;
    }

    // Создание корневого подразделения
    // У него нет родителя, Path = Identifier, Depth = 0
    public static Department CreateRoot(Name name, Identifier identifier)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name), "Название подразделения не может быть пустым");
        }
        if (identifier is null)
        {
            throw new ArgumentNullException(nameof(identifier), "Псевдоним подразделения не может быть пустым");
        }

        return new Department(DepartmentId.New(), name, identifier, parentId: null, DepartmentPath.CreateRoot(identifier), depth: 0, isActive: true, EntityLifeTime.CreatedNew());
    }

    // Создание дочернего подразделения
    // Path и Depth вычисляются автоматически от родителя
    public static Department CreateNewChildDepartment(Name name, Identifier identifier, Department parent)
    {
        if (parent is null)
        {
            throw new ArgumentNullException(nameof(parent), "Родитель не может быть пустым");
        }
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name), "Название подразделения не может быть пустым");
        }
        if (identifier is null)
        {
            throw new ArgumentNullException(nameof(identifier), "Псевдоним подразделения не может быть пустым");
        }
        if (!parent.IsActive)
        {
            throw new InvalidOperationException("Нельзя создать ребенка у неактивного родителя");
        }

        // На одном уровне иерархии не может быть двух подразделений с одинаковым
        // названием или одинаковым псевдонимом
        parent.EnsureChildNameIsUnique(name);
        parent.EnsureChildIdentifierIsUnique(identifier);

        var child = new Department(DepartmentId.New(), name, identifier, parentId: parent.Id, DepartmentPath.CreateChild(parent.Path, identifier), depth: checked((short)(parent.Depth + 1)), isActive: true, EntityLifeTime.CreatedNew());

        parent._children.Add(child);
        child.Parent = parent;
        parent.Touch();

        return child;
    }

    // Переименование подразделения
    public void Rename(Name newName)
    {
        if (newName is null)
        {
            throw new ArgumentNullException(nameof(newName), "Новое название подразделения не может быть пустым");
        }

        EnsureIsActive();

        // Если название не изменилось, ничего не делаем
        if (Name.Equals(newName))
        {
            return;
        }

        // Проверяем уникальность среди подразделений одного родителя.
        // Если родитель не загружен, проверить уникальность невозможно,
        // поэтому запрещаем операцию вместо молчаливого пропуска проверки
        if (ParentId is not null)
        {
            if (Parent is null)
            {
                throw new InvalidOperationException("Невозможно переименовать подразделение: родитель не загружен");
            }

            Parent.EnsureChildNameIsUnique(newName, exceptId: Id);
        }

        Name = newName;
        Touch();
    }

    // Добавление должности в подразделение (связь многие-ко-многим)
    public void AddPosition(Position position)
    {
        if (position is null)
        {
            throw new ArgumentNullException(nameof(position), "Должность не может быть пустой");
        }

        EnsureIsActive();

        if (!position.IsActive)
        {
            throw new InvalidOperationException("Нельзя добавить в подразделение архивированную должность");
        }

        // Архивированные должности не блокируют добавление новой с таким же названием
        if (_positions.Any(p => p.Position.IsActive && (p.PositionId.Equals(position.Id) || p.Position.Name.Equals(position.Name))))
        {
            throw new InvalidOperationException("Должность с таким идентификатором или названием уже добавлена в подразделение");
        }
        var link = new DepartmentPosition(this, position);

        AddLink(_positions, link);
        position.AddDepartmentPosition(link);

        Touch();
    }

    // Удаление связи подразделения с должностью
    public void RemovePosition(PositionId positionId)
    {
        if (positionId is null)
        {
            throw new ArgumentNullException(nameof(positionId), "Идентификатор должности не может быть пустым");
        }

        EnsureIsActive();

        var link = _positions.FirstOrDefault(p => p.PositionId.Equals(positionId));
        
        if (link is null)
        {
            throw new InvalidOperationException("Эта должность не добавлена в подразделение");
        }

        // Удаляем связь с обоих сторон
        RemoveLink(_positions, link);
        link.Position.RemoveDepartmentPosition(link);

        Touch();
    }

    // Добавление локации в подразделение (связь многие-ко-многим)
    public void AddLocation(Location location)
    {
        if (location is null)
        {
            throw new ArgumentNullException(nameof(location), "Локация не может быть пустой");
        }

        EnsureIsActive();

        if (!location.IsActive)
        {
            throw new InvalidOperationException("Нельзя добавить в подразделение архивированную локацию");
        }
        // Проверяем уникальность по ID, названию и адресу
        // Архивированные локации не блокируют добавление новой
        if (_locations.Any(l => l.Location.IsActive && (l.LocationId.Equals(location.Id) || l.Location.Name.Equals(location.Name) || l.Location.Address.Equals(location.Address))))
        {
            throw new InvalidOperationException("Локация с таким идентификатором, названием или адресом уже добавлена в подразделение");
        }
        
        // Создаем одну связующую сущность
        var link = new DepartmentLocation(this, location);

        // Добавляем ее с обоих сторон
        AddLink(_locations, link);
        location.AddDepartmentLocation(link);

        Touch();
    }

    // Удаление связи подразделения с локацией
    public void RemoveLocation(LocationId locationId)
    {
        if (locationId is null)
        {
            throw new ArgumentNullException(nameof(locationId), "Идентификатор локации не может быть пустым");
        }

        EnsureIsActive();

        var link = _locations.FirstOrDefault(l => l.LocationId.Equals(locationId));
        if (link is null)
        {
            throw new InvalidOperationException("Эта локация не добавлена в подразделение");
        }

        // Удаляем связь с обеих сторон
        RemoveLink(_locations, link);
        link.Location.RemoveDepartmentLocation(link);

        Touch();
    }

    // Присоединение существующего подразделения к родителю
    public void AttachToParent(Department parent)
    {
        if (parent is null)
        {
            throw new ArgumentNullException(nameof(parent), "Родитель не может быть пустым");
        }

        EnsureIsActive();

        // Проверяем, загружен ли прежний родитель
        if (ParentId is not null && Parent is null)
        {
            throw new InvalidOperationException("Невозможно переместить подразделение: прежний родитель не загружен");
        }
        // Проверяем согласованность родительской связи
        if (Parent is not null)
        {
            if (!Parent.Id.Equals(ParentId))
            {
                throw new InvalidOperationException("Идентификатор родителя не соответствует родительской ссылке");
            }

            if (!Parent._children.Contains(this))
            {
                throw new InvalidOperationException("Родитель не содержит это подразделение в списке дочерних");
            }
        }

        if (parent.Id == Id)
        {
            throw new InvalidOperationException("Нельзя быть родителем самому себе");
        }
        if (Path.IsAncestorOf(parent.Path))
        {
            throw new InvalidOperationException("Нельзя присоединить подразделение к своему потомку");
        }
        if (ParentId == parent.Id)
        {
            throw new InvalidOperationException("Подразделение уже присоединено к этому родителю");
        }
        if (!parent.IsActive)
        {
            throw new InvalidOperationException("Нельзя присоединиться к неактивному родителю");
        }

        // Проверяем уникальность названия и псевдонима у нового родителя
        parent.EnsureChildNameIsUnique(Name, exceptId: Id);
        parent.EnsureChildIdentifierIsUnique(Identifier, exceptId: Id);

        // Проверяем, что подразделение еще не находится в коллекции нового родителя
        if (parent._children.Any(child => child.Id.Equals(Id)))
        {
            throw new InvalidOperationException("Подразделение уже присутствует в списке дочерних подразделений нового родителя");
        }
        // Заранее рассчитываем новые значения для всей ветки
        var newPath = DepartmentPath.CreateChild(parent.Path, Identifier);
        var newDepth = checked((short)(parent.Depth + 1));

        var descendantUpdates = new List <(Department Entity, DepartmentPath Path, short Depth)>();

        CollectDescendantUpdates(newPath, newDepth, descendantUpdates);

        // Отвязываем от прежнего родителя, если он известен
        if (Parent is not null && Parent.Id != parent.Id)
        {
            Parent._children.Remove(this);
            Parent.Touch();
        }

        Parent = parent;
        ParentId = parent.Id;
        Path = newPath;
        Depth = newDepth;

        parent._children.Add(this);

        // Применяем заранее рассчитанные пути и глубину потомков
        foreach (var update in descendantUpdates)
        {
            update.Entity.Path = update.Path;
            update.Entity.Depth = update.Depth;
            update.Entity.Touch();
        }

        parent.Touch();
        Touch();
    }

    // Деактивация подразделения
    public void Deactivate()
    {
        EnsureIsActive();

        // Нельзя архивировать подразделение, у которого есть активные дочерние подразделения
        if (_children.Any(child => child.IsActive))
        {
            throw new InvalidOperationException("Нельзя архивировать подразделение, у которого есть активные дочерние подразделения");
        }

        IsActive = false;
        EntityLifeTime = EntityLifeTime.Delete();
    }

    // Название дочернего подразделения уникально в пределах родителя
    // Архивированные дети не блокируют имя — они уже «удалены»
    private void EnsureChildNameIsUnique(Name name, DepartmentId? exceptId = null)
    {
        if (_children.Any(child => child.IsActive && child.Id != exceptId && child.Name.Equals(name)))
        {
            throw new InvalidOperationException($"В этом подразделении уже есть дочернее подразделение с названием \"{name.Value.Value}\"");
        }
    }

    // Псевдоним дочернего подразделения уникален в пределах родителя:
    // повтор дал бы два одинаковых Path
    // Архивированные дети не блокируют псевдоним
    private void EnsureChildIdentifierIsUnique(Identifier identifier, DepartmentId? exceptId = null)
    {
        if (_children.Any(child => child.IsActive && child.Id != exceptId && child.Identifier.Equals(identifier)))
        {
            throw new InvalidOperationException($"В этом подразделении уже есть дочернее подразделение с псевдонимом \"{identifier.Value.Value}\"");
        }
    }

    // Заранее рассчитывает новые пути и глубину всех потомков
    private void CollectDescendantUpdates(DepartmentPath parentPath, short parentDepth, List<(Department Entity, DepartmentPath Path, short Depth)> updates)
    {
        foreach (var child in _children)
        {
            var childPath = DepartmentPath.CreateChild(parentPath, child.Identifier);
            var childDepth = checked((short)(parentDepth + 1));

            updates.Add((child, childPath, childDepth));
            child.CollectDescendantUpdates(childPath, childDepth, updates);
        }
    }

    // Проверка уникальности названия должности в подразделении
    // Архивированные должности не участвуют в проверке
    internal void EnsurePositionNameIsUnique(Position position, Name newName)
    {
        if (_positions.Any(p => p.Position.IsActive && !p.PositionId.Equals(position.Id) && p.Position.Name.Equals(newName)))
        {
            throw new InvalidOperationException($"В подразделении уже есть должность с названием '{newName.Value.Value}'");
        }
    }
    // Проверка уникальности адреса локации в подразделении
    // Архивированные локации не участвуют в проверке
    internal void EnsureLocationAddressIsUnique(Location location, Address newAddress)
    {
        if (_locations.Any(l => l.Location.IsActive && !l.LocationId.Equals(location.Id) && l.Location.Address.Equals(newAddress)))
        {
            throw new InvalidOperationException($"В подразделении уже есть локация с адресом '{newAddress.Value.Value}'");
        }
    }

    // Проверка уникальности названия локации в подразделении
    // Архивированные локации не участвуют в проверке
    internal void EnsureLocationNameIsUnique(Location location, Name newName)
    {
        if (_locations.Any(l => l.Location.IsActive && !l.LocationId.Equals(location.Id) && l.Location.Name.Equals(newName)))
        {
            throw new InvalidOperationException($"В подразделении уже есть локация с названием '{newName.Value.Value}'");
        }
    }
}
