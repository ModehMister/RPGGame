using RPGGame;

const string InputFile = "data/characters.json";
const string SavedStateFile = "data/characters_saved.json";
const string ReportFile = "data/battle_report.txt";
const string LogFile = "logs/game.log";

IGameLogger logger = new FileGameLogger(LogFile);
IGameOutput output = new FileGameOutput(ReportFile);
ICharacterRepository repository = new JsonCharacterRepository(InputFile, SavedStateFile);
var battleService = new BattleService(repository, output, logger);

try
{
    IReadOnlyList<Character> party = battleService.LoadParty();
    if (party.Count == 0)
    {
        logger.Warning($"Файл '{InputFile}' не знайдено — створено початкових персонажів.");
        var seedRepo = new JsonCharacterRepository(InputFile);
        party = CreateStarterParty();
        seedRepo.SaveAll(party);
    }

    if (party.Count < 2)
        throw new InvalidDataException("Для бою потрібно щонайменше 2 персонажі у файлі.");

    battleService.RunDemoBattle(party[0], party[1]);
}
catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or NotSupportedException)
{
    logger.Error("Помилка виконання гри.", ex);
    Environment.ExitCode = 1;
}

static List<Character> CreateStarterParty()
{
    var hero = new Character("Лицар", maxHealth: 100, attack: 22, defense: 6, regenRate: 5);
    hero.CharacterInventory.AddItem(new HealthPotion(30));
    hero.CharacterInventory.AddItem(new DamageBomb(35));

    var enemy = new Character("Гоблін", maxHealth: 80, attack: 18, defense: 4, regenRate: 2);
    return new List<Character> { hero, enemy };
}
