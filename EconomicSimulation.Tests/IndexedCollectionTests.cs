using EconomicSimulation.Nucleus.State;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// IndexedCollection — список с O(1)-поиском по ключу (основа World.Residents/
/// Businesses/Resources). Проверяем синхронизацию индекса при Add/Remove,
/// порядок вставки, string-ключи и совместимость с LINQ/IList.
/// </summary>
public sealed class IndexedCollectionTests
{
    private sealed class Item
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
    }

    private static IndexedCollection<Item, int> New() => new(i => i.Id);

    [Fact]
    public void Add_PopulatesListAndIndex()
    {
        var c = New();
        c.Add(new Item { Id = 1, Name = "a" });
        c.Add(new Item { Id = 2, Name = "b" });

        Assert.Equal(2, c.Count);
        Assert.True(c.TryGet(1, out var first));
        Assert.Equal("a", first.Name);
        Assert.True(c.TryGet(2, out var second));
        Assert.Equal("b", second.Name);
    }

    [Fact]
    public void TryGet_MissingKey_ReturnsFalse()
    {
        var c = New();
        c.Add(new Item { Id = 1 });
        Assert.False(c.TryGet(99, out _));
    }

    [Fact]
    public void Remove_UpdatesListAndIndex()
    {
        var c = New();
        var item = new Item { Id = 1 };
        c.Add(item);
        c.Add(new Item { Id = 2 });

        Assert.True(c.Remove(item));
        Assert.Single(c);
        Assert.False(c.TryGet(1, out _));
        Assert.True(c.TryGet(2, out _));
    }

    [Fact]
    public void Order_IsInsertionOrder()
    {
        var c = New();
        c.Add(new Item { Id = 3 });
        c.Add(new Item { Id = 1 });
        c.Add(new Item { Id = 2 });
        Assert.Equal(new[] { 3, 1, 2 }, c.Select(i => i.Id));
    }

    [Fact]
    public void Indexer_Get_ReturnsItemAtPosition()
    {
        var c = New();
        c.Add(new Item { Id = 10, Name = "x" });
        c.Add(new Item { Id = 20, Name = "y" });
        Assert.Equal(10, c[0].Id);
        Assert.Equal(20, c[1].Id);
    }

    [Fact]
    public void StringKey_Works()
    {
        var c = new IndexedCollection<Item, string>(i => i.Name);
        c.Add(new Item { Id = 1, Name = "food" });
        Assert.True(c.TryGet("food", out var item));
        Assert.Equal(1, item.Id);
        Assert.False(c.TryGet("wood", out _));
    }

    [Fact]
    public void Linq_And_Count_Work()
    {
        var c = New();
        c.Add(new Item { Id = 1 });
        c.Add(new Item { Id = 2 });
        c.Add(new Item { Id = 3 });
        Assert.Equal(3, c.Count);
        Assert.Equal(2, c.Count(i => i.Id > 1));
        Assert.Equal(5, c.Where(i => i.Id > 1).Sum(i => i.Id));
    }

    [Fact]
    public void Clear_EmptiesBoth()
    {
        var c = New();
        c.Add(new Item { Id = 1 });
        c.Add(new Item { Id = 2 });
        c.Clear();
        Assert.Empty(c);
        Assert.False(c.TryGet(1, out _));
    }
}