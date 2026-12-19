namespace RPGGame;

public sealed class BattleService
{
    private readonly ICharacterRepository _repository;
    private readonly IGameOutput _output;
    private readonly IGameLogger _logger;

    public BattleService(
        ICharacterRepository repository,
        IGameOutput output,
        IGameLogger logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<Character> LoadParty()
    {
        IReadOnlyList<Character> party = _repository.LoadAll();
        _logger.Info($"Завантажено персонажів: {party.Count}.");
        return party;
    }

    public void SaveParty(IEnumerable<Character> party)
    {
        ArgumentNullException.ThrowIfNull(party);
        _repository.SaveAll(party);
        _logger.Info("Стан персонажів збережено у файл.");
    }

    public bool ExecuteAttack(Character attacker, Character defender)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(defender);

        bool canAct = attacker.IsAlive && defender.IsAlive;
        string message = attacker.Attack(defender);
        _output.WriteLine(message);

        if (canAct)
            _logger.Info(message);
        else
            _logger.Warning(message);

        return canAct;
    }

    public bool ExecuteDefend(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);

        bool canAct = character.IsAlive;
        string message = character.Defend();
        _output.WriteLine(message);

        if (canAct)
            _logger.Info(message);
        else
            _logger.Warning(message);

        return canAct;
    }

    public bool ExecuteUseItem(Character actor, int oneBasedIndex, Character target)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);

        ItemUseResult result = actor.UseItemFromInventory(oneBasedIndex, target);
        _output.WriteLine(result.Message);

        if (result.Success)
            _logger.Info($"{actor.Name}: {result.Message}");
        else
            _logger.Warning($"{actor.Name}: {result.Message}");

        return result.Success;
    }

    public void EndTurn(params Character[] participants)
    {
        foreach (Character character in participants)
        {
            string? regenMessage = character.RegenerateHealth();
            if (regenMessage is not null)
            {
                _output.WriteLine(regenMessage);
                _logger.Info(regenMessage);
            }
        }
    }

    public void RunDemoBattle(Character hero, Character enemy)
    {
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(enemy);

        _output.WriteLine(string.Empty);
        _output.WriteLine($"========================================");
        _output.WriteLine($"=== Бій: {hero.Name} vs {enemy.Name} ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) ===");
        _logger.Info($"---------- СТАРТ БОЮ: {hero.Name} ({hero.Health}/{hero.MaxHealth}) vs {enemy.Name} ({enemy.Health}/{enemy.MaxHealth}) ----------");
        _output.WriteLine($"{hero.Name} — {hero.CharacterInventory.Describe()}");

        _output.WriteLine("--- Хід 1 ---");
        ExecuteDefend(enemy);
        ExecuteAttack(hero, enemy);
        ExecuteAttack(enemy, hero);
        EndTurn(hero, enemy);

        _output.WriteLine("--- Хід 2 ---");
        ExecuteUseItem(hero, 2, enemy); // Бомба у ворога
        ExecuteAttack(enemy, hero);
        ExecuteUseItem(hero, 1, hero);  // Зілля лікування собі
        EndTurn(hero, enemy);

        _output.WriteLine("--- Підсумок ---");
        _output.WriteLine($"{hero.Name}: {hero.Health}/{hero.MaxHealth} HP");
        _output.WriteLine($"{enemy.Name}: {enemy.Health}/{enemy.MaxHealth} HP");

        SaveParty(new[] { hero, enemy });
        _logger.Info("---------- БІЙ ЗАВЕРШЕНО ----------" + Environment.NewLine);
    }
}
