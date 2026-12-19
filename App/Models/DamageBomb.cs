namespace RPGGame;

// Конкретна реалізація предмета: Бомба
public sealed class DamageBomb : Item
{
    public int Damage { get; }

    public DamageBomb(int damage)
        : base($"Вогняна бомба ({damage} шкоди)")
    {
        if (damage <= 0)
            throw new ArgumentOutOfRangeException(nameof(damage), "Шкода бомби має бути додатною.");

        Damage = damage;
    }

    public override string ApplyEffect(Character target)
    {
        ArgumentNullException.ThrowIfNull(target);
        // Бомба ігнорує стандартний захист і завдає фіксовану шкоду
        int dealt = target.TakeDirectDamage(Damage);
        return $"Бомба вибухає! {target.Name} втрачає {dealt} HP. Поточне здоров'я: {target.Health}/{target.MaxHealth}.";
    }
}
