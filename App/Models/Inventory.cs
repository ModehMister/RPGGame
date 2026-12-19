namespace RPGGame;

public readonly record struct ItemUseResult(bool Success, string Message);

public sealed class Inventory
{
    private readonly List<Item> _items = new();

    public IReadOnlyList<Item> Items => _items.AsReadOnly();
    public int Count => _items.Count;

    public string AddItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        return $"{item.Name} додано до інвентарю.";
    }

    public bool RemoveItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _items.Remove(item);
    }

    public Item? GetItem(int index)
    {
        if (index < 0 || index >= _items.Count)
            return null;

        return _items[index];
    }

    public ItemUseResult UseItem(int index, Character target)
    {
        ArgumentNullException.ThrowIfNull(target);

        Item? itemToUse = GetItem(index);
        if (itemToUse is null)
            return new ItemUseResult(false, $"Невірний індекс предмета: {index + 1}.");

        string effectMessage = itemToUse.ApplyEffect(target);
        _items.RemoveAt(index);
        return new ItemUseResult(true, $"{effectMessage} Предмет \"{itemToUse.Name}\" використано.");
    }

    public string Describe()
    {
        if (_items.Count == 0)
            return "Інвентар порожній.";

        var lines = _items.Select((item, i) => $"{i + 1}. {item.Name}");
        return "Інвентар:\n" + string.Join("\n", lines);
    }
}
