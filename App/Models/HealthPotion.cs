namespace RPGGame;

// Конкретна реалізація предмета: Зілля лікування
public sealed class HealthPotion : Item
{
    public int HealAmount { get; }

    public HealthPotion(int healAmount)
        : base($"Зілля лікування (+{healAmount} HP)")
    {
        if (healAmount <= 0)
            throw new ArgumentOutOfRangeException(nameof(healAmount), "Кількість лікування має бути додатною.");

        HealAmount = healAmount;
    }

    public override string ApplyEffect(Character target)
    {
        ArgumentNullException.ThrowIfNull(target);
        int healed = target.Heal(HealAmount);
        return $"{target.Name} відновлює {healed} HP. Поточне здоров'я: {target.Health}/{target.MaxHealth}.";
    }
}
