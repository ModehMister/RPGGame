using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace RPGGame;

internal static class FileHelper
{
    public static void EnsureDirectoryExists(string filePath)
    {
        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }
}

public sealed record ItemDto(string Type, int Value);

public sealed record CharacterDto(
    string Name,
    int MaxHealth,
    int Health,
    int BaseAttack,
    int BaseDefense,
    int RegenRate,
    List<ItemDto> Items);

public sealed class JsonCharacterRepository : ICharacterRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _inputPath;
    private readonly string _outputPath;

    public JsonCharacterRepository(string inputPath, string? outputPath = null)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
            throw new ArgumentException("Шлях до вхідного файлу не може бути порожнім.", nameof(inputPath));

        _inputPath = inputPath;
        _outputPath = string.IsNullOrWhiteSpace(outputPath) ? inputPath : outputPath;
    }

    public IReadOnlyList<Character> LoadAll()
    {
        if (!File.Exists(_inputPath))
            return Array.Empty<Character>();

        string json = File.ReadAllText(_inputPath, Encoding.UTF8);
        List<CharacterDto>? dtos;
        try
        {
            dtos = JsonSerializer.Deserialize<List<CharacterDto>>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Пошкоджений JSON у файлі '{_inputPath}': {ex.Message}", ex);
        }

        if (dtos is null)
            throw new InvalidDataException($"Файл '{_inputPath}' не містить коректного списку персонажів.");

        var characters = new List<Character>(dtos.Count);
        var uniqueNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (CharacterDto dto in dtos)
        {
            Character character = MapFromDto(dto);
            if (!uniqueNames.Add(character.Name))
                throw new InvalidDataException($"Дублікат імені персонажа: '{character.Name}'.");

            characters.Add(character);
        }

        return characters;
    }

    public void SaveAll(IEnumerable<Character> characters)
    {
        ArgumentNullException.ThrowIfNull(characters);

        var dtos = characters.Select(MapToDto).ToList();
        string json = JsonSerializer.Serialize(dtos, JsonOptions);

        FileHelper.EnsureDirectoryExists(_outputPath);
        File.WriteAllText(_outputPath, json, Encoding.UTF8);
    }

    private static Character MapFromDto(CharacterDto dto)
    {
        if (dto is null)
            throw new InvalidDataException("Знайдено порожній запис персонажа у файлі.");

        Character character;
        try
        {
            character = new Character(
                dto.Name,
                dto.MaxHealth,
                dto.BaseAttack,
                dto.BaseDefense,
                dto.RegenRate,
                dto.Health);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"Некоректні параметри персонажа '{dto.Name}': {ex.Message}", ex);
        }

        if (dto.Items is null)
            return character;

        foreach (ItemDto itemDto in dto.Items)
        {
            if (itemDto is null)
                throw new InvalidDataException($"Порожній запис предмета у персонажа '{character.Name}'.");

            Item item;
            try
            {
                item = itemDto.Type switch
                {
                    "HealthPotion" => new HealthPotion(itemDto.Value),
                    "DamageBomb" => new DamageBomb(itemDto.Value),
                    _ => throw new InvalidDataException($"Невідомий тип предмета: '{itemDto.Type}'.")
                };
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"Некоректне значення предмета '{itemDto.Type}': {ex.Message}", ex);
            }

            character.CharacterInventory.AddItem(item);
        }

        return character;
    }

    private static CharacterDto MapToDto(Character character)
    {
        var items = character.CharacterInventory.Items.Select(item => item switch
        {
            HealthPotion potion => new ItemDto("HealthPotion", potion.HealAmount),
            DamageBomb bomb => new ItemDto("DamageBomb", bomb.Damage),
            _ => throw new NotSupportedException($"Серіалізація типу '{item.GetType().Name}' не підтримується.")
        }).ToList();

        return new CharacterDto(
            character.Name,
            character.MaxHealth,
            character.Health,
            character.BaseAttack,
            character.BaseDefense,
            character.RegenRate,
            items);
    }
}

public sealed class FileGameOutput : IGameOutput
{
    private readonly string _filePath;

    public FileGameOutput(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Шлях до файлу звіту не може бути порожнім.", nameof(filePath));

        _filePath = filePath;
    }

    public void WriteLine(string message)
    {
        FileHelper.EnsureDirectoryExists(_filePath);
        File.AppendAllText(_filePath, message + Environment.NewLine, Encoding.UTF8);
    }
}

public sealed class FileGameLogger : IGameLogger
{
    private readonly string _filePath;

    public FileGameLogger(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Шлях до файлу логів не може бути порожнім.", nameof(filePath));

        _filePath = filePath;
    }

    public void Info(string message) => Write("INFO", message);
    public void Warning(string message) => Write("WARNING", message);

    public void Error(string message, Exception? exception = null)
    {
        string details = exception is null
            ? message
            : $"{message} | {exception.GetType().Name}: {exception.Message}";
        Write("ERROR", details);
    }

    private void Write(string level, string message)
    {
        FileHelper.EnsureDirectoryExists(_filePath);
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}";
        File.AppendAllText(_filePath, line, Encoding.UTF8);
    }
}
