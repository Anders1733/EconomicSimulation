using System.Collections;

namespace EconomicSimulation.Nucleus.State;

/// <summary>
/// Список сущностей с O(1)-поиском по ключу (Id). Индекс (Dictionary)
/// поддерживается автоматически при Add/Remove/Insert/RemoveAt/Clear —
/// публичные коллекции мира мутируются как List, а поиск по id — за O(1).
/// Порядок элементов совпадает с порядком вставки (как у List), поэтому
/// LINQ/OrderBy/итерация behave как раньше.
/// </summary>
public sealed class IndexedCollection<T, TKey> : IList<T> where T : class where TKey : notnull
{
    private readonly List<T> _items = new();
    private readonly Dictionary<TKey, T> _index = new();
    private readonly Func<T, TKey> _keySelector;

    public IndexedCollection(Func<T, TKey> keySelector) => _keySelector = keySelector;

    public int Count => _items.Count;
    public bool IsReadOnly => false;

    public T this[int index]
    {
        get => _items[index];
        set
        {
            var old = _items[index];
            _items[index] = value;
            var oldKey = _keySelector(old);
            if (_index.TryGetValue(oldKey, out var indexed) && ReferenceEquals(indexed, old))
                _index.Remove(oldKey);
            _index[_keySelector(value)] = value;
        }
    }

    public void Add(T item)
    {
        _items.Add(item);
        _index[_keySelector(item)] = item;
    }

    public bool Remove(T item)
    {
        if (!_items.Remove(item)) return false;
        var key = _keySelector(item);
        // Удаляем из индекса только если он указывает именно на этот элемент
        // (защита от теоретических дублей ключа).
        if (_index.TryGetValue(key, out var indexed) && ReferenceEquals(indexed, item))
            _index.Remove(key);
        return true;
    }

    public void Clear()
    {
        _items.Clear();
        _index.Clear();
    }

    public bool Contains(T item) => _items.Contains(item);

    public int IndexOf(T item) => _items.IndexOf(item);

    public void Insert(int index, T item)
    {
        _items.Insert(index, item);
        _index[_keySelector(item)] = item;
    }

    public void RemoveAt(int index)
    {
        var item = _items[index];
        _items.RemoveAt(index);
        var key = _keySelector(item);
        if (_index.TryGetValue(key, out var indexed) && ReferenceEquals(indexed, item))
            _index.Remove(key);
    }

    public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();

    /// <summary>O(1)-поиск по ключу. При отсутствии — false и default (null для ссылок).</summary>
    public bool TryGet(TKey key, out T item)
    {
        if (_index.TryGetValue(key, out var found))
        {
            item = found;
            return true;
        }
        item = null!;
        return false;
    }
}