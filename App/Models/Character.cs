namespace RPGGame;

public sealed class Character
{
    public string Name { get; }
    public int Health { get; private set; }
    public int MaxHealth { get; }
    public int BaseAttack { get; }
    public int BaseDefense { get; }
    public int RegenRate { get; }
    public bool IsDefending { get; private set; }
    public bool IsAlive => Health > 0;
    public Inventory CharacterInventory { get; }

    public Character(
        string name,
        int maxHealth,
        int attack,
        int defense,
        int regenRate = 0,
        int? currentHealth = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я персонажа не може бути порожнім.", nameof(name));
        if (maxHealth <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxHealth), "Максимальне здоров'я має бути більшим за 0.");
        if (attack < 0)
            throw new ArgumentOutOfRangeException(nameof(attack), "Атака не може бути від'ємною.");
        if (defense < 0)
            throw new ArgumentOutOfRangeException(nameof(defense), "Захист не може бути від'ємним.");
        if (regenRate < 0)
            throw new ArgumentOutOfRangeException(nameof(regenRate), "Регенерація не може бути від'ємною.");

        int initialHealth = currentHealth ?? maxHealth;
        if (initialHealth < 0 || initialHealth > maxHealth)
            throw new ArgumentOutOfRangeException(
                nameof(currentHealth),
                $"Поточне здоров'я має бути в межах 0..{maxHealth}.");

        Name = name.Trim();
        MaxHealth = maxHealth;
        Health = initialHealth;
        BaseAttack = attack;
        BaseDefense = defense;
        RegenRate = regenRate;
        IsDefending = false;
        CharacterInventory = new Inventory();
    }

    public string Attack(Character target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!IsAlive)
            return $"{Name} не може атакувати: персонаж уже переможений.";
        if (!target.IsAlive)
            return $"{target.Name} уже переможений — атаку скасовано.";

        IsDefending = false;
        int actualDamage = target.TakeDamage(BaseAttack);
        return $"{Name} атакує {target.Name} і завдає {actualDamage} шкоди. Здоров'я {target.Name}: {target.Health}/{target.MaxHealth}.";
    }

    public int TakeDamage(int incomingDamage)
    {
        if (incomingDamage < 0)
            throw new ArgumentOutOfRangeException(nameof(incomingDamage), "Вхідна шкода не може бути від'ємною.");

        if (!IsAlive)
        {
            IsDefending = false;
            return 0;
        }

        // Якщо персонаж захищається, його захист тимчасово подвоюється
        int effectiveDefense = IsDefending ? BaseDefense * 2 : BaseDefense;
        int actualDamage = Math.Max(1, incomingDamage - effectiveDefense);
        Health = Math.Max(0, Health - actualDamage);
        IsDefending = false;
        return actualDamage;
    }

    public int TakeDirectDamage(int damage)
    {
        if (damage < 0)
            throw new ArgumentOutOfRangeException(nameof(damage), "Пряма шкода не може бути від'ємною.");

        if (!IsAlive)
            return 0;

        Health = Math.Max(0, Health - damage);
        return damage;
    }

    public int Heal(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Лікування не може бути від'ємним.");

        if (!IsAlive)
            return 0;

        int before = Health;
        Health = Math.Min(MaxHealth, Health + amount);
        return Health - before;
    }

    public string Defend()
    {
        if (!IsAlive)
            return $"{Name} не може захищатися: персонаж уже переможений.";

        IsDefending = true;
        return $"{Name} стає в захисну стійку!";
    }

    // Індекс 1-based (як у попередній реалізації)
    public ItemUseResult UseItemFromInventory(int oneBasedIndex, Character target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!IsAlive)
            return new ItemUseResult(false, $"{Name} не може використати предмет: персонаж уже переможений.");
        if (!target.IsAlive)
            return new ItemUseResult(false, $"Ціль {target.Name} уже переможена.");

        ItemUseResult result = CharacterInventory.UseItem(oneBasedIndex - 1, target);
        if (result.Success)
            IsDefending = false;

        return result;
    }

    public string? RegenerateHealth()
    {
        if (!IsAlive || Health >= MaxHealth || RegenRate <= 0)
            return null;

        int healed = Heal(RegenRate);
        return $"{Name} пасивно регенерує {healed} HP. Здоров'я: {Health}/{MaxHealth}.";
    }
}
