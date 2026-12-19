namespace RPGGame;

public abstract class Item
{
    public string Name { get; protected set; }

    protected Item(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Назва предмета не може бути порожньою.", nameof(name));

        Name = name;
    }

    public abstract string ApplyEffect(Character target);
}
