using System;
using EntityLifeTime = global::DirectoryService.Domain.ValueObject.EntityLifeTime;

namespace DirectoryService.Domain.Entities;

// Базовая сущность с общей логикой жизни
public abstract class Entity
{
    public bool IsActive { get; protected set; }
    public EntityLifeTime EntityLifeTime { get; protected set; }

    protected Entity(bool isActive, EntityLifeTime entityLifeTime)
    {
        IsActive = isActive;
        EntityLifeTime = entityLifeTime;
    }

    // Отметка изменения - обновляет дату обновления
    protected void Touch()
    {
        EntityLifeTime = EntityLifeTime.Update();
    }

    // Проверка что сущность не архивирована
    protected void EnsureIsActive()
    {
        if (!IsActive)
            throw new InvalidOperationException("Нельзя изменить данные архивированного объекта");
    }

    // Безопасное добавление в коллекцию
    protected static void AddLink<T>(List<T> collection, T link) where T : class
    {
        if (link is null) throw new ArgumentNullException(nameof(link));
        collection.Add(link);
    }

    // Безопасное удаление из коллекции
    protected static void RemoveLink<T>(List<T> collection, T link) where T : class
    {
        if (link is null) throw new ArgumentNullException(nameof(link));
        collection.Remove(link);
    }
}

