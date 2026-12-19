using System.Text;
using RPGGame;

var tests = new (string Name, Action Run)[]
{
    ("Атака по захищеному персонажу подвоює захист і скидає стійку", () =>
    {
        var hero = new Character("Лицар", 100, attack: 22, defense: 6);
        var enemy = new Character("Гоблін", 80, attack: 18, defense: 4);

        enemy.Defend();
        hero.Attack(enemy);

        Check(enemy.Health == 66, "22 - (4*2) = 14 шкоди => 66 HP");
        Check(!enemy.IsDefending, "Захисна стійка має скидатися після удару");
    }),

    ("Здоров'я не падає нижче нуля", () =>
    {
        var enemy = new Character("Гоблін", 10, attack: 5, defense: 0);
        enemy.TakeDamage(50);
        Check(enemy.Health == 0 && !enemy.IsAlive, "HP має обмежуватися 0");
    }),

    ("Бомба б'є ціль без урахування захисту і видаляється з інвентарю", () =>
    {
        var hero = new Character("Лицар", 100, attack: 10, defense: 5);
        var enemy = new Character("Гоблін", 80, attack: 10, defense: 20);
        hero.CharacterInventory.AddItem(new DamageBomb(30));

        var result = hero.UseItemFromInventory(1, enemy);

        Check(result.Success, "Предмет має спрацювати");
        Check(enemy.Health == 50, "Бомба має ігнорувати захист");
        Check(hero.CharacterInventory.Count == 0, "Предмет має видалитися");
    }),

    ("Невірний індекс предмета пише WARNING і не ламає інвентар", () =>
    {
        var output = new SpyOutput();
        var logger = new SpyLogger();
        var service = new BattleService(new FakeRepository(), output, logger);
        var hero = new Character("Лицар", 100, 10, 5);
        hero.CharacterInventory.AddItem(new HealthPotion(20));

        bool ok = service.ExecuteUseItem(hero, 5, hero);

        Check(!ok, "Очікувано відмову");
        Check(logger.Warnings.Count == 1, "Має бути рівно один WARNING");
        Check(hero.CharacterInventory.Count == 1, "Предмет має залишитися");
    }),

    ("Зілля не витрачається на переможену ціль", () =>
    {
        var hero = new Character("Лицар", 100, 10, 5);
        var dead = new Character("Гоблін", 80, 10, 5, currentHealth: 0);
        hero.CharacterInventory.AddItem(new HealthPotion(25));

        var result = hero.UseItemFromInventory(1, dead);

        Check(!result.Success, "Не можна лікувати мертвого");
        Check(dead.Health == 0, "HP має лишатися 0");
        Check(hero.CharacterInventory.Count == 1, "Зілля не має зникнути");
    }),

    ("Регенерація працює лише для живих і поранених", () =>
    {
        var wounded = new Character("Лицар", 100, 10, 5, regenRate: 5, currentHealth: 98);
        var full = new Character("Маг", 100, 10, 5, regenRate: 5);
        var dead = new Character("Скелет", 50, 10, 5, regenRate: 5, currentHealth: 0);

        var output = new SpyOutput();
        var logger = new SpyLogger();
        var service = new BattleService(new FakeRepository(), output, logger);

        service.EndTurn(wounded, full, dead);

        Check(wounded.Health == 100, "Поранений регенерує до MaxHealth");
        Check(full.Health == 100, "Здоровий не змінюється");
        Check(dead.Health == 0, "Мертвий не регенерує");
        Check(logger.Infos.Count == 1, "Лише один запис у лог");
    }),

    ("RunDemoBattle зберігає оновлений стан у репозиторій", () =>
    {
        var repo = new FakeRepository();
        var output = new SpyOutput();
        var logger = new SpyLogger();
        var service = new BattleService(repo, output, logger);

        var hero = new Character("Лицар", 100, 22, 6, regenRate: 5);
        hero.CharacterInventory.AddItem(new HealthPotion(30));
        hero.CharacterInventory.AddItem(new DamageBomb(35));
        var enemy = new Character("Гоблін", 80, 18, 4, regenRate: 2);

        service.RunDemoBattle(hero, enemy);

        Check(repo.SaveCalls == 1, "Стан має зберегтися 1 раз");
        Check(hero.Health == 100 && enemy.Health == 35, "Підсумкові HP мають збігатися з ручним розрахунком");
        Check(hero.CharacterInventory.Count == 0, "Обидва предмети мають бути використані");
        Check(output.Lines.Count > 0 && logger.Infos.Count > 0, "Звіт і лог не мають бути порожніми");
    }),

    ("JsonCharacterRepository зберігає і читає персонажів з предметами", () =>
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"rpg_test_{Guid.NewGuid():N}.json");
        try
        {
            var repo = new JsonCharacterRepository(tempFile);
            var hero = new Character("Лицар", 100, 20, 5, regenRate: 3, currentHealth: 77);
            hero.CharacterInventory.AddItem(new HealthPotion(25));
            hero.CharacterInventory.AddItem(new DamageBomb(40));

            repo.SaveAll(new[] { hero });
            var loaded = repo.LoadAll();

            Check(loaded.Count == 1, "Має завантажитись 1 персонаж");
            Check(loaded[0].Name == "Лицар" && loaded[0].Health == 77, "Дані персонажа мають збігатися");
            Check(loaded[0].CharacterInventory.Count == 2, "Предмети мають відновитися");
            Check(loaded[0].CharacterInventory.GetItem(0) is HealthPotion { HealAmount: 25 }, "Перший предмет — HealthPotion(25)");
            Check(loaded[0].CharacterInventory.GetItem(1) is DamageBomb { Damage: 40 }, "Другий предмет — DamageBomb(40)");
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }),

    ("Пошкоджений JSON викликає InvalidDataException", () =>
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"rpg_bad_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(tempFile, "{broken json", Encoding.UTF8);
            var repo = new JsonCharacterRepository(tempFile);

            bool thrown = false;
            try
            {
                repo.LoadAll();
            }
            catch (InvalidDataException)
            {
                thrown = true;
            }

            Check(thrown, "Очікувано InvalidDataException для битого JSON");
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    })
};

foreach (var (name, run) in tests)
{
    run();
    Console.WriteLine($"PASS: {name}");
}
Console.WriteLine($"{tests.Length}/{tests.Length} тестів пройдено.");

static void Check(bool condition, string label)
{
    if (!condition) throw new Exception($"FAIL: {label}");
}

sealed class FakeRepository : ICharacterRepository
{
    public List<Character> Saved { get; } = new();
    public int SaveCalls { get; private set; }

    public IReadOnlyList<Character> LoadAll() => Saved;

    public void SaveAll(IEnumerable<Character> characters)
    {
        SaveCalls++;
        Saved.Clear();
        Saved.AddRange(characters);
    }
}

sealed class SpyOutput : IGameOutput
{
    public List<string> Lines { get; } = new();
    public void WriteLine(string message) => Lines.Add(message);
}

sealed class SpyLogger : IGameLogger
{
    public List<string> Infos { get; } = new();
    public List<string> Warnings { get; } = new();
    public List<string> Errors { get; } = new();

    public void Info(string message) => Infos.Add(message);
    public void Warning(string message) => Warnings.Add(message);
    public void Error(string message, Exception? exception = null) => Errors.Add(message);
}
