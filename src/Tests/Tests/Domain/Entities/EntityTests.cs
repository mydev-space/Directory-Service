using DirectoryService.Domain.Entities;
using DirectoryService.Domain.ValueObject;

namespace Tests.Domain.Entities;

// Тесты базовой сущности. Класс абстрактный, поэтому проверяется
// через тестового наследника — он открывает protected-члены наружу
public class EntityTests
{
    // Наследник нужен только чтобы вызвать protected AddLink/RemoveLink/Touch/EnsureIsActive
    private sealed class ProbeEntity : Entity
    {
        private readonly List<string> _links = new();

        public ProbeEntity(bool isActive)
            : base(isActive, EntityLifeTime.CreatedNew())
        {
        }

        public IReadOnlyList<string> Links => _links;

        public void Add(string link) => AddLink(_links, link);

        public void Remove(string link) => RemoveLink(_links, link);

        public void TouchNow() => Touch();

        public void EnsureActive() => EnsureIsActive();
    }

    #region IsActive и EntityLifeTime

    [Fact]
    public void Should_StoreIsActive_When_Constructed()
    {
        Assert.True(new ProbeEntity(isActive: true).IsActive);
        Assert.False(new ProbeEntity(isActive: false).IsActive);
    }

    [Fact]
    public void Should_StoreEntityLifeTime_When_Constructed()
    {
        var entity = new ProbeEntity(isActive: true);

        Assert.False(entity.EntityLifeTime.IsDeleted());
    }

    #endregion

    #region EnsureIsActive

    [Fact]
    public void Should_NotThrow_When_EntityIsActive()
    {
        var entity = new ProbeEntity(isActive: true);

        entity.EnsureActive();
    }

    [Fact]
    public void Should_Throw_When_EntityIsInactive()
    {
        var entity = new ProbeEntity(isActive: false);

        var exception = Assert.Throws<InvalidOperationException>(() => entity.EnsureActive());

        Assert.Contains("Нельзя изменить данные архивированного объекта", exception.Message);
    }

    #endregion

    #region Touch

    [Fact]
    public void Should_MoveUpdatedAtForward_When_Touching()
    {
        var entity = new ProbeEntity(isActive: true);
        var createdAt = entity.EntityLifeTime.CreatedAt;
        Thread.Sleep(5);

        entity.TouchNow();

        Assert.True(entity.EntityLifeTime.UpdatedAt > createdAt);
    }

    [Fact]
    public void Should_KeepCreatedAt_When_Touching()
    {
        var entity = new ProbeEntity(isActive: true);
        var createdAt = entity.EntityLifeTime.CreatedAt;

        entity.TouchNow();

        Assert.Equal(createdAt, entity.EntityLifeTime.CreatedAt);
    }

    #endregion

    #region AddLink

    [Fact]
    public void Should_AddLinkToCollection_When_LinkIsNotNull()
    {
        var entity = new ProbeEntity(isActive: true);

        entity.Add("связь");

        Assert.Single(entity.Links);
        Assert.Equal("связь", entity.Links[0]);
    }

    [Fact]
    public void Should_AddSeveralLinks_When_LinksAreNotNull()
    {
        var entity = new ProbeEntity(isActive: true);

        entity.Add("первая");
        entity.Add("вторая");

        Assert.Equal(2, entity.Links.Count);
    }

    [Fact]
    public void Should_Throw_When_AddingNullLink()
    {
        var entity = new ProbeEntity(isActive: true);

        var exception = Assert.Throws<ArgumentNullException>(() => entity.Add(null!));

        Assert.Equal("link", exception.ParamName);
    }

    #endregion

    #region RemoveLink

    [Fact]
    public void Should_RemoveLinkFromCollection_When_LinkExists()
    {
        var entity = new ProbeEntity(isActive: true);
        entity.Add("связь");

        entity.Remove("связь");

        Assert.Empty(entity.Links);
    }

    [Fact]
    public void Should_NotThrow_When_RemovingMissingLink()
    {
        var entity = new ProbeEntity(isActive: true);
        entity.Add("связь");

        entity.Remove("нет такой");

        Assert.Single(entity.Links);
    }

    [Fact]
    public void Should_Throw_When_RemovingNullLink()
    {
        var entity = new ProbeEntity(isActive: true);

        var exception = Assert.Throws<ArgumentNullException>(() => entity.Remove(null!));

        Assert.Equal("link", exception.ParamName);
    }

    #endregion
}
